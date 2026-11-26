using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FirebirdRecuperador
{
	internal sealed class Janela : Form
	{
		private readonly EntradaUI banco = new EntradaUI();

		private readonly EntradaUI saida = new EntradaUI();

		private readonly ComboUI ferramenta = new ComboUI();

		private readonly EntradaUI usuario = new EntradaUI();

		private readonly EntradaUI senha = new EntradaUI();

		private readonly TextBox log = new TextBox();

		private readonly Label etapa = new Label();

		private readonly ProgressoUI progresso = new ProgressoUI();

		private readonly BotaoUI iniciar = new BotaoUI();

		private readonly BotaoUI cancelar = new BotaoUI();

		private readonly BotaoUI abrir = new BotaoUI();

		private readonly BotaoUI compactar = new BotaoUI();

		private volatile bool cancelado;

		private volatile bool emExecucao;

		private Process processo;

		private string pastaResultado;

		// Observa as etapas concluídas e produz apenas o relatório em linguagem simples.
		private RelatorioLegivel relatorioLegivel;

		private readonly object trava = new object();

		[System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
        private static int U(int valor){return DesenhoUI.U(valor);}
        [STAThread]
		private static void Main(string[] args)
		{
			try{SetProcessDPIAware();}catch{}
            using(Graphics g=Graphics.FromHwnd(IntPtr.Zero))DesenhoUI.Escala=g.DpiX/96F;
            Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			Application.Run(new Janela(args));
		}

		[System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);
        private bool temaEscuro;
        private CoresUI cores;
        private Panel viewport, conteudo;
        private CabecalhoUI cabecalho;
        private SuperficieUI uiCampos, uiResultados;
        private BotaoUI uiTema;
        private Label uiTitulo, uiAviso, uiPercentual, uiLogTitulo;
        private IconeUI uiEstadoIcone, uiLogIcone;
        private ToolTip dicas = new ToolTip();
        private readonly List<LinhaUI> uiLinhas = new List<LinhaUI>();
        private LinhaUI uiUsuario, uiSenha;
        private CampoUI uiLog;
        private bool ajustando;
        private sealed class LinhaUI { public Label Rotulo; public CampoUI Campo; public BotaoUI Escolher; public IconeUI Icone; }
        private Janela(string[] args)
        {
            Text = "Recuperador de bancos Firebird - Versão 2.0 Antigravity";
            try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9F);
            Rectangle tela=Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(U(820),tela.Width-U(48)),Math.Min(U(584),tela.Height-U(48)));
            MinimumSize = new Size(Math.Min(U(580),tela.Width),Math.Min(U(460),tela.Height));
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            Controls.Add(viewport);
            conteudo=new Panel();viewport.Controls.Add(conteudo);
            cabecalho = new CabecalhoUI(); conteudo.Controls.Add(cabecalho);
            uiTitulo = new Label { Text = "Recuperar banco Firebird", Font = new Font("Segoe UI Semibold", 17F), BackColor=Color.Transparent };
            uiAviso = new Label { Text = "Versão 2.0 Antigravity • O arquivo original é preservado. Cria cópia, backup, banco restaurado e logs.", Font=new Font("Segoe UI",8.5F), Tag = "secundario", BackColor=Color.Transparent };
            cabecalho.Controls.Add(uiTitulo); cabecalho.Controls.Add(uiAviso);
            uiTema = new BotaoUI { Circular = true, Size = new Size(U(30), U(30)), TabIndex = 0 };
            uiTema.Click += delegate { AlternarTema(); }; cabecalho.Controls.Add(uiTema);
            uiCampos = new SuperficieUI(); conteudo.Controls.Add(uiCampos);
            uiLinhas.Add(NovaLinha("Banco .FDB/.GDB", banco, "arquivo", "Selecione o arquivo do banco de dados (.FDB ou .GDB)...", delegate { EscolherBanco(null,EventArgs.Empty); }));
            uiLinhas.Add(NovaLinha("Pasta para resultados", saida, "pasta", "Selecione a pasta onde serão salvos os resultados...", delegate { EscolherSaida(null,EventArgs.Empty); }));
            uiLinhas.Add(NovaLinha("Pasta bin do Firebird (use a versão compatível com o banco)", ferramenta, "configuracao", "Pasta com gbak.exe e gfix.exe", delegate { EscolherBin(); }));
            dicas.SetToolTip(ferramenta,"Use a instalação do Firebird compatível com este banco.");
            usuario.Text="SYSDBA"; senha.UseSystemPasswordChar=true;
            uiUsuario=NovaLinha("Usuário",usuario,"usuario","",null); uiSenha=NovaLinha("Senha",senha,"senha","",null);
            iniciar.Text="Iniciar recupera\u00E7\u00E3o"; iniciar.Primario=true; iniciar.Icone="iniciar";
            cancelar.Text="Cancelar"; cancelar.Icone="cancelar"; cancelar.Enabled=false;
            abrir.Text="Abrir pasta de resultados"; abrir.Icone="pasta"; abrir.Enabled=false;
            compactar.Text="Compactar (.ZIP)"; compactar.Icone="zip"; compactar.Enabled=false;
            iniciar.Click+=delegate{Iniciar();}; cancelar.Click+=delegate{Cancelar();};
            abrir.Click+=delegate{if(Directory.Exists(pastaResultado))Process.Start("explorer.exe","\""+pastaResultado+"\"");};
            compactar.Click+=delegate{ExecutarCompactacao();};
            iniciar.Font=new Font("Segoe UI Semibold",9F);cancelar.Font=abrir.Font=compactar.Font=new Font("Segoe UI",9F);
            uiCampos.Controls.Add(iniciar);uiCampos.Controls.Add(cancelar);uiCampos.Controls.Add(abrir);uiCampos.Controls.Add(compactar);
            banco.TextChanged+=delegate{AtualizarInfoBanco();};
            uiResultados=new SuperficieUI();conteudo.Controls.Add(uiResultados);
            etapa.Text="Pronto para iniciar";etapa.Font=new Font("Segoe UI",8.5F);etapa.TextAlign=ContentAlignment.MiddleLeft;etapa.AutoEllipsis=true;
            uiPercentual=new Label { Text="0%", Font=new Font("Segoe UI",8.5F), TextAlign=ContentAlignment.MiddleRight, Tag="secundario" };
            uiLogTitulo=new Label { Text="Log de execução", Font=new Font("Segoe UI",8.5F), Tag="secundario", TextAlign=ContentAlignment.MiddleLeft };
            uiEstadoIcone=new IconeUI {Tipo="estado"};uiLogIcone=new IconeUI {Tipo="log",Emblema=false};
            log.Multiline=true;log.ReadOnly=true;log.WordWrap=true;log.ScrollBars=ScrollBars.Vertical;log.Font=new Font("Consolas",9F);
            uiLog=new CampoUI(log);uiLog.Controls.Remove(log);log.Dock=DockStyle.Fill;uiLog.Padding=new Padding(U(11),U(30),U(9),U(8));uiLog.Controls.Add(log);
            uiLog.Controls.Add(uiLogTitulo);uiLog.Controls.Add(uiLogIcone);
            uiResultados.Controls.Add(etapa);uiResultados.Controls.Add(uiEstadoIcone);uiResultados.Controls.Add(uiPercentual);uiResultados.Controls.Add(progresso);uiResultados.Controls.Add(uiLog);
            AcceptButton=iniciar;
            AllowDrop=true;
            DragEnter+=delegate(object sender,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
            DragDrop+=delegate(object sender,DragEventArgs e){string[] a=(string[])e.Data.GetData(DataFormats.FileDrop);if(a.Length>0)banco.Text=a[0];};
            DescobrirFerramentas();if(args.Length>0&&File.Exists(args[0]))banco.Text=args[0];
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(emExecucao){e.Cancel=true;MessageBox.Show("Cancele a operação e aguarde o encerramento antes de fechar.");}};
            viewport.SizeChanged+=delegate{AjustarLayout();};
            HandleCreated+=delegate{AtualizarBarraTitulo();};
            log.HandleCreated+=delegate{TemaNativoUI.Aplicar(log,temaEscuro);};
            viewport.HandleCreated+=delegate{TemaNativoUI.Aplicar(viewport,temaEscuro);};
            AplicarTema(this); AjustarLayout();
            Adicionar("Iniciado Recuperador de Bancos Firebird (Versão 2.0 Antigravity)");
        }
        private LinhaUI NovaLinha(string nome, Control editor, string icone, string dica, Action escolher)
        {
            LinhaUI linha=new LinhaUI();
            linha.Rotulo=new Label { Text=nome, Font=new Font("Segoe UI Semibold",9F), TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true };
            linha.Icone=new IconeUI {Tipo=icone};
            editor.AccessibleName=nome;
            linha.Campo=new CampoUI(editor); linha.Campo.DefinirDica(dica); dicas.SetToolTip(editor,dica);
            uiCampos.Controls.Add(linha.Icone);uiCampos.Controls.Add(linha.Rotulo);uiCampos.Controls.Add(linha.Campo);
            if(escolher!=null){linha.Escolher=new BotaoUI {Text="Escolher...",Icone="pasta",AccessibleName="Escolher "+nome};linha.Escolher.Click+=delegate{escolher();};uiCampos.Controls.Add(linha.Escolher);}
            return linha;
        }
        private void PosicionarLinha(LinhaUI linha,int x,int y,int largura)
        {
            linha.Icone.SetBounds(x,y-U(3),U(26),U(26));
            linha.Rotulo.SetBounds(x+U(34),y,largura-U(34),U(21));
            int reserva=linha.Escolher==null?0:U(115);
            linha.Campo.SetBounds(x+U(34),y+U(24),largura-U(34)-reserva,U(30));
            if(linha.Escolher!=null)linha.Escolher.SetBounds(x+largura-U(105),y+U(24),U(105),U(30));
        }
        private void AjustarLayout()
        {
            if(ajustando||uiResultados==null)return;
            ajustando=true;Point rolagemAntes=viewport.AutoScrollPosition;conteudo.SuspendLayout();
            try {
                viewport.AutoScrollPosition=Point.Empty;
                viewport.AutoScroll=false;
                viewport.AutoScrollMinSize=Size.Empty;
                conteudo.Size=Size.Empty;
                viewport.PerformLayout();
                int margem=U(14), area=viewport.Width;
                bool compacto=area-2*margem<U(660);
                int alturaCab=compacto?U(106):U(82), alturaCampos=compacto?U(438):U(324);
                int alturaMinima=alturaCab+alturaCampos+U(8)+U(156)+margem;
                if(alturaMinima>viewport.Height){area-=SystemInformation.VerticalScrollBarWidth;compacto=area-2*margem<U(660);alturaCab=compacto?U(106):U(82);alturaCampos=compacto?U(438):U(324);}
                int largura=area-2*margem;
                int topoResultados=alturaCab+alturaCampos+U(8);
                int alturaResultados=Math.Max(U(156),viewport.Height-topoResultados-margem);
                cabecalho.SetBounds(0,0,area,alturaCab);
                uiTitulo.SetBounds(U(100),U(17),area-U(150),U(32));
                uiAviso.SetBounds(U(101),U(50),area-U(126),compacto?U(46):U(24));
                uiTema.SetBounds(area-U(48),U(16),U(30),U(30));
                uiCampos.SetBounds(margem,alturaCab,largura,alturaCampos);
                int interno=largura-U(28);
                for(int i=0;i<uiLinhas.Count;i++)PosicionarLinha(uiLinhas[i],U(14),U(14+i*66),interno);
                int cred=U(212);
                if(compacto){PosicionarLinha(uiUsuario,U(14),cred,interno);PosicionarLinha(uiSenha,U(14),cred+U(66),interno);}
                else{int metade=(interno-U(24))/2;PosicionarLinha(uiUsuario,U(14),cred,metade);PosicionarLinha(uiSenha,U(14)+metade+U(24),cred,interno-metade-U(24));}
                int y=compacto?U(344):U(272);
                if(compacto){
                    iniciar.SetBounds(U(14),y,interno,U(38));
                    int wBtn=(interno-U(16))/3;
                    cancelar.SetBounds(U(14),y+U(44),wBtn,U(36));
                    abrir.SetBounds(U(14)+wBtn+U(8),y+U(44),wBtn,U(36));
                    compactar.SetBounds(U(14)+2*(wBtn+U(8)),y+U(44),interno-2*(wBtn+U(8)),U(36));
                }
                else{
                    int espaco=U(8);
                    int wIniciar=U(170);
                    int wCancelar=U(95);
                    int wAbrir=U(185);
                    int wCompactar=Math.Max(U(135),interno-wIniciar-wCancelar-wAbrir-3*espaco);
                    iniciar.SetBounds(U(14),y,wIniciar,U(38));
                    cancelar.SetBounds(U(14)+wIniciar+espaco,y,wCancelar,U(38));
                    abrir.SetBounds(U(14)+wIniciar+wCancelar+2*espaco,y,wAbrir,U(38));
                    compactar.SetBounds(U(14)+wIniciar+wCancelar+wAbrir+3*espaco,y,wCompactar,U(38));
                }
                uiResultados.SetBounds(margem,topoResultados,largura,alturaResultados);
                uiEstadoIcone.SetBounds(U(14),U(11),U(17),U(17));
                etapa.SetBounds(U(35),U(10),largura-U(100),U(22));uiPercentual.SetBounds(largura-U(70),U(10),U(54),U(22));
                progresso.SetBounds(U(16),U(33),largura-U(32),U(8));
                uiLog.SetBounds(U(14),U(52),largura-U(28),alturaResultados-U(66));
                uiLogIcone.SetBounds(U(8),U(6),U(19),U(19));uiLogTitulo.SetBounds(U(30),U(6),uiLog.Width-U(60),U(19));
                int alturaConteudo=topoResultados+alturaResultados+margem;
                conteudo.SetBounds(0,0,area,alturaConteudo);
                viewport.AutoScroll=true;
                viewport.AutoScrollMinSize=new Size(0,alturaConteudo);
                viewport.PerformLayout();
            } finally{conteudo.ResumeLayout(true);viewport.AutoScrollPosition=new Point(0,Math.Min(-rolagemAntes.Y,Math.Max(0,conteudo.Height-viewport.ClientSize.Height)));ajustando=false;}
        }
        private void AlternarTema()
        {
            Point posicao=viewport.AutoScrollPosition;
            if(ferramenta.DroppedDown)ferramenta.DroppedDown=false;temaEscuro=!temaEscuro;SuspendLayout();AplicarTema(this);ResumeLayout(true);viewport.AutoScrollPosition=new Point(-posicao.X,-posicao.Y);Invalidate(true);
        }
        private void AtualizarBarraTitulo()
        {
            if(!IsHandleCreated)return;try{int escuro=temaEscuro?1:0;int r=DwmSetWindowAttribute(Handle,20,ref escuro,4);if(r!=0)DwmSetWindowAttribute(Handle,19,ref escuro,4);
                int cor=ColorTranslator.ToWin32(cores==null?Color.FromArgb(247,251,255):cores.Cabecalho);DwmSetWindowAttribute(Handle,35,ref cor,4);
            }catch{}
        }
        private void AplicarTema(Control raiz)
        {
            cores=CoresUI.Criar(temaEscuro);
            BackColor=cores.Fundo;viewport.BackColor=cores.Fundo;conteudo.BackColor=cores.Fundo;cabecalho.BackColor=cores.Cabecalho;cabecalho.Cores=cores;
            AplicarCores(this);
            uiTema.Icone=temaEscuro?"sol":"lua";
            uiTema.AccessibleName=temaEscuro?"Ativar tema claro":"Ativar tema escuro";
            dicas.SetToolTip(uiTema,uiTema.AccessibleName);
            uiTema.Invalidate();AtualizarBarraTitulo();TemaNativoUI.Aplicar(log,temaEscuro);TemaNativoUI.Aplicar(viewport,temaEscuro);
        }
        private void AplicarCores(Control c)
        {
            c.ForeColor=(string)c.Tag=="secundario"?cores.Secundario:cores.Texto;
            SuperficieUI superficie=c as SuperficieUI;
            CampoUI campo=c as CampoUI;
            BotaoUI botao=c as BotaoUI;
            ProgressoUI barra=c as ProgressoUI;
            IconeUI icone=c as IconeUI;
            if(superficie!=null){superficie.Cores=cores;c.BackColor=cores.Superficie;}
            else if(campo!=null){campo.Cores=cores;c.BackColor=cores.Campo;}
            else if(botao!=null){botao.Cores=cores;c.BackColor=botao.Parent.BackColor;}
            else if(barra!=null){barra.Cores=cores;c.BackColor=cores.Superficie;}
            else if(icone!=null){icone.Cores=cores;c.BackColor=Color.Transparent;}
            else if(c is TextBox){c.BackColor=cores.Campo;EntradaUI entrada=c as EntradaUI;if(entrada!=null)entrada.Cores=cores;}
            else if(c is ComboUI){((ComboUI)c).Cores=cores;return;}
            else if(c.Parent==cabecalho)c.BackColor=Color.Transparent;
            else if(c!=this&&c!=viewport&&c!=conteudo&&c!=cabecalho)c.BackColor=c.Parent.BackColor;
            foreach(Control filho in c.Controls)AplicarCores(filho);
            c.Invalidate();
        }

        private void EscolherBanco(object s, EventArgs e)
		{
			using (OpenFileDialog openFileDialog = new OpenFileDialog())
			{
				openFileDialog.Filter = "Bancos Firebird (*.fdb;*.gdb)|*.fdb;*.gdb|Todos os arquivos|*.*";
				openFileDialog.CheckFileExists = true;
				if (openFileDialog.ShowDialog(this) == DialogResult.OK)
				{
					banco.Text = openFileDialog.FileName;
					if (saida.Text.Trim().Length == 0)
					{
						saida.Text = Path.GetDirectoryName(openFileDialog.FileName);
					}
				}
			}
		}

		private void EscolherSaida(object s, EventArgs e)
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
			{
				folderBrowserDialog.Description = "Escolha a pasta que receberá uma subpasta RECUPERACAO_...";
				if (Directory.Exists(saida.Text))
				{
					folderBrowserDialog.SelectedPath = saida.Text;
				}
				if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
				{
					saida.Text = folderBrowserDialog.SelectedPath;
				}
			}
		}

		private void EscolherBin()
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
			{
				folderBrowserDialog.Description = "Selecione a pasta bin que contém gbak.exe e gfix.exe";
				if (Directory.Exists(ferramenta.Text))
				{
					folderBrowserDialog.SelectedPath = ferramenta.Text;
				}
				if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
				{
					ferramenta.Text = folderBrowserDialog.SelectedPath;
				}
			}
		}

		private void DescobrirFerramentas()
		{
			List<string> list = new List<string>();
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
			string folderPath2 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
			list.Add(Path.Combine(folderPath, "Firebird"));
			if (folderPath2 != folderPath)
			{
				list.Add(Path.Combine(folderPath2, "Firebird"));
			}
			foreach (string item in list)
			{
				if (!Directory.Exists(item))
				{
					continue;
				}
				string[] directories = Directory.GetDirectories(item);
				foreach (string path in directories)
				{
					string text = Path.Combine(path, "bin");
					if (File.Exists(Path.Combine(text, "gbak.exe")) && File.Exists(Path.Combine(text, "gfix.exe")))
					{
						ferramenta.Items.Add(text);
					}
				}
			}
			if (ferramenta.Items.Count == 1)
			{
				ferramenta.SelectedIndex = 0;
			}
		}

		        private sealed class InfoODS
        {
            public bool Valido;
            public int PageSize;
            public int Major;
            public int Minor;
            public string VersaoSugerida;
            public string DescricaoCompleta;
        }

        private static InfoODS IdentificarODS(string caminho)
        {
            InfoODS info = new InfoODS();
            if (string.IsNullOrEmpty(caminho) || !File.Exists(caminho)) return info;
            try
            {
                using (FileStream fs = new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < 64) return info;
                    byte[] buf = new byte[64];
                    if (fs.Read(buf, 0, 64) < 64) return info;
                    if (buf[0] != 1) return info;
                    info.PageSize = BitConverter.ToUInt16(buf, 16);
                    ushort rawMajor = BitConverter.ToUInt16(buf, 18);
                    info.Major = rawMajor & 0x7FFF;
                    info.Minor = BitConverter.ToUInt16(buf, 62);
                    info.Valido = true;
                    switch (info.Major)
                    {
                        case 10:
                            info.VersaoSugerida = "1.5";
                            info.DescricaoCompleta = "Firebird 1.0 / 1.5 (ODS 10." + info.Minor + ")";
                            break;
                        case 11:
                            if (info.Minor == 0) { info.VersaoSugerida = "2.0"; info.DescricaoCompleta = "Firebird 2.0 (ODS 11.0)"; }
                            else if (info.Minor == 1) { info.VersaoSugerida = "2.1"; info.DescricaoCompleta = "Firebird 2.1 (ODS 11.1)"; }
                            else { info.VersaoSugerida = "2.5"; info.DescricaoCompleta = "Firebird 2.5 (ODS 11." + info.Minor + ")"; }
                            break;
                        case 12:
                            info.VersaoSugerida = "3.0";
                            info.DescricaoCompleta = "Firebird 3.0 (ODS 12." + info.Minor + ")";
                            break;
                        case 13:
                            if (info.Minor >= 1) { info.VersaoSugerida = "5.0"; info.DescricaoCompleta = "Firebird 5.0 (ODS 13." + info.Minor + ")"; }
                            else { info.VersaoSugerida = "4.0"; info.DescricaoCompleta = "Firebird 4.0 (ODS 13." + info.Minor + ")"; }
                            break;
                        default:
                            info.VersaoSugerida = info.Major + "." + info.Minor;
                            info.DescricaoCompleta = "Firebird ODS " + info.Major + "." + info.Minor;
                            break;
                    }
                }
            }
            catch { }
            return info;
        }

        private void AtualizarInfoBanco()
        {
            string caminho = banco.Text.Trim().Trim('"');
            if (File.Exists(caminho))
            {
                InfoODS info = IdentificarODS(caminho);
                if (info.Valido)
                {
                    if (uiLinhas.Count > 0 && uiLinhas[0] != null && uiLinhas[0].Rotulo != null)
                    {
                        uiLinhas[0].Rotulo.Text = "Banco .FDB/.GDB  -  " + info.DescricaoCompleta;
                    }
                    if (!string.IsNullOrEmpty(info.VersaoSugerida))
                    {
                        string versaoBusca = info.VersaoSugerida.Replace(".", "_");
                        for (int i = 0; i < ferramenta.Items.Count; i++)
                        {
                            string item = ferramenta.Items[i].ToString();
                            if (item.IndexOf(info.VersaoSugerida, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                item.IndexOf(versaoBusca, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                if (ferramenta.SelectedIndex != i)
                                {
                                    ferramenta.SelectedIndex = i;
                                    Adicionar("Instala\u00E7\u00E3o compat\u00EDvel do Firebird " + info.VersaoSugerida + " selecionada automaticamente.");
                                }
                                break;
                            }
                        }
                    }
                }
                else
                {
                    if (uiLinhas.Count > 0 && uiLinhas[0] != null && uiLinhas[0].Rotulo != null)
                        uiLinhas[0].Rotulo.Text = "Banco .FDB/.GDB";
                }
            }
            else
            {
                if (uiLinhas.Count > 0 && uiLinhas[0] != null && uiLinhas[0].Rotulo != null)
                    uiLinhas[0].Rotulo.Text = "Banco .FDB/.GDB";
            }
        }

        private static class BloqueioArquivo
        {
            [StructLayout(LayoutKind.Sequential)]
            struct RM_UNIQUE_PROCESS
            {
                public int dwProcessId;
                public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime;
            }

            const int CCH_RM_MAX_APP_NAME = 255;
            const int CCH_RM_MAX_SVC_NAME = 63;

            enum RM_APP_TYPE
            {
                RmUnknownApp = 0,
                RmMainWindow = 1,
                RmOtherWindow = 2,
                RmService = 3,
                RmExplorer = 4,
                RmConsole = 5,
                RmCritical = 1000
            }

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
            struct RM_PROCESS_INFO
            {
                public RM_UNIQUE_PROCESS Process;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCH_RM_MAX_APP_NAME + 1)]
                public string strAppName;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCH_RM_MAX_SVC_NAME + 1)]
                public string strServiceShortName;
                public RM_APP_TYPE ApplicationType;
                public uint AppStatus;
                public uint TSSessionId;
                [MarshalAs(UnmanagedType.Bool)]
                public bool bRestartable;
            }

            [DllImport("rstrtmgr.dll", CharSet = CharSet.Auto)]
            static extern int RmStartSession(out uint pSessionHandle, int dwSessionFlags, string strSessionKey);

            [DllImport("rstrtmgr.dll")]
            static extern int RmEndSession(uint pSessionHandle);

            [DllImport("rstrtmgr.dll", CharSet = CharSet.Auto)]
            static extern int RmRegisterResources(uint pSessionHandle, uint nFiles, string[] rgsFilenames,
                uint nApplications, [In] RM_UNIQUE_PROCESS[] rgApplications, uint nServices, string[] rgsServiceNames);

            [DllImport("rstrtmgr.dll")]
            static extern int RmGetList(uint dwSessionHandle, out uint pnProcInfoNeeded,
                ref uint pnProcInfo, [In, Out] RM_PROCESS_INFO[] rgAffectedApps, ref uint lpdwRebootReasons);

            public static List<string> ObterProcessosBloqueando(string caminho)
            {
                List<string> lista = new List<string>();
                uint handle;
                string chave = Guid.NewGuid().ToString();
                int res = RmStartSession(out handle, 0, chave);
                if (res != 0) return lista;

                try
                {
                    string[] recursos = new string[] { caminho };
                    res = RmRegisterResources(handle, (uint)recursos.Length, recursos, 0, null, 0, null);
                    if (res != 0) return lista;

                    uint necessarios = 0;
                    uint contagem = 0;
                    uint razoes = 0;
                    res = RmGetList(handle, out necessarios, ref contagem, null, ref razoes);
                    if (res == 234)
                    {
                        RM_PROCESS_INFO[] info = new RM_PROCESS_INFO[necessarios];
                        contagem = necessarios;
                        res = RmGetList(handle, out necessarios, ref contagem, info, ref razoes);
                        if (res == 0)
                        {
                            for (int i = 0; i < contagem; i++)
                            {
                                string nome = info[i].strAppName;
                                try
                                {
                                    Process p = Process.GetProcessById(info[i].Process.dwProcessId);
                                    nome = p.ProcessName + ".exe (PID " + p.Id + ")";
                                }
                                catch { }
                                if (!lista.Contains(nome)) lista.Add(nome);
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    RmEndSession(handle);
                }
                return lista;
            }
        }

        private static bool ArquivoBloqueado(string caminho)
        {
            if (!File.Exists(caminho)) return false;
            try
            {
                using (FileStream fs = new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    return false;
                }
            }
            catch (IOException)
            {
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void PararServicosFirebird()
        {
            try
            {
                ServiceController[] services = ServiceController.GetServices();
                foreach (ServiceController sc in services)
                {
                    if (sc.ServiceName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (sc.Status == ServiceControllerStatus.Running || sc.Status == ServiceControllerStatus.StartPending)
                        {
                            Adicionar("Parando serviÃ§o: " + sc.DisplayName);
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5));
                        }
                    }
                    sc.Dispose();
                }
            }
            catch (Exception ex)
            {
                Adicionar("Aviso ao tentar parar serviÃ§o Firebird: " + ex.Message);
            }
        }

        private sealed class InfoGstat
        {
            public long OldestTransaction = -1;
            public long OldestActive = -1;
            public long NextTransaction = -1;
            public bool Valido { get { return NextTransaction >= 0 && OldestActive >= 0; } }
            public long Gap { get { return (NextTransaction >= 0 && OldestActive >= 0) ? Math.Max(0, NextTransaction - OldestActive) : -1; } }

            public override string ToString()
            {
                if (Gap < 0) return "InformaÃ§Ãµes transacionais nÃ£o disponÃ­veis";
                string msg = "OAT: " + OldestActive.ToString("N0") + " | Next: " + NextTransaction.ToString("N0") + " | Gap: " + Gap.ToString("N0") + " transaÃ§Ãµes";
                if (Gap > 100000) msg += " (CrÃ­tico: acÃºmulo severo de lixo/garbage)";
                else if (Gap > 20000) msg += " (AtenÃ§Ã£o: alto acÃºmulo de versÃµes)";
                else if (Gap <= 10) msg += " (Excelente: banco desfragmentado e limpo)";
                return msg;
            }
        }

        private InfoGstat AnalisarGstat(string exeGstat, string caminhoBanco, string arquivoLog, Config c)
        {
            InfoGstat info = new InfoGstat();
            if (!File.Exists(exeGstat) || !File.Exists(caminhoBanco)) return info;
            try
            {
                bool houveSaida;
                Rodar(exeGstat, "-h " + Q(caminhoBanco), arquivoLog, c, progresso.Value, out houveSaida);
                if (File.Exists(arquivoLog))
                {
                    string[] linhas = File.ReadAllLines(arquivoLog);
                    foreach (string linha in linhas)
                    {
                        Match mOldest = Regex.Match(linha, @"Oldest\s+transaction\s+(\d+)", RegexOptions.IgnoreCase);
                        if (mOldest.Success) long.TryParse(mOldest.Groups[1].Value, out info.OldestTransaction);

                        Match mActive = Regex.Match(linha, @"Oldest\s+active\s+(\d+)", RegexOptions.IgnoreCase);
                        if (mActive.Success) long.TryParse(mActive.Groups[1].Value, out info.OldestActive);

                        Match mNext = Regex.Match(linha, @"Next\s+transaction\s+(\d+)", RegexOptions.IgnoreCase);
                        if (mNext.Success) long.TryParse(mNext.Groups[1].Value, out info.NextTransaction);
                    }
                }
            }
            catch { }
            return info;
        }

        private void ExecutarCompactacao()
        {
            if (string.IsNullOrEmpty(pastaResultado) || !Directory.Exists(pastaResultado))
            {
                MessageBox.Show(this, "Nenhuma pasta de resultados disponÃ­vel para compactar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string dirPai = Path.GetDirectoryName(pastaResultado);
            string nomePasta = Path.GetFileName(pastaResultado);
            string zipDestino = Path.Combine(dirPai, nomePasta + ".zip");
            if (File.Exists(zipDestino))
            {
                if (MessageBox.Show(this, "O arquivo " + Path.GetFileName(zipDestino) + " jÃ¡ existe. Deseja sobrescrever?", "Confirmar substituiÃ§Ã£o", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                try { File.Delete(zipDestino); } catch (Exception ex) { Erro("NÃ£o foi possÃ­vel excluir o arquivo zip anterior: " + ex.Message); return; }
            }

            compactar.Enabled = false;
            Adicionar("Iniciando compactaÃ§Ã£o da pasta de resultados em .ZIP...");
            Atualizar("Compactando resultados (.ZIP)...", 99);
            Thread t = new Thread((ThreadStart)delegate
            {
                try
                {
                    long totalOriginal = 0;
                    foreach (string arq in Directory.GetFiles(pastaResultado, "*.*", SearchOption.AllDirectories))
                    {
                        try { totalOriginal += new FileInfo(arq).Length; } catch { }
                    }

                    Stopwatch sw = Stopwatch.StartNew();
                    ZipFile.CreateFromDirectory(pastaResultado, zipDestino, CompressionLevel.Optimal, false);
                    sw.Stop();

                    long totalZip = new FileInfo(zipDestino).Length;
                    double mbOrig = totalOriginal / (1024.0 * 1024.0);
                    double mbZip = totalZip / (1024.0 * 1024.0);
                    int pctReducao = totalOriginal > 0 ? (int)(100 - (totalZip * 100 / totalOriginal)) : 0;

                    string msg = "CompactaÃ§Ã£o concluÃ­da com sucesso em " + (sw.ElapsedMilliseconds / 1000.0).ToString("N1") + "s!\n\n" +
                                 "Arquivo: " + Path.GetFileName(zipDestino) + "\n" +
                                 "De: " + mbOrig.ToString("N1") + " MB -> Para: " + mbZip.ToString("N1") + " MB (" + pctReducao + "% de reduÃ§Ã£o)\n\n" +
                                 "Deseja abrir a pasta onde o arquivo ZIP foi salvo?";

                    Adicionar("ZIP gerado com sucesso: " + zipDestino + " (" + mbZip.ToString("N1") + " MB, reduÃ§Ã£o de " + pctReducao + "%)");
                    Atualizar("ConcluÃ­do: resultados compactados em .ZIP", 100);
                    if (relatorioLegivel != null)
                    {
                        relatorioLegivel.RegistrarZip(zipDestino, totalOriginal, totalZip);
                        try { relatorioLegivel.Salvar(); } catch { }
                    }

                    BeginInvoke((Action)delegate
                    {
                        compactar.Enabled = true;
                        if (MessageBox.Show(this, msg, "CompactaÃ§Ã£o ConcluÃ­da", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            Process.Start("explorer.exe", "/select,\"" + zipDestino + "\"");
                        }
                    });
                }
                catch (Exception ex)
                {
                    Adicionar("Erro ao compactar: " + ex.Message);
                    Atualizar("Falha na compactaÃ§Ã£o", 0);
                    BeginInvoke((Action)delegate
                    {
                        compactar.Enabled = true;
                        Erro("Falha ao compactar os resultados: " + ex.Message);
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

		private void Iniciar()
		{
			Config c = new Config
			{
				Banco = banco.Text.Trim().Trim('"'),
				PastaSaida = saida.Text.Trim().Trim('"'),
				Bin = ferramenta.Text.Trim().Trim('"'),
				Usuario = usuario.Text.Trim(),
				Senha = senha.Text
			};
			if (!File.Exists(c.Banco))
			{
				Erro("Selecione um arquivo de banco existente.");
				return;
			}
			string extension = Path.GetExtension(c.Banco);
			if (!extension.Equals(".fdb", StringComparison.OrdinalIgnoreCase) && !extension.Equals(".gdb", StringComparison.OrdinalIgnoreCase))
			{
				Erro("Selecione um arquivo .FDB ou .GDB.");
			}
			else if (c.Banco.StartsWith("\\\\"))
			{
				Erro("Selecione um banco local no servidor Firebird, não um caminho de rede.");
			}
			else if (!Directory.Exists(c.PastaSaida))
			{
				Erro("Selecione uma pasta de resultados existente.");
			}
			else if (!File.Exists(Path.Combine(c.Bin, "gbak.exe")) || !File.Exists(Path.Combine(c.Bin, "gfix.exe")))
			{
				Erro("A pasta bin deve conter gbak.exe e gfix.exe.");
			}
			else if (c.Usuario.Length == 0 || c.Senha.Length == 0)
			{
				Erro("Informe o usuário e a senha do Firebird.");
			}
			else
			{
				InfoODS ods = IdentificarODS(c.Banco);
				if (ods.Valido && !string.IsNullOrEmpty(ods.VersaoSugerida))
				{
					string versaoSugeridaLimpa = ods.VersaoSugerida.Replace(".", "_");
					if (c.Bin.IndexOf(ods.VersaoSugerida, StringComparison.OrdinalIgnoreCase) < 0 &&
						c.Bin.IndexOf(versaoSugeridaLimpa, StringComparison.OrdinalIgnoreCase) < 0)
					{
						if (MessageBox.Show(this, "AtenÃ§Ã£o: O banco parece ser " + ods.DescricaoCompleta + ", mas a pasta de ferramentas selecionada nÃ£o parece corresponder Ã  versÃ£o do banco (" + c.Bin + ").\n\nDeseja continuar mesmo assim?", "PossÃ­vel Incompatibilidade de VersÃ£o", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
						{
							return;
						}
					}
				}

				if (MessageBox.Show(this, "Este fluxo atende bancos locais de um Ãºnico arquivo. Feche o sistema e desconecte os usuÃ¡rios antes da cÃ³pia fÃ­sica.\n\nO arquivo original serÃ¡ preservado. Continuar?", "Antes de comeÃ§ar", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) == DialogResult.Yes)
				{
					senha.Clear();
					cancelado = false;
					relatorioLegivel = null;
					emExecucao = true;
					pastaResultado = null;
					log.Clear();
					iniciar.Enabled = false;
					cancelar.Enabled = true;
					abrir.Enabled = false;
					compactar.Enabled = false;
					progresso.Value = 0;
					uiPercentual.Text = "0%";
					Thread thread = new Thread((ThreadStart)delegate
					{
						Executar(c);
					});
					thread.IsBackground = true;
					thread.Start();
				}
			}
		}

		private void Erro(string mensagem)
		{
			MessageBox.Show(this, mensagem, "Verifique os dados", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}

		private void Cancelar()
		{
			cancelado = true;
			Adicionar("Cancelamento solicitado. Aguardando encerramento da etapa atual...");
			lock (trava)
			{
				try
				{
					if (processo != null && !processo.HasExited)
					{
						processo.Kill();
					}
				}
				catch
				{
				}
			}
			cancelar.Enabled = false;
		}

		private void Atualizar(string titulo, int valor)
		{
			if (!base.IsDisposed)
			{
				BeginInvoke((Action)delegate
				{
					etapa.Text = titulo;
					progresso.Value = Math.Min(100, Math.Max(0, valor));
                    uiPercentual.Text = progresso.Value + "%";
				});
			}
		}

		private void Adicionar(string texto)
		{
			if (base.IsDisposed)
			{
				return;
			}
			if (base.IsHandleCreated)
			{
				BeginInvoke((Action)delegate
				{
					log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + texto + Environment.NewLine);
					if (log.TextLength > 160000)
					{
						log.Text = log.Text.Substring(log.TextLength - 120000);
					}
				});
			}
			else
			{
				log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + texto + Environment.NewLine);
			}
		}

		private void VerificarCancelamento()
		{
			if (cancelado)
			{
				throw new OperationCanceledException();
			}
		}

		private void Copiar(string origem, string destino, int inicio, int fim)
		{
			VerificarCancelamento();
			using (FileStream fileStream = new FileStream(origem, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				using (FileStream fileStream2 = new FileStream(destino, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					long length = fileStream.Length;
					long num = 0L;
					byte[] array = new byte[4194304];
					Stopwatch stopwatch = Stopwatch.StartNew();
					int num2;
					while ((num2 = fileStream.Read(array, 0, array.Length)) > 0)
					{
						VerificarCancelamento();
						fileStream2.Write(array, 0, num2);
						num += num2;
						if (stopwatch.ElapsedMilliseconds > 500)
						{
							int valor = ((length == 0) ? fim : (inicio + (int)((fim - inicio) * num / length)));
							Atualizar("Copiando: " + num / 1048576 + " / " + length / 1048576 + " MB", valor);
							stopwatch.Restart();
						}
					}
					fileStream2.Flush();
					if (num != length)
					{
						throw new IOException("A cópia terminou com tamanho diferente do original.");
					}
				}
			}
			Atualizar("Cópia concluída", fim);
		}

		private int Rodar(string exe, string argumentos, string arquivoLog, Config c, int pct, out bool houveSaida)
		{
			VerificarCancelamento();
			string fileName = Path.GetFileName(arquivoLog);
			Adicionar("Executando " + fileName);
			Atualizar("Executando " + fileName, pct);
			bool saida = false;
			int linhas = 0;
			object logLock = new object();
			StreamWriter arquivo = new StreamWriter(arquivoLog, false, Encoding.UTF8);
			try
			{
				using (Process process = new Process())
				{
					process.StartInfo.FileName = exe;
					process.StartInfo.Arguments = argumentos;
					process.StartInfo.UseShellExecute = false;
					process.StartInfo.CreateNoWindow = true;
					process.StartInfo.RedirectStandardOutput = true;
					process.StartInfo.RedirectStandardError = true;
					process.StartInfo.EnvironmentVariables["ISC_USER"] = c.Usuario;
					process.StartInfo.EnvironmentVariables["ISC_PASSWORD"] = c.Senha;
					DataReceivedEventHandler value = delegate(object sender, DataReceivedEventArgs e)
					{
						if (e.Data != null)
						{
							lock (logLock)
							{
								arquivo.WriteLine(e.Data);
								arquivo.Flush();
								saida = true;
								linhas++;
							}
							if (linhas <= 8 || linhas % 25 == 0 || e.Data.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
							{
								Adicionar(e.Data);
							}
						}
					};
					process.OutputDataReceived += value;
					process.ErrorDataReceived += value;
					lock (trava)
					{
						processo = process;
						process.Start();
					}
					process.BeginOutputReadLine();
					process.BeginErrorReadLine();
					process.WaitForExit();
					process.WaitForExit();
					lock (trava)
					{
						processo = null;
					}
					VerificarCancelamento();
					houveSaida = saida;
					Adicionar(fileName + ": código " + process.ExitCode);
					if (relatorioLegivel != null)
					{
						relatorioLegivel.RegistrarFerramenta(fileName, process.ExitCode, saida);
					}
					return process.ExitCode;
				}
			}
			finally
			{
				if (arquivo != null)
				{
					((IDisposable)arquivo).Dispose();
				}
			}
		}

		private static string Q(string x)
		{
			return "\"" + x.Replace("\"", "\\\"") + "\"";
		}

		private bool ConfirmarReparo(string logFalha)
		{
			DialogResult resultado = DialogResult.No;
			Invoke((Action)delegate
			{
				resultado = MessageBox.Show(this, "O backup normal falhou. Consulte " + logFalha + ".\n\nSe o erro for senha, permissão, versão incompatível ou serviço parado, corrija a causa e execute novamente.\n\nDeseja tentar reparar uma CÓPIA? O reparo e o backup de recuperação podem perder registros danificados e transações em limbo. O original e a cópia anterior ao reparo permanecem preservados.", "Autorizar reparo da cópia", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation);
			});
			return resultado == DialogResult.Yes;
		}

		private void Relatorio(string texto)
		{
			if (pastaResultado == null || !Directory.Exists(pastaResultado))
			{
				return;
			}
			try
			{
				File.WriteAllText(Path.Combine(pastaResultado, "LEIA_O_RESULTADO.txt"), texto, Encoding.UTF8);
			}
			catch (Exception ex)
			{
				Adicionar("Não foi possível gravar o relatório: " + ex.Message);
			}
		}

		private void AguardarServicoSeParado()
		{
			try
			{
				bool flag = false;
				bool flag2 = false;
				ServiceController[] services = ServiceController.GetServices();
				foreach (ServiceController serviceController in services)
				{
					if (serviceController.ServiceName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) < 0 || serviceController.ServiceName.IndexOf("Guardian", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						serviceController.Dispose();
						continue;
					}
					flag = true;
					if (serviceController.Status == ServiceControllerStatus.Running)
					{
						flag2 = true;
					}
					serviceController.Dispose();
				}
				if (!flag || flag2)
				{
					return;
				}
				Invoke((Action)delegate
				{
					MessageBox.Show(this, "A cópia foi criada, mas não há serviço Firebird ativo. Inicie o serviço agora e clique OK para continuar com o backup.", "Iniciar Firebird", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				});
				VerificarCancelamento();
				ServiceController[] services2 = ServiceController.GetServices();
				foreach (ServiceController serviceController2 in services2)
				{
					if (serviceController2.ServiceName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) >= 0 && serviceController2.ServiceName.IndexOf("Guardian", StringComparison.OrdinalIgnoreCase) < 0 && serviceController2.Status == ServiceControllerStatus.Running)
					{
						serviceController2.Dispose();
						return;
					}
					serviceController2.Dispose();
				}
				throw new Exception("O serviço Firebird continua parado. Inicie-o e execute novamente.");
			}
			catch (Win32Exception)
			{
				Adicionar("Não foi possível consultar os serviços Firebird; o backup tentará continuar.");
			}
		}

		private void Executar(Config c)
		{
			string text = "";
			try
			{
				c.Banco = Path.GetFullPath(c.Banco);
				c.PastaSaida = Path.GetFullPath(c.PastaSaida);
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(c.Banco);
				string text2 = DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
				pastaResultado = Path.Combine(c.PastaSaida, "RECUPERACAO_" + text2);
				Directory.CreateDirectory(pastaResultado);
				relatorioLegivel = new RelatorioLegivel(pastaResultado, c.Banco);
				BeginInvoke((Action)delegate
				{
					abrir.Enabled = true;
				});
				Adicionar("Resultados: " + pastaResultado);
				Relatorio("RECUPERAÃ‡ÃƒO EM ANDAMENTO\r\nBanco de origem: " + c.Banco + "\r\nO arquivo original nÃ£o deve ser substituÃ­do.\r\n");

				InfoODS infoOds = IdentificarODS(c.Banco);
				if (infoOds.Valido)
				{
					relatorioLegivel.RegistrarODS(infoOds.DescricaoCompleta);
					Adicionar("ODS do banco identificada: " + infoOds.DescricaoCompleta);
				}

				long length = new FileInfo(c.Banco).Length;
				try
				{
					DriveInfo driveInfo = new DriveInfo(Path.GetPathRoot(c.PastaSaida));
					if (driveInfo.AvailableFreeSpace < length * 3)
					{
						Adicionar("AVISO: espaÃ§o livre inferior a 3 vezes o tamanho do banco. Verifique o disco antes de prosseguir.");
					}
				}
				catch
				{
				}
				string text3 = Path.Combine(pastaResultado, fileNameWithoutExtension + "_ORIGINAL_COPIA" + Path.GetExtension(c.Banco));
				string text4 = text3;
				string text5 = Path.Combine(pastaResultado, fileNameWithoutExtension + "_BACKUP.fbk");
				string novo = Path.Combine(pastaResultado, fileNameWithoutExtension + "_RECUPERADO.fdb");
				string exe = Path.Combine(c.Bin, "gbak.exe");
				string exe2 = Path.Combine(c.Bin, "gfix.exe");
				string exeGstat = Path.Combine(c.Bin, "gstat.exe");

				Atualizar("1/5 Verificando acesso exclusivo e copiando banco", 2);
				Adicionar("A cÃ³pia requer acesso exclusivo ao arquivo. Feche os usuÃ¡rios e o sistema.");

				bool exclusivo = false;
				while (!exclusivo)
				{
					VerificarCancelamento();
					if (!ArquivoBloqueado(c.Banco))
					{
						exclusivo = true;
						break;
					}

					List<string> processos = BloqueioArquivo.ObterProcessosBloqueando(c.Banco);
					string listaNomes = processos.Count > 0 ? string.Join("\n - ", processos.ToArray()) : "Processo em execuÃ§Ã£o ou serviÃ§o do Windows";
					Adicionar("Arquivo bloqueado por: " + (processos.Count > 0 ? string.Join(", ", processos.ToArray()) : "processo desconhecido"));

					bool temFirebird = false;
					foreach (string p in processos)
					{
						if (p.IndexOf("firebird", StringComparison.OrdinalIgnoreCase) >= 0 ||
							p.IndexOf("fbserver", StringComparison.OrdinalIgnoreCase) >= 0 ||
							p.IndexOf("fbguard", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							temFirebird = true;
							break;
						}
					}

					DialogResult dr = DialogResult.None;
					Invoke((Action)delegate
					{
						string msg = "O arquivo do banco estÃ¡ em uso por outro aplicativo:\n - " + listaNomes + "\n\n";
						if (temFirebird)
						{
							msg += "Deseja que o recuperador tente parar o serviÃ§o do Firebird automaticamente para liberar o arquivo?";
							dr = MessageBox.Show(this, msg, "Banco em Uso", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
						}
						else
						{
							msg += "Feche os aplicativos acima e clique em 'Repetir' para tentar novamente.";
							dr = MessageBox.Show(this, msg, "Banco em Uso", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
						}
					});

					if (dr == DialogResult.Cancel)
					{
						throw new Exception("OperaÃ§Ã£o cancelada pelo usuÃ¡rio porque o arquivo estava bloqueado.");
					}
					else if (dr == DialogResult.Yes)
					{
						Adicionar("Tentando parar serviÃ§os do Firebird para liberar o arquivo...");
						PararServicosFirebird();
						Thread.Sleep(1500);
					}
					else
					{
						Thread.Sleep(1000);
					}
				}

				Copiar(c.Banco, text3, 2, 25);
				relatorioLegivel.RegistrarCopiaOriginal(text3);
				Adicionar("CÃ³pia preservada: " + text3);

				if (File.Exists(exeGstat))
				{
					Atualizar("Analisando cabeÃ§alho e transaÃ§Ãµes (gstat)...", 26);
					Adicionar("Executando gstat -h na cÃ³pia do banco para anÃ¡lise transacional...");
					string logGstatIni = Path.Combine(pastaResultado, "00_gstat_saude_inicial.log");
					InfoGstat gstatIni = AnalisarGstat(exeGstat, text4, logGstatIni, c);
					string descIni = gstatIni.ToString();
					Adicionar("SaÃºde transacional inicial: " + descIni);
					relatorioLegivel.RegistrarSaudeInicial(descIni);
				}

				AguardarServicoSeParado();
				bool houveSaida;
				if (Rodar(exe2, "-validate -full -no_update " + Q(text4), Path.Combine(pastaResultado, "01_diagnostico.log"), c, 30, out houveSaida) != 0 || houveSaida)
				{
					Adicionar("O diagnóstico gerou mensagens. Confira 01_diagnostico.log.");
				}
				int num = Rodar(exe, "-backup -g -verbose " + Q(text4) + " " + Q(text5), Path.Combine(pastaResultado, "02_backup_normal.log"), c, 45, out houveSaida);
				bool flag = false;
				if (num != 0 || !File.Exists(text5) || new FileInfo(text5).Length == 0)
				{
					if (!ConfirmarReparo(Path.Combine(pastaResultado, "02_backup_normal.log")))
					{
						throw new Exception("Backup normal falhou e o reparo não foi autorizado.");
					}
					VerificarCancelamento();
					flag = true;
					relatorioLegivel.RegistrarReparoAutorizado();
					text4 = Path.Combine(pastaResultado, fileNameWithoutExtension + "_TRABALHO_REPARO" + Path.GetExtension(c.Banco));
					Atualizar("3/5 Preservando cópia antes do reparo", 50);
					Copiar(text3, text4, 50, 60);
					relatorioLegivel.RegistrarCopiaReparo(text4);
					if (Rodar(exe2, "-mend -ignore " + Q(text4), Path.Combine(pastaResultado, "03_reparo.log"), c, 65, out houveSaida) != 0)
					{
						throw new Exception("O reparo falhou. Consulte 03_reparo.log.");
					}
					text5 = Path.Combine(pastaResultado, fileNameWithoutExtension + "_BACKUP_APOS_REPARO.fbk");
					if (Rodar(exe, "-backup -g -ignore -limbo -verbose " + Q(text4) + " " + Q(text5), Path.Combine(pastaResultado, "04_backup_apos_reparo.log"), c, 75, out houveSaida) != 0 || !File.Exists(text5) || new FileInfo(text5).Length == 0)
					{
						throw new Exception("O backup após o reparo falhou. Consulte 04_backup_apos_reparo.log.");
					}
				}
				if (Rodar(exe, "-create -verbose " + Q(text5) + " " + Q(novo), Path.Combine(pastaResultado, "05_restauracao.log"), c, 85, out houveSaida) != 0 || !File.Exists(novo) || new FileInfo(novo).Length == 0)
				{
					throw new Exception("A restauração falhou. Não use o banco recuperado parcial. Consulte 05_restauracao.log.");
				}
				num = Rodar(exe2, "-validate -full -no_update " + Q(novo), Path.Combine(pastaResultado, "06_verificacao_final.log"), c, 95, out houveSaida);
				bool alertaValidacao = num != 0 || houveSaida;
				if (File.Exists(exeGstat) && File.Exists(novo))
				{
					Atualizar("Analisando cabeÃ§alho do banco novo (gstat)...", 97);
					Adicionar("Executando gstat -h no banco novo restaurado...");
					string logGstatFim = Path.Combine(pastaResultado, "07_gstat_saude_final.log");
					InfoGstat gstatFim = AnalisarGstat(exeGstat, novo, logGstatFim, c);
					string descFim = gstatFim.ToString();
					Adicionar("SaÃºde transacional final: " + descFim);
					relatorioLegivel.RegistrarSaudeFinal(descFim);
				}
				text = "BANCO RESTAURADO\r\n\r\nOrigem (preservada): " + c.Banco + "\r\nCópia do banco antigo: " + text3 + "\r\nBackup Firebird: " + text5 + "\r\nBanco novo: " + novo + "\r\n\r\n";
				if (alertaValidacao)
				{
					text += "ATENÇÃO: a validação final gerou mensagens. Leia 06_verificacao_final.log antes de usar o banco.\r\n";
				}
				if (flag)
				{
					text += "ATENÇÃO: houve reparo com possível perda de registros ou transações em limbo.\r\n";
				}
				text += "Teste cadastros, movimentações, relatórios e dados recentes no sistema antes de usar o banco restaurado. A integridade dos dados não é garantida apenas por esta ferramenta.\r\n";
				Relatorio(text);
				relatorioLegivel.DefinirResultado("Banco restaurado", null);
				Atualizar(alertaValidacao ? "Restaurado com alerta na verificação" : "Concluído: confira o banco novo e os logs", 100);
				Adicionar("Restauração terminada. Banco novo: " + novo);
				BeginInvoke((Action)delegate
				{
					MessageBox.Show(this, "Banco restaurado em:\n" + novo + "\n\nLeia LEIA_O_RESULTADO.txt e teste o sistema antes de usar a base.", alertaValidacao ? "Restauração com alerta" : "Recuperação concluída", MessageBoxButtons.OK, alertaValidacao ? MessageBoxIcon.Exclamation : MessageBoxIcon.Asterisk);
				});
			}
			catch (OperationCanceledException)
			{
				text = "OPERAÇÃO CANCELADA\r\n\r\nNão use arquivos parciais. O banco original foi preservado.\r\nResultados: " + pastaResultado;
				Relatorio(text);
				if (relatorioLegivel != null)
				{
					relatorioLegivel.DefinirResultado("Operação cancelada", null);
				}
				Adicionar("Operação cancelada. Arquivos parciais permanecem para análise.");
				Atualizar("Cancelado", 0);
			}
			catch (Exception ex2)
			{
				Exception ex3 = ex2;
				text = "RECUPERAÇÃO INTERROMPIDA\r\n\r\n" + ex3.Message + "\r\n\r\nNão use arquivos parciais. Consulte os logs. O banco original foi preservado.\r\nResultados: " + pastaResultado;
				Relatorio(text);
				if (relatorioLegivel != null)
				{
					relatorioLegivel.DefinirResultado("Recuperação interrompida", ex3.Message);
				}
				Adicionar("ERRO: " + ex3.Message);
				Atualizar("Falha: consulte o resultado e os logs", 0);
				BeginInvoke((Action)delegate
				{
					MessageBox.Show(this, ex3.Message + "\n\nConfira a pasta de resultados e os logs.", "Recuperação interrompida", MessageBoxButtons.OK, MessageBoxIcon.Hand);
				});
			}
			finally
			{
				if (relatorioLegivel != null)
				{
					try
					{
						relatorioLegivel.Salvar();
						Adicionar("Relatório em linguagem simples: " + Path.Combine(pastaResultado, "LEIA_O_RESULTADO.txt"));
					}
					catch (Exception ex4)
					{
						Adicionar("Não foi possível completar o relatório: " + ex4.Message);
					}
				}
				c.Senha = null;
				BeginInvoke((Action)delegate
				{
					iniciar.Enabled = true;
					cancelar.Enabled = false;
					compactar.Enabled = (!string.IsNullOrEmpty(pastaResultado) && Directory.Exists(pastaResultado));
					emExecucao = false;
				});
			}
		}
	}
}

namespace FirebirdRecuperador
{
	internal sealed class Config
	{
		public string Banco;

		public string PastaSaida;

		public string Bin;

		public string Usuario;

		public string Senha;
	}
}
