using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FirebirdRecuperador
{
    internal static class TemaNativoUI
    {
        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr janela,string tema,string classe);
        public static void Aplicar(Control c,bool escuro)
        {
            if(!c.IsHandleCreated)return;
            try{SetWindowTheme(c.Handle,escuro?"DarkMode_Explorer":"Explorer",null);}catch{}
        }
    }
    internal sealed class CoresUI
    {
        public bool Escuro;
        public Color Fundo, Superficie, Campo, Texto, Secundario, Borda, Azul, Desativado;
        public Color BordaPainel, Emblema, Icone, Cabecalho, Trilho, BotaoInativo;
        public static CoresUI Criar(bool escuro)
        {
            return new CoresUI { Escuro = escuro,
                Fundo = escuro ? Color.FromArgb(12, 22, 38) : Color.FromArgb(239, 246, 255),
                Superficie = escuro ? Color.FromArgb(19, 31, 48) : Color.White,
                Campo = escuro ? Color.FromArgb(15, 26, 43) : Color.FromArgb(252, 253, 255),
                Texto = escuro ? Color.FromArgb(240, 245, 255) : Color.FromArgb(14, 22, 53),
                Secundario = escuro ? Color.FromArgb(174, 194, 223) : Color.FromArgb(82, 104, 143),
                Borda = escuro ? Color.FromArgb(57, 80, 112) : Color.FromArgb(201, 215, 237),
                BordaPainel = escuro ? Color.FromArgb(36, 59, 88) : Color.FromArgb(222, 235, 252),
                Emblema = escuro ? Color.FromArgb(28, 52, 83) : Color.FromArgb(231, 241, 255),
                Icone = escuro ? Color.FromArgb(174, 213, 255) : Color.FromArgb(29, 53, 94),
                Cabecalho = escuro ? Color.FromArgb(16, 31, 51) : Color.FromArgb(247, 251, 255),
                Trilho = escuro ? Color.FromArgb(35, 52, 76) : Color.FromArgb(218, 227, 240),
                BotaoInativo = escuro ? Color.FromArgb(26, 41, 62) : Color.FromArgb(240, 244, 249),
                Azul = Color.FromArgb(0, 112, 244),
                Desativado = escuro ? Color.FromArgb(138, 158, 188) : Color.FromArgb(131, 150, 180) };
        }
    }
    internal static class DesenhoUI
    {
        public static float Escala=1F;
        public static int U(int valor){return (int)Math.Round(valor*Escala);}
        public static GraphicsPath Arredondado(Rectangle r, int raio)
        {
            GraphicsPath p = new GraphicsPath(); if(r.Width<1||r.Height<1)return p;
            float d = Math.Min(raio * 2F, Math.Min(r.Width,r.Height));
            if(d<=0){p.AddRectangle(r);return p;}
            p.AddArc(r.Left, r.Top, d, d, 180, 90); p.AddArc(r.Right-d, r.Top, d, d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.Left,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p;
        }
        public static void Icone(Graphics g, string tipo, Rectangle r, Color c)
        {
            GraphicsState estado=g.Save();
            g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/24F,r.Height/24F);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(c, 1.8F))
            using (SolidBrush b = new SolidBrush(c))
            {
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                if (tipo == "lua") using(GraphicsPath lua=new GraphicsPath()){
                    lua.AddBezier(21,13,20.3F,17.9F,16.1F,21.1F,11.3F,20.6F);
                    lua.AddBezier(11.3F,20.6F,6.5F,20.1F,3,16.1F,3,11.4F);
                    lua.AddBezier(3,11.4F,3,6.8F,6.5F,3.3F,11,3);
                    lua.AddBezier(11,3,8.2F,7.5F,11.5F,14,17,14);
                    lua.AddBezier(17,14,18.5F,14,20,13.6F,21,13);lua.CloseFigure();g.DrawPath(p,lua);
                }
                else if (tipo == "sol") { g.DrawEllipse(p,8,8,8,8); for(int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(p,12+(float)Math.Cos(a)*8,12+(float)Math.Sin(a)*8,12+(float)Math.Cos(a)*10.5F,12+(float)Math.Sin(a)*10.5F);} }
                else if (tipo == "seta") g.DrawLines(p,new Point[]{new Point(6,9),new Point(12,15),new Point(18,9)});
                else if (tipo == "iniciar") g.FillPolygon(b,new Point[]{new Point(6,3),new Point(21,12),new Point(6,21)});
                else if (tipo == "cancelar") using(GraphicsPath stop=Arredondado(new Rectangle(5,5,14,14),2))g.FillPath(b,stop);
                else if (tipo == "zip") using(GraphicsPath zip=Arredondado(new Rectangle(4,4,16,16),2)){
                    g.DrawPath(p,zip);g.DrawLine(p,12,4,12,13);g.DrawLine(p,10,6,12,6);g.DrawLine(p,12,8,14,8);g.DrawLine(p,10,10,12,10);g.FillRectangle(b,10,13,4,4);
                }
                else if (tipo == "pasta") using(GraphicsPath pasta=new GraphicsPath()){
                    pasta.AddLines(new Point[]{new Point(3,7),new Point(3,4),new Point(9,4),new Point(12,7),new Point(21,7),new Point(21,20),new Point(3,20)});pasta.CloseFigure();g.DrawPath(p,pasta);g.DrawLine(p,3,9,21,9);
                }
                else if(tipo=="arquivo"||tipo=="log"){
                    using(GraphicsPath folha=new GraphicsPath()){
                        folha.AddLines(new Point[]{new Point(6,3),new Point(14,3),new Point(19,8),new Point(19,21),new Point(6,21)});folha.CloseFigure();g.DrawPath(p,folha);
                    }
                    g.DrawLines(p,new Point[]{new Point(13,3),new Point(13,9),new Point(19,9)});
                    if(tipo=="log"){g.DrawLine(p,9,13,16,13);g.DrawLine(p,9,17,14,17);}
                }
                else if(tipo=="usuario"){
                    g.DrawEllipse(p,8,3,8,8);g.DrawArc(p,4,14,16,12,180,180);g.DrawLine(p,4,20,20,20);
                }
                else if(tipo=="senha"){
                    using(GraphicsPath trava=Arredondado(new Rectangle(5,10,14,11),2))g.DrawPath(p,trava);
                    g.DrawArc(p,8,3,8,12,180,180);g.DrawLine(p,8,7,8,10);g.DrawLine(p,16,7,16,10);g.FillEllipse(b,11,14,2,2);g.DrawLine(p,12,16,12,18);
                }
                else if(tipo=="configuracao"){
                    using(GraphicsPath engrenagem=new GraphicsPath()){
                        PointF[] pontos=new PointF[32];
                        for(int i=0;i<32;i++){double a=(i*11.25-5.625)*Math.PI/180;float raio=(i%4==0||i%4==3)?10F:7.5F;pontos[i]=new PointF(12+(float)Math.Cos(a)*raio,12+(float)Math.Sin(a)*raio);}
                        engrenagem.AddPolygon(pontos);g.DrawPath(p,engrenagem);g.DrawEllipse(p,8.5F,8.5F,7,7);
                    }
                }
            }
            g.Restore(estado);
        }
        public static void Banco(Graphics g, Rectangle r)
        {
            GraphicsState estado=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/64F,r.Height/64F);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(LinearGradientBrush azul=new LinearGradientBrush(new Rectangle(4,5,48,50),Color.FromArgb(63,160,255),Color.FromArgb(0,94,215),90))
            using(Pen linha=new Pen(Color.FromArgb(226,243,255),1.8F)){
                g.FillRectangle(azul,5,14,44,32);g.FillEllipse(azul,5,38,44,16);g.FillEllipse(azul,5,6,44,16);
                g.DrawEllipse(linha,5,6,44,16);g.DrawArc(linha,5,22,44,16,0,180);g.DrawArc(linha,5,37,44,16,0,180);
            }
            using(SolidBrush azul=new SolidBrush(Color.FromArgb(0,103,225)))using(Pen branco=new Pen(Color.White,2)){
                g.FillEllipse(azul,34,35,28,28);g.DrawEllipse(branco,34,35,28,28);g.DrawArc(branco,41,42,14,14,35,285);g.DrawLines(branco,new Point[]{new Point(54,40),new Point(54,46),new Point(48,46)});
            }g.Restore(estado);
        }
    }
    internal sealed class CabecalhoUI : Panel
    {
        public CoresUI Cores;
        public CabecalhoUI(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.UserPaint,true);}
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if(Cores==null)return;
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(LinearGradientBrush fundo=new LinearGradientBrush(ClientRectangle,Cores.Cabecalho,Cores.Fundo,10F))g.FillRectangle(fundo,ClientRectangle);
            using(SolidBrush azul=new SolidBrush(Color.FromArgb(Cores.Escuro?20:30,58,148,255))){
                g.FillPolygon(azul,new Point[]{new Point(Width-DesenhoUI.U(188),Height),new Point(Width-DesenhoUI.U(104),0),new Point(Width,0),new Point(Width,Height)});
                g.FillPolygon(azul,new Point[]{new Point(Width-DesenhoUI.U(83),Height),new Point(Width,DesenhoUI.U(31)),new Point(Width,Height)});
            }
            if(Width>DesenhoUI.U(700)){
                GraphicsState estado=g.Save();g.TranslateTransform(Width-DesenhoUI.U(125),DesenhoUI.U(17));g.ScaleTransform(DesenhoUI.Escala,DesenhoUI.Escala);
                using(SolidBrush b=new SolidBrush(Color.FromArgb(Cores.Escuro?44:38,42,139,247)))
                using(Pen p=new Pen(Color.FromArgb(Cores.Escuro?28:130,Cores.Escuro?100:255,Cores.Escuro?170:255,255),1.4F)){
                    g.FillRectangle(b,0,12,52,36);g.FillEllipse(b,0,36,52,22);g.FillEllipse(b,0,0,52,22);
                    g.DrawEllipse(p,0,0,52,22);g.DrawArc(p,0,18,52,22,0,180);g.DrawArc(p,0,36,52,22,0,180);
                }g.Restore(estado);
            }
            DesenhoUI.Banco(g,new Rectangle(DesenhoUI.U(22),DesenhoUI.U(10),DesenhoUI.U(58),DesenhoUI.U(58)));
        }
    }
    internal sealed class IconeUI : Control
    {
        public CoresUI Cores;public string Tipo;public bool Emblema=true;
        public IconeUI(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;TabStop=false;}
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);if(Cores==null)return;Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            if(Tipo=="estado"){
                Rectangle r=new Rectangle(DesenhoUI.U(2),DesenhoUI.U(2),Width-DesenhoUI.U(4),Height-DesenhoUI.U(4));
                using(SolidBrush halo=new SolidBrush(Cores.Escuro?Color.FromArgb(42,91,63):Color.FromArgb(205,238,213)))g.FillEllipse(halo,r);
                r.Inflate(-DesenhoUI.U(2),-DesenhoUI.U(2));using(SolidBrush verde=new SolidBrush(Cores.Escuro?Color.FromArgb(97,220,128):Color.FromArgb(87,184,107)))g.FillEllipse(verde,r);return;
            }
            if(Emblema)using(SolidBrush b=new SolidBrush(Cores.Emblema))g.FillEllipse(b,1,1,Width-2,Height-2);
            int tamanho=DesenhoUI.U(Emblema?17:16);
            DesenhoUI.Icone(g,Tipo,new Rectangle((Width-tamanho)/2,(Height-tamanho)/2,tamanho,tamanho),Cores.Icone);
        }
    }
    internal sealed class BotaoUI : Button
    {
        public CoresUI Cores;
        public string Icone;
        public bool Primario, Circular, Discreto;
        private bool sobre, pressionado;
        public BotaoUI()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,true);
            FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0; Cursor=Cursors.Hand; Font=new Font("Segoe UI",9F); UseVisualStyleBackColor=false;
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);sobre=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);sobre=false;pressionado=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressionado=true;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressionado=false;Invalidate();}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);sobre=false;pressionado=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e)
        {
            if(Cores==null)return;
            Graphics g=e.Graphics;
            if(Parent is CabecalhoUI){GraphicsState estado=g.Save();g.TranslateTransform(-Left,-Top);InvokePaintBackground(Parent,new PaintEventArgs(g,new Rectangle(Left,Top,Width,Height)));g.Restore(estado);}
            else g.Clear(Parent==null?Cores.Fundo:Parent.BackColor);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Color fundo=!Enabled?Cores.BotaoInativo:Primario?Cores.Azul:Cores.Campo;
            if(Discreto)fundo=BackColor;
            if(sobre&&Enabled)fundo=Primario?Color.FromArgb(0,95,215):(Cores.Escuro?Color.FromArgb(31,47,68):Color.FromArgb(237,245,255));
            if(pressionado&&Enabled)fundo=Primario?Color.FromArgb(0,80,185):Cores.Campo;
            Color texto=!Enabled?Cores.Desativado:Primario?Color.White:Cores.Texto;
            Rectangle r=new Rectangle(DesenhoUI.U(1),DesenhoUI.U(1),Width-DesenhoUI.U(3),Height-DesenhoUI.U(3));
            using(GraphicsPath p=DesenhoUI.Arredondado(r,Circular?Height/2-DesenhoUI.U(2):DesenhoUI.U(6)))
            using(SolidBrush b=new SolidBrush(fundo))
            using(Pen borda=new Pen(Focused?Cores.Azul:Cores.Borda,(Focused?1.8F:1)*DesenhoUI.Escala)) {
                if(Primario&&Enabled){using(LinearGradientBrush gradiente=new LinearGradientBrush(r,fundo,Color.FromArgb(Math.Max(0,fundo.R-4),Math.Max(0,fundo.G-12),Math.Max(0,fundo.B-14)),90))g.FillPath(gradiente,p);}
                else g.FillPath(b,p);
                if((!Primario||!Enabled||Focused)&&(!Discreto||sobre||Focused))g.DrawPath(borda,p);
            }
            if(Circular||String.IsNullOrEmpty(Text)){int ic=DesenhoUI.U(Circular?18:14);DesenhoUI.Icone(g,Icone,new Rectangle((Width-ic)/2,(Height-ic)/2,ic,ic),texto);return;}
            int iw=String.IsNullOrEmpty(Icone)?0:DesenhoUI.U(27);
            int tw=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding).Width;
            int inicio=Math.Max(DesenhoUI.U(10),(Width-tw-iw)/2);
            Color tintaIcone=!Enabled?Cores.Desativado:Primario?Color.White:Cores.Azul;
            if(iw>0)DesenhoUI.Icone(g,Icone,new Rectangle(inicio,(Height-DesenhoUI.U(18))/2,DesenhoUI.U(18),DesenhoUI.U(18)),tintaIcone);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(inicio+iw,0,Width-inicio-iw-DesenhoUI.U(8),Height),texto,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
        }
    }
    internal sealed class SuperficieUI : Panel
    {
        public CoresUI Cores;
        public SuperficieUI(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.UserPaint,true);}
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if(Cores==null){base.OnPaintBackground(e);return;}
            e.Graphics.Clear(Parent==null?Cores.Fundo:Parent.BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(GraphicsPath p=DesenhoUI.Arredondado(new Rectangle(DesenhoUI.U(1),DesenhoUI.U(1),Width-DesenhoUI.U(3),Height-DesenhoUI.U(3)),DesenhoUI.U(14)))
            using(SolidBrush b=new SolidBrush(Cores.Superficie))
            using(Pen borda=new Pen(Cores.BordaPainel,DesenhoUI.Escala)){e.Graphics.FillPath(b,p);e.Graphics.DrawPath(borda,p);}
        }
    }
    internal sealed class CampoUI : Panel
    {
        public Control Editor; public CoresUI Cores; private bool foco;
        public void DefinirDica(string texto)
        {
            EntradaUI caixa=Editor as EntradaUI;
            if(caixa!=null)caixa.Dica=texto;
        }
        public CampoUI(Control editor)
        {
            Editor=editor; SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.UserPaint,true);
            TextBox t=editor as TextBox;if(t!=null)t.BorderStyle=BorderStyle.None;
            if(t==null || !t.Multiline)editor.Font=new Font("Segoe UI",9F);Controls.Add(editor);
            editor.Enter+=delegate{foco=true;Invalidate();};editor.Leave+=delegate{foco=false;Invalidate();};
            Click+=delegate{editor.Focus();};
        }
        protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);if(Editor!=null && Editor.Dock==DockStyle.None){int altura=Editor is ComboUI?Height-DesenhoUI.U(6):Editor.Height;Editor.SetBounds(DesenhoUI.U(11),(Height-altura)/2,Math.Max(1,Width-DesenhoUI.U(22)),altura);}}
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if(Cores==null)return;e.Graphics.Clear(Parent.BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(GraphicsPath p=DesenhoUI.Arredondado(new Rectangle(DesenhoUI.U(1),DesenhoUI.U(1),Width-DesenhoUI.U(3),Height-DesenhoUI.U(3)),DesenhoUI.U(6)))
            using(SolidBrush b=new SolidBrush(Cores.Campo))
            using(Pen borda=new Pen(foco?Cores.Azul:Cores.Borda,(foco?1.8F:1)*DesenhoUI.Escala)){e.Graphics.FillPath(b,p);e.Graphics.DrawPath(borda,p);}
        }
    }
    internal sealed class EntradaUI : TextBox
    {
        public string Dica; public CoresUI Cores;
        protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if((m.Msg!=0xF&&m.Msg!=0x317&&m.Msg!=0x318)||Cores==null||TextLength!=0||Focused||String.IsNullOrEmpty(Dica)||UseSystemPasswordChar)return;
            using(Graphics g=m.Msg==0xF?Graphics.FromHwnd(Handle):Graphics.FromHdc(m.WParam))
                TextRenderer.DrawText(g,Dica,Font,ClientRectangle,Cores.Secundario,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        }
    }
    internal sealed class ComboUI : UserControl
    {
        private readonly TextBox editor=new TextBox();
        private readonly BotaoUI seta=new BotaoUI();
        private readonly ListBox lista=new ListBox();
        private readonly ToolStripDropDown menu=new ToolStripDropDown();
        private CoresUI cores;
        public CoresUI Cores { get{return cores;} set{cores=value;AplicarCores();} }
        public ListBox.ObjectCollection Items {get{return lista.Items;}}
        public int SelectedIndex {get{return lista.SelectedIndex;}set{lista.SelectedIndex=value;if(value>=0)Text=lista.Items[value].ToString();}}
        public bool DroppedDown {get{return menu.Visible;}set{if(value)Abrir();else menu.Close();}}
        public override string Text {get{return editor==null?base.Text:editor.Text;}set{if(editor==null)base.Text=value;else editor.Text=value;}}
        public ComboUI()
        {
            Height=DesenhoUI.U(28);TabStop=false;editor.BorderStyle=BorderStyle.None;
            Controls.Add(editor);Controls.Add(seta);seta.Icone="seta";seta.Discreto=true;seta.TabStop=false;seta.AccessibleName="Mostrar instalações Firebird";
            editor.TextChanged+=delegate{base.OnTextChanged(EventArgs.Empty);};
            editor.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.F4||(e.Alt&&e.KeyCode==Keys.Down)){DroppedDown=!DroppedDown;e.SuppressKeyPress=true;}};
            seta.Click+=delegate{DroppedDown=!DroppedDown;};
            lista.BorderStyle=BorderStyle.None;lista.DrawMode=DrawMode.OwnerDrawFixed;
            lista.DrawItem+=delegate(object sender,DrawItemEventArgs e){if(e.Index<0||cores==null)return;bool selected=(e.State&DrawItemState.Selected)!=0;using(SolidBrush brush=new SolidBrush(selected?cores.Azul:cores.Campo))e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,lista.Items[e.Index].ToString(),Font,e.Bounds,selected?Color.White:cores.Texto,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};
            lista.MouseUp+=delegate{Confirmar();};
            lista.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Enter){Confirmar();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){menu.Close();e.SuppressKeyPress=true;}};
            ToolStripControlHost host=new ToolStripControlHost(lista){AutoSize=false,Margin=Padding.Empty,Padding=Padding.Empty};
            menu.Items.Add(host);menu.Padding=Padding.Empty;menu.AutoSize=false;
            menu.Closed+=delegate{if(!IsDisposed&&editor.IsHandleCreated)editor.Focus();};
            Enter+=delegate{editor.Focus();};
        }
        private void Confirmar(){if(lista.SelectedIndex>=0)Text=lista.SelectedItem.ToString();menu.Close();}
        private void Abrir()
        {
            if(Items.Count==0)return;
            int h=Math.Min(DesenhoUI.U(220),Math.Max(DesenhoUI.U(42),Items.Count*(Font.Height+DesenhoUI.U(12))+DesenhoUI.U(4)));
            menu.Size=new Size(Width,h);((ToolStripControlHost)menu.Items[0]).Size=new Size(Width,h);lista.Size=new Size(Width,h);lista.ItemHeight=Font.Height+DesenhoUI.U(12);
            menu.Show(this,new Point(0,Height+DesenhoUI.U(3)));lista.Focus();
        }
        private void AplicarCores(){if(cores==null)return;BackColor=editor.BackColor=lista.BackColor=menu.BackColor=cores.Campo;editor.ForeColor=lista.ForeColor=cores.Texto;seta.Cores=cores;seta.BackColor=cores.Campo;seta.Invalidate();lista.Invalidate();}
        protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);if(editor!=null)editor.Font=Font;if(lista!=null)lista.Font=Font;}
        protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);if(editor==null)return;editor.SetBounds(0,Math.Max(0,(Height-editor.Height)/2),Math.Max(1,Width-DesenhoUI.U(32)),editor.Height);seta.SetBounds(Width-DesenhoUI.U(28),0,DesenhoUI.U(28),Height);}
        protected override void Dispose(bool disposing){if(disposing)menu.Dispose();base.Dispose(disposing);}
    }
    internal sealed class ProgressoUI : Control
    {
        public CoresUI Cores; private int valor; public int Maximum=100;
        public int Value {get{return valor;}set{valor=Math.Max(0,Math.Min(100,value));Invalidate();}}
        public ProgressoUI(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);}
        protected override void OnPaint(PaintEventArgs e)
        {
            if(Cores==null)return;e.Graphics.Clear(Parent.BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(GraphicsPath p=DesenhoUI.Arredondado(new Rectangle(0,0,Width-1,Height-1),DesenhoUI.U(4)))using(SolidBrush b=new SolidBrush(Cores.Trilho))e.Graphics.FillPath(b,p);
            int w=(int)((Width-1)*valor/100.0);if(w>0)using(GraphicsPath p=DesenhoUI.Arredondado(new Rectangle(0,0,w,Height-1),DesenhoUI.U(4)))using(SolidBrush b=new SolidBrush(Cores.Azul))e.Graphics.FillPath(b,p);
        }
    }
}
