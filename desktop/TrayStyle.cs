using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class TrayStyle:ToolStripRenderer {
 public static readonly Color Paper=Color.FromArgb(252,251,246), Pine=Color.FromArgb(32,77,65), Mint=Color.FromArgb(228,240,232);
 readonly ContextMenuStrip root;
 readonly Icon icon;
 public string Current="红轴";

 public float Scale=1;
 public static readonly string[] Glyphs={"\uE80F","\uE767","\uE765","","","\uE72E","\uE7B5","","\uE7E8"};
 public TrayStyle(ContextMenuStrip menu,Icon image){root=menu;icon=image;}
 public int Px(int n){return (int)Math.Round(Scale*n);}
 public void LayoutMenu(ToolStripDropDownMenu m){
  m.ShowImageMargin=false;m.ShowCheckMargin=false;m.Renderer=this;m.BackColor=Paper;
  m.Padding=new Padding(Px(2));
  int width=Px(m==root?218:166),height=m.Padding.Vertical;
  foreach(ToolStripItem item in m.Items){
   int index=m.Items.IndexOf(item);
   item.AutoSize=false;
   item.Margin=Padding.Empty;
   item.Size=new Size(m==root && item is ToolStripMenuItem ? width+m.Padding.Horizontal : width,Px(item is ToolStripSeparator?6:m!=root?25:index==0?38:30));
   height+=item.Height;
  }
  if(m==root){m.AutoSize=false;m.Size=new Size(width+m.Padding.Horizontal,height);}
  m.PerformLayout();
  m.SizeChanged-=ResizeCorners;
  m.SizeChanged+=ResizeCorners;
  ResizeCorners(m,EventArgs.Empty);
 }
 void ResizeCorners(object sender,EventArgs args){
  var m=(ToolStrip)sender;
  if(m.Width<2||m.Height<2)return;
  using(var path=Outline(m.ClientRectangle,Px(12)))m.Region=new Region(path);
 }
 static GraphicsPath Outline(Rectangle r,int radius){
   var path=new GraphicsPath();
   radius=Math.Min(radius,Math.Min(r.Width,r.Height)/2);
   int d=radius*2;
   path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);
   path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);
   path.CloseFigure();return path;
 }
 public static void Round(Graphics g,Color c,Rectangle r,int radius){
  using(var b=new SolidBrush(c))using(var path=Outline(r,radius))g.FillPath(b,path);
 }
 public void Label(Graphics g,string text,int x,int y,int width,Color color,int size,bool bold=false,bool glyph=false,bool right=false){
  using(var f=new Font(glyph?"Segoe MDL2 Assets":"Microsoft YaHei UI",size*Scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  TextRenderer.DrawText(g,text,f,new Rectangle(x,y-Px(12),width,Px(24)),color,(right?TextFormatFlags.Right:TextFormatFlags.Left)|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
 }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Paper);}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
  var r=e.ToolStrip.ClientRectangle;
  if(r.Width<4||r.Height<4)return;
  r.Width--;r.Height--;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Outline(r,Px(12)))
  using(var pen=new Pen(Color.FromArgb(192,207,197)))e.Graphics.DrawPath(pen,path);
 }
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
  using(var p=new Pen(Color.FromArgb(223,228,220)))e.Graphics.DrawLine(p,Px(10),e.Item.Height/2,e.Item.Width-Px(10),e.Item.Height/2);
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){}
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){}
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){}
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  var it=(ToolStripMenuItem)e.Item;int i=e.ToolStrip.Items.IndexOf(it),w=it.Width,y=it.Height/2;
  bool main=e.ToolStrip==root;
  Color ink=Color.FromArgb(35,52,46),muted=Color.FromArgb(83,110,99);
  var rect=new Rectangle(Px(2),1,w-2*Px(2),it.Height-2);
  if(main&&i==0){
   Round(g,it.Selected?Color.FromArgb(46,100,84):Pine,rect,Px(9));
   g.DrawIcon(icon,new Rectangle(Px(13),y-Px(12),Px(24),Px(24)));
   Label(g,"Switch Lab",Px(44),y,Px(90),Paper,14,true);
   Label(g,"打开试听室",w-Px(91),y,Px(63),Mint,11);
   Label(g,"\uE8A7",w-Px(26),y,Px(19),Paper,12,false,true);return;
  }
  if(it.Selected)Round(g,Mint,rect,Px(7));
  if(!main){
   if(it.Checked)Label(g,"\uE73E",Px(9),y,Px(20),Pine,14,false,true);
   Label(g,it.Text,Px(27),y,w-Px(34),it.Checked?Pine:ink,12,it.Checked);return;
  }
  if(i==8)ink=Color.FromArgb(161,62,51);
  Label(g,Glyphs[i],Px(14),y,Px(18),i==8?ink:Pine,14,false,true);
  Label(g,it.Text,Px(37),y,Px(114),ink,12);
  if(i==1||i==6){
   if(i==1)Label(g,it.ShortcutKeyDisplayString,w-Px(123),y,Px(77),muted,10);
   int x=w-Px(42);
   Round(g,it.Checked?Pine:Color.FromArgb(171,182,176),new Rectangle(x,y-Px(8),Px(28),Px(16)),Px(8));
   g.FillEllipse(Brushes.White,x+Px(it.Checked?14:2),y-Px(6),Px(12),Px(12));
  }
  if(it.HasDropDownItems){
   if(i==2)Label(g,Current,w-Px(131),y,Px(98),Pine,12,true,false,true);
   Label(g,"\uE76C",w-Px(26),y,Px(18),muted,12,false,true);
  }
 }
}
sealed class TrayVolume:Control {
 readonly TrayStyle style;
 public int Value;
 public Action<int> Changed;
 public TrayVolume(TrayStyle s){style=s;DoubleBuffered=true;BackColor=TrayStyle.Paper;AccessibleName="音量";AccessibleRole=AccessibleRole.Slider;Cursor=Cursors.Hand;}
 int P(int n){return style.Px(n);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  int y=Height/2,start=P(34),end=Width-P(55),x=start+(end-start)*Value/100;
  style.Label(g,Value==0?"\uE74F":"\uE995",P(10),y,P(20),TrayStyle.Pine,14,false,true);
  using(var p=new Pen(Color.FromArgb(209,222,214),P(4))){
   p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,start,y,end,y);
   p.Color=TrayStyle.Pine;g.DrawLine(p,start,y,x,y);
  }
  using(var b=new SolidBrush(TrayStyle.Pine))g.FillEllipse(b,x-P(7),y-P(7),P(14),P(14));
  style.Label(g,Value+"%",Width-P(49),y,P(39),TrayStyle.Pine,11,true,false,true);
 }
 void Set(int n){Value=Math.Max(0,Math.Min(100,n));Invalidate();Changed(Value);}
 void Slide(int x){Set((int)Math.Round(100.0*(x-P(34))/Math.Max(1,Width-P(89))));}
 int previous=65;
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  if(e.X<P(29)){if(Value>0){previous=Value;Set(0);}else Set(previous);return;}
  if(e.X<=Width-P(45)){Capture=true;Slide(e.X);}
 }
 protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Slide(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
 protected override void OnMouseWheel(MouseEventArgs e){Set(Value+Math.Sign(e.Delta)*5);}
}
