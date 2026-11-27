using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Explicit activation lets the menu dismiss normally. Keep its native window a
// tool window from creation so Explorer never adds a taskbar / Alt+Tab entry.
sealed class BatteryMenu:ContextMenuStrip {
 protected override CreateParams CreateParams{get{var parameters=base.CreateParams;parameters.ExStyle=(parameters.ExStyle|0x80)&~0x40000;return parameters;}}
}

sealed class MenuInfo {
 internal string Icon,Subtitle,Value;
 internal bool Toggle,Danger;
 internal MenuInfo(string icon,string subtitle="",bool toggle=false,bool danger=false,string value=""){Icon=icon;Subtitle=subtitle;Toggle=toggle;Danger=danger;Value=value;}
}

sealed class ModernMenuRenderer:ToolStripProfessionalRenderer,IDisposable {
 internal static readonly Color Background=Color.FromArgb(24,27,34),Surface=Color.FromArgb(33,38,47),Hover=Color.FromArgb(43,50,62),Ink=Color.FromArgb(239,243,249),Muted=Color.FromArgb(148,159,179),Accent=Color.FromArgb(147,225,199);
 internal readonly Font Body=new Font("Segoe UI",9.5f),Small=new Font("Segoe UI",8f),Title=new Font("Segoe UI Semibold",12f),Section=new Font("Segoe UI Semibold",7.5f),Number=new Font("Segoe UI Semibold",12f);
 internal float Scale=1;
 internal int P(float v){return (int)Math.Round(v*Scale);}
 internal static GraphicsPath Round(RectangleF r,float radius){var p=new GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 internal void Text(Graphics g,string text,Font font,Color color,RectangleF box,StringAlignment align=StringAlignment.Near){using(var b=new SolidBrush(color))using(var format=new StringFormat{Alignment=align,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(text,font,b,box,format);}
 internal void Configure(ToolStrip strip,bool root){strip.Renderer=this;strip.BackColor=Background;strip.ForeColor=Ink;strip.Font=Body;strip.Padding=new Padding(P(7),P(7),P(7),P(7));strip.AutoSize=false;int height=strip.Padding.Vertical;
  var dropdown=strip as ToolStripDropDownMenu;if(dropdown!=null){dropdown.ShowImageMargin=false;dropdown.ShowCheckMargin=false;}
  foreach(ToolStripItem item in strip.Items){item.AutoSize=false;item.Margin=Padding.Empty;item.Padding=Padding.Empty;
   var header=item as ModernMenuHeader;if(header!=null)item.Size=new Size(P(314),P(111));
   else if(item is ToolStripSeparator)item.Size=new Size(P(314),P(13));
   else if(item is ToolStripLabel)item.Size=new Size(P(314),P(25));
   else {var info=item.Tag as MenuInfo;item.Size=new Size(P(314),P(info!=null&&!string.IsNullOrEmpty(info.Subtitle)?49:37));}
   height+=item.Height;
   var menu=item as ToolStripMenuItem;if(menu!=null&&menu.HasDropDownItems)Configure(menu.DropDown,false);
  }strip.Size=new Size(P(328),height);
 }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Background);}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var pen=new Pen(Color.FromArgb(62,70,85)))using(var path=Round(new RectangleF(.5f,.5f,e.ToolStrip.Width-1,e.ToolStrip.Height-1),P(11)))g.DrawPath(pen,path);}
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
 protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e){}
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){}
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){if(e.Item.Selected||e.Item.Pressed){var info=e.Item.Tag as MenuInfo;var color=info!=null&&info.Danger?Color.FromArgb(65,37,45):Hover;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var b=new SolidBrush(color))using(var path=Round(new RectangleF(1,1,e.Item.Width-2,e.Item.Height-2),P(7)))g.FillPath(b,path);}}
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){using(var pen=new Pen(Color.FromArgb(48,55,68)))e.Graphics.DrawLine(pen,P(11),e.Item.Height/2,e.Item.Width-P(11),e.Item.Height/2);}
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var pen=new Pen(Muted,1.4f*Scale)){float x=e.Item.Width-P(18),y=e.Item.Height/2f;g.DrawLines(pen,new[]{new PointF(x-P(2),y-P(4)),new PointF(x+P(2),y),new PointF(x-P(2),y+P(4))});}}
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
  if(e.Item is ToolStripLabel){Text(g,e.Item.Text,Section,Muted,new RectangleF(P(11),0,e.Item.Width-P(22),e.Item.Height));return;}
  var item=e.Item as ToolStripMenuItem;if(item==null){base.OnRenderItemText(e);return;}
  var info=item.Tag as MenuInfo??new MenuInfo("dot");var ink=info.Danger?Color.FromArgb(247,155,166):item.Enabled?Ink:Muted;
  if(!item.Checked||info.Toggle)Icon(g,info.Icon,new PointF(P(19),e.Item.Height/2f),info.Danger?ink:Muted);
  int right=info.Toggle?P(58):item.HasDropDownItems?P(32):!string.IsNullOrEmpty(info.Value)?P(70):P(12);
  bool sub=!string.IsNullOrEmpty(info.Subtitle);
  Text(g,item.Text,Body,ink,new RectangleF(P(40),sub?P(5):0,item.Width-P(40)-right,sub?P(23):item.Height));
  if(sub)Text(g,info.Subtitle,Small,Muted,new RectangleF(P(40),P(27),item.Width-P(40)-right,P(16)));
  if(info.Toggle){var rect=new RectangleF(item.Width-P(48),item.Height/2f-P(9),P(35),P(18));using(var path=Round(rect,P(9)))using(var b=new SolidBrush(item.Checked?Accent:Color.FromArgb(68,77,94)))g.FillPath(b,path);using(var knob=new SolidBrush(item.Checked?Color.FromArgb(24,54,44):Color.FromArgb(218,225,237)))g.FillEllipse(knob,item.Checked?rect.Right-P(15):rect.X+P(3),rect.Y+P(3),P(12),P(12));}
  else if(!string.IsNullOrEmpty(info.Value))Text(g,info.Value,Body,item.Checked?Accent:Muted,new RectangleF(item.Width-P(71),0,P(59),item.Height),StringAlignment.Far);
  if(item.Checked&&!info.Toggle){using(var pen=new Pen(Accent,1.8f*Scale)){g.DrawLines(pen,new[]{new PointF(P(14),item.Height/2f),new PointF(P(18),item.Height/2f+P(4)),new PointF(P(24),item.Height/2f-P(4))});}}
 }
 internal void Icon(Graphics g,string icon,PointF center,Color color){var state=g.Save();g.TranslateTransform(center.X,center.Y);g.ScaleTransform(Scale,Scale);using(var pen=new Pen(color,1.35f)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
  switch(icon){
   case "mouse":using(var path=Round(new RectangleF(-5.5f,-8,11,16),5))g.DrawPath(pen,path);g.DrawLine(pen,0,-6,0,-2);break;
   case "headset":g.DrawArc(pen,-7,-8,14,16,180,180);using(var l=Round(new RectangleF(-8,-1,4,8),1.5f))using(var r=Round(new RectangleF(4,-1,4,8),1.5f)){g.DrawPath(pen,l);g.DrawPath(pen,r);}break;
   case "refresh":g.DrawArc(pen,-6,-6,12,12,35,290);g.DrawLines(pen,new[]{new PointF(7,-6),new PointF(7,-1),new PointF(2,-2)});break;
   case "pulse":g.DrawLines(pen,new[]{new PointF(-8,1),new PointF(-4,1),new PointF(-1,-6),new PointF(2,6),new PointF(5,-1),new PointF(8,-1)});break;
   case "startup":g.DrawArc(pen,-6,-6,12,12,-55,290);g.DrawLine(pen,0,-8,0,-1);break;
   case "position":using(var p=Round(new RectangleF(-8,-6,16,12),2))g.DrawPath(pen,p);g.DrawLine(pen,-5,3,5,3);g.DrawRectangle(pen,2,-2,3,3);break;
   case "left":g.DrawLines(pen,new[]{new PointF(-1,-5),new PointF(-6,0),new PointF(-1,5)});g.DrawLine(pen,-6,0,7,0);break;
   case "right":g.DrawLines(pen,new[]{new PointF(1,-5),new PointF(6,0),new PointF(1,5)});g.DrawLine(pen,-7,0,6,0);break;
   case "reset":g.DrawArc(pen,-6,-6,12,12,-50,290);g.DrawLines(pen,new[]{new PointF(-7,-6),new PointF(-7,-1),new PointF(-2,-2)});break;
   case "diagnostics":using(var p=Round(new RectangleF(-6,-8,12,16),2))g.DrawPath(pen,p);g.DrawLine(pen,-3,-3,3,-3);g.DrawLine(pen,-3,1,3,1);g.DrawLine(pen,-3,5,1,5);break;
   case "exit":g.DrawLine(pen,-6,-6,-6,6);g.DrawLine(pen,-6,-6,-1,-6);g.DrawLine(pen,-6,6,-1,6);g.DrawLine(pen,-1,0,8,0);g.DrawLines(pen,new[]{new PointF(4,-4),new PointF(8,0),new PointF(4,4)});break;
   case "auto":g.DrawLine(pen,-6,0,6,0);g.DrawLine(pen,0,-6,0,6);g.DrawLine(pen,-4,-4,4,4);g.DrawLine(pen,-4,4,4,-4);break;
  }
 }g.Restore(state);}
 public void Dispose(){Body.Dispose();Small.Dispose();Title.Dispose();Section.Dispose();Number.Dispose();}
}

sealed class ModernMenuHeader:ToolStripItem {
 readonly ModernMenuRenderer theme;
 bool closeHovered;
 Rectangle CloseBounds{get{return new Rectangle(Width-theme.P(35),theme.P(2),theme.P(27),theme.P(27));}}
 internal ModernMenuHeader(ModernMenuRenderer renderer){theme=renderer;AutoSize=false;AccessibleName="Заряд устройств. Крестик справа закрывает панель";}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);bool hovered=CloseBounds.Contains(e.Location);if(hovered!=closeHovered){closeHovered=hovered;Invalidate();}}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);closeHovered=false;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left&&CloseBounds.Contains(e.Location)){var parent=GetCurrentParent() as ToolStripDropDown;if(parent!=null)parent.Close();}}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
  theme.Text(g,"Peripheral Battery",theme.Title,ModernMenuRenderer.Ink,new RectangleF(theme.P(10),theme.P(1),Width-theme.P(50),theme.P(27)));
  var close=CloseBounds;if(closeHovered)using(var path=ModernMenuRenderer.Round(close,theme.P(6)))using(var brush=new SolidBrush(ModernMenuRenderer.Hover))g.FillPath(brush,path);
  using(var pen=new Pen(closeHovered?ModernMenuRenderer.Ink:ModernMenuRenderer.Muted,1.4f*theme.Scale)){int x=close.Left+close.Width/2,y=close.Top+close.Height/2,d=theme.P(4);g.DrawLine(pen,x-d,y-d,x+d,y+d);g.DrawLine(pen,x+d,y-d,x-d,y+d);}
  theme.Text(g,"Мышь и наушники",theme.Small,ModernMenuRenderer.Muted,new RectangleF(theme.P(11),theme.P(29),Width-theme.P(20),theme.P(18)));
  Card(g,Devices.Selected("mouse"),"Мышь","mouse",theme.P(8));Card(g,Devices.Selected("headset"),"Наушники","headset",theme.P(161));
 }
 void Card(Graphics g,Reading reading,string label,string icon,int x){var r=new RectangleF(x,theme.P(55),theme.P(145),theme.P(45));using(var p=ModernMenuRenderer.Round(r,theme.P(8)))using(var b=new SolidBrush(ModernMenuRenderer.Surface))g.FillPath(b,p);
  Color accent=reading.Level<0?ModernMenuRenderer.Muted:reading.Level<=15?Color.FromArgb(247,155,166):reading.Level<=30?Color.FromArgb(242,207,144):ModernMenuRenderer.Accent;
  theme.Icon(g,icon,new PointF(x+theme.P(20),theme.P(77)),accent);
  theme.Text(g,label,theme.Small,ModernMenuRenderer.Muted,new RectangleF(x+theme.P(38),theme.P(58),theme.P(99),theme.P(16)));
  theme.Text(g,reading.Level<0?"Нет данных":(reading.Approximate?"≈":"")+reading.Level+"%",reading.Level<0?theme.Small:theme.Number,accent,new RectangleF(x+theme.P(37),theme.P(73),theme.P(101),theme.P(23)));
 }
}
