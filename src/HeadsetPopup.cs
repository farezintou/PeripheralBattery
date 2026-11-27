using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

// A temporary, modeless flyout. All animation resources stop/dispose on close.
sealed class HeadsetPopup:Form {
 readonly Func<Reading> headsetReader,mouseReader;
 readonly Action settings;
 readonly System.Windows.Forms.Timer animation=new System.Windows.Forms.Timer();
 readonly Stopwatch elapsed=new Stopwatch();
 readonly Font titleFont=new Font("Segoe UI Semibold",18,FontStyle.Regular,GraphicsUnit.Pixel),bodyFont=new Font("Segoe UI",12,FontStyle.Regular,GraphicsUnit.Pixel),smallFont=new Font("Segoe UI",10,FontStyle.Regular,GraphicsUnit.Pixel),numberFont=new Font("Segoe UI Semibold",44,FontStyle.Regular,GraphicsUnit.Pixel);
 readonly Bitmap artwork;
 readonly PopupButton closeButton,settingsButton;
 Reading headset,mouse;
 Point destination;float scale;bool introDone,reducedMotion;long nextRead;
 static readonly Color Ink=Color.FromArgb(242,243,245),Muted=Color.FromArgb(136,139,147);
 internal HeadsetPopup(Rectangle anchor,float dpiScale,Func<Reading> headsetReader,Func<Reading> mouseReader,Action settings){
  this.headsetReader=headsetReader;this.mouseReader=mouseReader;this.settings=settings;scale=dpiScale;
  Text="PeripheralBattery — наушники";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=Program.Preview;StartPosition=FormStartPosition.Manual;TopMost=true;DoubleBuffered=true;KeyPreview=true;
  BackColor=Color.FromArgb(18,19,22);ClientSize=new Size(P(340),P(456));
  var area=Screen.FromRectangle(anchor).WorkingArea;
  destination=new Point(Math.Max(area.Left+P(10),Math.Min(anchor.Right-Width,area.Right-Width-P(10))),Math.Max(area.Top+P(10),anchor.Top-Height-P(12)));
  Location=destination;
  using(var path=ModernMenuRenderer.Round(new RectangleF(0,0,Width,Height),P(18)))Region=new Region(path);
  artwork=CreateHeadsetArt();
  closeButton=new PopupButton(false){Location=new Point(P(294),P(15)),Size=new Size(P(30),P(30)),AccessibleName="Закрыть панель наушников"};closeButton.Click+=(s,e)=>Close();Controls.Add(closeButton);
  settingsButton=new PopupButton(true){Location=new Point(P(286),P(404)),Size=new Size(P(30),P(30)),AccessibleName="Открыть настройки"};settingsButton.Click+=(s,e)=>{Close();this.settings();};Controls.Add(settingsButton);
  reducedMotion=!SystemInformation.IsMenuAnimationEnabled;
  RefreshReadings();Opacity=reducedMotion?1:.05;
  animation.Interval=reducedMotion?1000:16;animation.Tick+=(s,e)=>Animate();
  Shown+=(s,e)=>{elapsed.Start();animation.Start();Activate();};
  Deactivate+=(s,e)=>Close();
 }
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;if(!Program.Preview)cp.ExStyle|=0x80;cp.ClassStyle|=0x20000;return cp;}}
 int P(float value){return (int)Math.Round(value*scale);}
 void RefreshReadings(){headset=headsetReader();mouse=mouseReader();}
 void Animate(){
  long now=elapsed.ElapsedMilliseconds;
  if(now>=nextRead){RefreshReadings();nextRead=now+1000;}
  if(!reducedMotion&&!introDone){double p=Math.Min(1,now/240.0),ease=1-Math.Pow(1-p,3);Opacity=.05+.95*ease;Location=new Point(destination.X,destination.Y+P((float)((1-ease)*10)));if(p>=1){introDone=true;animation.Interval=50;}}
  Invalidate();
 }
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape){e.Handled=true;Close();}else base.OnKeyDown(e);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.ScaleTransform(scale,scale);
  using(var gradient=new LinearGradientBrush(new RectangleF(0,0,340,456),Color.FromArgb(27,28,32),Color.FromArgb(15,16,18),90))using(var path=ModernMenuRenderer.Round(new RectangleF(.5f,.5f,339,455),18)){g.FillPath(gradient,path);using(var pen=new Pen(Color.FromArgb(61,63,69)))g.DrawPath(pen,path);}
  Write(g,"PERIPHERAL  /  AUDIO",smallFont,Muted,new RectangleF(24,19,250,20));
  Write(g,headset.Name,titleFont,Ink,new RectangleF(24,53,292,29));
  string status=headset.Level>=0?headset.Charging?"Заряжается":"Подключено":headset.Detail.Contains("выключены")?"Наушники выключены":"Нет свежих данных";
  using(var b=new SolidBrush(headset.Level>=0?Color.FromArgb(207,209,215):Color.FromArgb(86,89,98)))g.FillEllipse(b,25,91,5,5);
  Write(g,status,bodyFont,Muted,new RectangleF(38,83,276,21));
  // Cached illustration: the idle animation only moves this bitmap by two pixels.
  float drift=reducedMotion?0:(float)Math.Sin(elapsed.Elapsed.TotalSeconds*1.7)*2;
  using(var shadow=new GraphicsPath()){shadow.AddEllipse(86,267,168,17);using(var glow=new PathGradientBrush(shadow)){glow.CenterColor=Color.FromArgb(95,0,0,0);glow.SurroundColors=new[]{Color.Transparent};g.FillPath(glow,shadow);}}
  g.DrawImage(artwork,new RectangleF(53,108+drift,234,180));
  string value=headset.Level<0?"—":(headset.Approximate?"≈":"")+headset.Level+"%";
  Write(g,value,numberFont,Ink,new RectangleF(24,284,292,58),StringAlignment.Center);
  Write(g,headset.Level<0?"Ожидаем данные устройства":headset.Approximate?"Примерный уровень заряда":"Заряд наушников",bodyFont,Muted,new RectangleF(24,343,292,23),StringAlignment.Center);
  using(var path=ModernMenuRenderer.Round(new RectangleF(30,378,280,5),2.5f))using(var b=new SolidBrush(Color.FromArgb(53,55,61)))g.FillPath(b,path);
  if(headset.Level>0){float reveal=reducedMotion?1:(float)Math.Min(1,elapsed.ElapsedMilliseconds/650.0);float fill=280*headset.Level/100f*(1-(float)Math.Pow(1-reveal,3));if(fill>5)using(var path=ModernMenuRenderer.Round(new RectangleF(30,378,fill,5),2.5f))using(var b=new LinearGradientBrush(new PointF(30,378),new PointF(310,378),Color.FromArgb(142,146,155),Color.FromArgb(235,237,241)))g.FillPath(b,path);}
  using(var path=ModernMenuRenderer.Round(new RectangleF(18,399,304,43),11))using(var b=new SolidBrush(Color.FromArgb(31,33,38)))g.FillPath(b,path);
  using(var pen=new Pen(Color.FromArgb(170,173,183),1.3f)){using(var body=ModernMenuRenderer.Round(new RectangleF(30,411,10,17),4.5f))g.DrawPath(pen,body);g.DrawLine(pen,35,413,35,417);}
  Write(g,"Мышь",smallFont,Muted,new RectangleF(51,403,150,17));
  Write(g,mouse.Name,bodyFont,Color.FromArgb(205,208,216),new RectangleF(51,418,177,19));
  Write(g,mouse.Level<0?"—":(mouse.Approximate?"≈":"")+mouse.Level+"%",bodyFont,Ink,new RectangleF(225,407,55,28),StringAlignment.Far);
 }
 static void Write(Graphics g,string text,Font font,Color color,RectangleF rect,StringAlignment alignment=StringAlignment.Near){using(var b=new SolidBrush(color))using(var f=new StringFormat{Alignment=alignment,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(text,font,b,rect,f);}
 static Bitmap CreateHeadsetArt(){
  var image=new Bitmap(520,400,PixelFormat.Format32bppPArgb);
  using(var g=Graphics.FromImage(image)){
   g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(2,2);g.TranslateTransform(13,1);
   using(var glowPath=new GraphicsPath()){glowPath.AddEllipse(12,8,210,180);using(var glow=new PathGradientBrush(glowPath)){glow.CenterColor=Color.FromArgb(32,194,200,214);glow.SurroundColors=new[]{Color.Transparent};g.FillPath(glow,glowPath);}}
   using(var band=new GraphicsPath()){
    band.AddBezier(34,129,21,3,212,3,199,129);band.AddLine(199,129,185,130);band.AddBezier(185,130,195,24,39,24,48,130);band.CloseFigure();
    using(var material=new LinearGradientBrush(new RectangleF(28,17,175,120),Color.FromArgb(102,105,113),Color.FromArgb(35,37,43),90))g.FillPath(material,band);
    using(var outline=new Pen(Color.FromArgb(139,144,154),1))g.DrawPath(outline,band);
   }
   using(var crown=new GraphicsPath()){crown.AddBezier(48,66,69,18,165,18,187,66);using(var edge=new Pen(Color.FromArgb(128,206,209,217),1.2f))g.DrawPath(edge,crown);}
   using(var inner=new GraphicsPath()){inner.AddBezier(50,93,48,36,185,36,184,93);using(var cushion=new Pen(Color.FromArgb(19,20,24),8)){cushion.StartCap=LineCap.Round;cushion.EndCap=LineCap.Round;g.DrawPath(cushion,inner);}}
   DrawCup(g,31,109,-9);DrawCup(g,170,109,9);
   using(var pen=new Pen(Color.FromArgb(142,146,156),3)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawLine(pen,43,96,43,123);g.DrawLine(pen,190,96,190,123);}
   using(var mark=new Pen(Color.FromArgb(145,149,159),1))g.DrawLine(mark,183,147,193,145);
  }
  return image;
 }
 static void DrawCup(Graphics g,float x,float y,float angle){var state=g.Save();g.TranslateTransform(x+18,y+36);g.RotateTransform(angle);
  using(var shell=ModernMenuRenderer.Round(new RectangleF(-21,-35,42,78),17)){
   using(var b=new LinearGradientBrush(new RectangleF(-21,-35,42,78),Color.FromArgb(81,84,94),Color.FromArgb(29,31,36),0f))g.FillPath(b,shell);
   using(var p=new Pen(Color.FromArgb(113,117,129),1))g.DrawPath(p,shell);
  }
  using(var cushion=ModernMenuRenderer.Round(new RectangleF(-14,-28,29,64),13))using(var b=new LinearGradientBrush(new RectangleF(-14,-28,29,64),Color.FromArgb(12,13,16),Color.FromArgb(37,39,45),0f)){g.FillPath(b,cushion);using(var edge=new Pen(Color.FromArgb(56,59,67),1.2f))g.DrawPath(edge,cushion);}
  using(var detail=new Pen(Color.FromArgb(60,64,72),.7f))for(int i=0;i<5;i++)g.DrawLine(detail,-9,-15+i*8,-8,-11+i*8);
  g.Restore(state);
 }
 protected override void Dispose(bool disposing){if(disposing){animation.Stop();animation.Dispose();elapsed.Stop();artwork.Dispose();titleFont.Dispose();bodyFont.Dispose();smallFont.Dispose();numberFont.Dispose();}base.Dispose(disposing);}
 sealed class PopupButton:Button {
  readonly bool sliders;bool hovered;
  internal PopupButton(bool sliders){this.sliders=sliders;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;TabStop=true;BackColor=Color.FromArgb(27,28,32);}
  protected override void OnMouseEnter(EventArgs e){hovered=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hovered=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(sliders?Color.FromArgb(31,33,38):Color.FromArgb(27,28,32));if(hovered||Focused)using(var p=ModernMenuRenderer.Round(new RectangleF(1,1,Width-2,Height-2),7))using(var b=new SolidBrush(Color.FromArgb(55,57,64)))g.FillPath(b,p);float s=Width/30f;g.ScaleTransform(s,s);using(var p=new Pen(Color.FromArgb(174,178,188),1.4f)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;if(sliders){g.DrawLine(p,8,10,22,10);g.DrawLine(p,8,19,22,19);g.DrawEllipse(p,11,7,5,5);g.DrawEllipse(p,17,16,5,5);}else{g.DrawLine(p,11,11,19,19);g.DrawLine(p,19,11,11,19);}}}
 }
}
