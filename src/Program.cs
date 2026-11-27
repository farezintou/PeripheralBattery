using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Threading;
using System.IO;
using System.Text;
using Microsoft.Win32;
using System.Diagnostics;

static class Program {
 internal static bool Preview;
 internal static volatile bool Stopping;
 internal static string Root=AppDomain.CurrentDomain.BaseDirectory;
 internal static string DataRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PeripheralBattery");
 [STAThread] static void Main(string[] args){
  Preview=Array.IndexOf(args,"--preview")>=0;
  Directory.CreateDirectory(DataRoot);
  if(Array.IndexOf(args,"--probe")>=0){Devices.Scan(false);Devices.PollUniversal();Thread.Sleep(7000);Devices.Scan(false);SaveStatus();return;}
  if(!Preview&&Array.IndexOf(args,"--independent")<0){
   try{StandaloneLauncher.Start();string oldError=Path.Combine(DataRoot,"launch-error.txt");if(File.Exists(oldError))File.Delete(oldError);}
   catch(Exception ex){File.WriteAllText(Path.Combine(DataRoot,"launch-error.txt"),ex.ToString());MessageBox.Show("Не удалось запустить индикатор независимо от терминала. Подробности: "+Path.Combine(DataRoot,"launch-error.txt"),"PeripheralBattery",MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.ExitCode=1;}
   return;
  }
  bool created;using(var mutex=new Mutex(true,"Local\\PeripheralBattery.Alx.v1",out created)){
   if(!created)return;
   try{Native.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   try{Application.Run(new BatteryBar());}finally{Stopping=true;Devices.StopBackends();lock(Devices.NativeIo){}}
  }
 }
 internal static void SaveStatus(){lock(Devices.Sync){File.WriteAllText(Path.Combine(DataRoot,"status.txt"),DateTime.Now+" · PeripheralBattery "+Application.ProductVersion+"\r\n"+Devices.AllSummary()+"\r\nПроверок тишины: "+Devices.HeadsetChecks+"; чтений G435: "+Devices.HeadsetReads+"\r\nМодуль совместимости: "+Devices.BackendStatus+"\r\n\r\n"+Devices.Diagnostic,Encoding.UTF8);}}
}
sealed class BatteryBar:Form {
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 readonly ToolTip tooltip=new ToolTip(); readonly ContextMenuStrip menu=new ContextMenuStrip();
 readonly ModernMenuRenderer menuTheme=new ModernMenuRenderer();
 string layout="";
 void LayoutLog(string value){if(value==layout)return;layout=value;try{File.WriteAllText(Path.Combine(Program.DataRoot,"layout.txt"),value);}catch{}}
 Font textFont; Reading mouse,headset; int ticks=0,busy=0,backendBusy=0,offset=0; string stamp="";
 Native.WinEventCallback shellCallback;IntPtr foregroundHook,reorderHook;int shellUpdateQueued;
 int menuDismissedAt;bool menuDismissedOnIndicator,previewAttached;
 const string RunKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=(Program.Preview?0x08000000:0x08000080)|0x00080000;return c;}}
 internal BatteryBar(){
  Text="Peripheral Battery";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=Program.Preview;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
  BackColor=Color.Black;ForeColor=Color.FromArgb(235,237,242);ClientSize=new Size(76,42);
  textFont=new Font("Segoe UI",8f,FontStyle.Regular);Font=textFont;
  try{foreach(string line in File.ReadAllLines(Path.Combine(Program.DataRoot,"settings.txt"))){if(line.StartsWith("offset="))int.TryParse(line.Substring(7),out offset);if(line=="g435=false")Devices.AutoG435=false;if(line.StartsWith("mouse="))Devices.SelectedMouse=line.Substring(6);if(line.StartsWith("headset="))Devices.SelectedHeadset=line.Substring(8);}}catch{}
  menu.ShowImageMargin=false;menu.ShowCheckMargin=false;menu.Items.Add(new ModernMenuHeader(menuTheme));menu.Items.Add(new ToolStripLabel("УСТРОЙСТВА"));
  var chooseMouse=new ToolStripMenuItem("Мышь"){Tag=new MenuInfo("mouse","Выбор устройства")};var chooseHeadset=new ToolStripMenuItem("Наушники"){Tag=new MenuInfo("headset","Выбор устройства")};menu.Items.Add(chooseMouse);menu.Items.Add(chooseHeadset);
  var refresh=new ToolStripMenuItem("Обновить устройства"){Tag=new MenuInfo("refresh")};menu.Items.Add(refresh);refresh.Click+=(s,e)=>{Scan(true);ScanUniversal();};
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add(new ToolStripLabel("НАСТРОЙКИ"));
  var auto=new ToolStripMenuItem("Частая проверка G435"){Tag=new MenuInfo("pulse","Каждые 2 с · только в тишине",true)};auto.Checked=Devices.AutoG435;auto.CheckOnClick=true;auto.CheckedChanged+=(s,e)=>{Devices.AutoG435=auto.Checked;SaveOptions();};menu.Items.Add(auto);
  var startup=new ToolStripMenuItem("Автозапуск"){Tag=new MenuInfo("startup","При входе в Windows",true)};
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey))startup.Checked=key!=null&&key.GetValue("PeripheralBattery")!=null;
  startup.Click+=(s,e)=>{try{using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){if(startup.Checked)key.DeleteValue("PeripheralBattery",false);else key.SetValue("PeripheralBattery","\""+Application.ExecutablePath+"\"");}startup.Checked=!startup.Checked;}catch(Exception ex){MessageBox.Show(ex.Message,"Автозапуск");}};menu.Items.Add(startup);
  var position=new ToolStripMenuItem("Положение на панели"){Tag=new MenuInfo("position")};position.DropDownOpened+=SubMenuOpened;
  var left=new ToolStripMenuItem("Сдвинуть влево"){Tag=new MenuInfo("left")};left.Click+=(s,e)=>{offset+=20;SaveOptions();PositionBar();};position.DropDownItems.Add(left);
  var right=new ToolStripMenuItem("Сдвинуть вправо"){Tag=new MenuInfo("right")};right.Click+=(s,e)=>{offset=Math.Max(-10,offset-20);SaveOptions();PositionBar();};position.DropDownItems.Add(right);
  var reset=new ToolStripMenuItem("Вернуть положение"){Tag=new MenuInfo("reset")};reset.Click+=(s,e)=>{offset=0;SaveOptions();PositionBar();};position.DropDownItems.Add(reset);menu.Items.Add(position);
  menu.Items.Add(new ToolStripSeparator());
  var diagnostics=new ToolStripMenuItem("Открыть диагностику"){Tag=new MenuInfo("diagnostics")};diagnostics.Click+=(s,e)=>{Program.SaveStatus();ProcessStartInfo start=new ProcessStartInfo("notepad.exe","\""+Path.Combine(Program.DataRoot,"status.txt")+"\"");start.UseShellExecute=true;System.Diagnostics.Process.Start(start);};menu.Items.Add(diagnostics);
  var exit=new ToolStripMenuItem("Завершить работу"){Tag=new MenuInfo("exit","",false,true)};exit.Click+=(s,e)=>Close();menu.Items.Add(exit);
  menu.Opening+=(s,e)=>{FillDevices(chooseMouse,"mouse");FillDevices(chooseHeadset,"headset");((MenuInfo)chooseMouse.Tag).Subtitle=Devices.Selected("mouse").Name;((MenuInfo)chooseHeadset.Tag).Subtitle=Devices.Selected("headset").Name;using(var key=Registry.CurrentUser.OpenSubKey(RunKey))startup.Checked=key!=null&&key.GetValue("PeripheralBattery")!=null;try{menuTheme.Scale=Math.Max(1,Native.GetDpiForWindow(Handle)/96f);}catch{}menuTheme.Configure(menu,true);};
  menu.Opened+=(s,e)=>{tooltip.Hide(this);tooltip.Active=false;RoundMenu(menu);};
  menu.Closed+=(s,e)=>{menuDismissedAt=Environment.TickCount;menuDismissedOnIndicator=e.CloseReason==ToolStripDropDownCloseReason.AppClicked&&RectangleToScreen(ClientRectangle).Contains(Cursor.Position);tooltip.Active=true;Native.PostMessage(menu.Handle,0,IntPtr.Zero,IntPtr.Zero);if(!Program.Stopping)PositionBar();};
  tooltip.InitialDelay=400;tooltip.AutoPopDelay=15000;
  MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left||e.Button==MouseButtons.Right)ToggleMenu();};
  timer.Interval=2000;timer.Tick+=(s,e)=>{PositionBar();UpdateReadings();bool discover=++ticks>=30;if(discover){ticks=0;ScanUniversal();}Scan(false,discover);};
  Shown+=(s,e)=>{InstallShellHooks();PositionBar();Scan(false);ScanUniversal();timer.Start();};
  FormClosing+=(s,e)=>{Program.Stopping=true;menu.Close();timer.Stop();Devices.StopBackends();};
 }
 void ToggleMenu(){
  if(menu.Visible){menu.Close();return;}
  // AutoClose processes the indicator's mouse-down before our mouse-up. Do not
  // reopen the menu that the same physical click has just dismissed.
  if(menuDismissedOnIndicator&&unchecked(Environment.TickCount-menuDismissedAt)<300)return;
  menuDismissedOnIndicator=false;
  // The embedded child cannot be foreground; activate its top-level dropdown
  // explicitly on the user's click so outside clicks and Escape can dismiss it.
  if(Program.Preview&&!previewAttached){previewAttached=true;PositionBar();}
  if(Native.GetParent(Handle)!=Native.FindWindow("Shell_TrayWnd",null))Native.SetForegroundWindow(Handle);
  menu.Show(this,new Point(Width/2,0),ToolStripDropDownDirection.AboveLeft);
  Native.SetForegroundWindow(menu.Handle);
  menu.Focus();
 }
 void InstallShellHooks(){
  shellCallback=(hook,type,hwnd,objectId,childId,thread,time)=>{
   if(Program.Stopping||IsDisposed||!IsHandleCreated)return;
   if(type==0x8004&&hwnd!=IntPtr.Zero&&hwnd!=Native.GetDesktopWindow()&&hwnd!=Native.FindWindow("Shell_TrayWnd",null))return;
   if(Interlocked.Exchange(ref shellUpdateQueued,1)!=0)return;
   try{BeginInvoke((Action)(()=>{Interlocked.Exchange(ref shellUpdateQueued,0);if(!IsDisposed&&!Program.Stopping){uint process;Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out process);if(menu.Visible&&process!=(uint)Process.GetCurrentProcess().Id)menu.Close(ToolStripDropDownCloseReason.AppFocusChange);PositionBar();}}));}catch(InvalidOperationException){Interlocked.Exchange(ref shellUpdateQueued,0);}
  };
  // Out-of-context shell notifications; skip our own menus and layered window.
  foregroundHook=Native.SetWinEventHook(3,3,IntPtr.Zero,shellCallback,0,0,2);
  reorderHook=Native.SetWinEventHook(0x8004,0x8004,IntPtr.Zero,shellCallback,0,0,2);
 }
 void RoundMenu(ToolStripDropDown dropdown){using(var shape=ModernMenuRenderer.Round(new RectangleF(0,0,dropdown.Width,dropdown.Height),menuTheme.P(11))){var old=dropdown.Region;dropdown.Region=new Region(shape);if(old!=null)old.Dispose();}}
 void FillDevices(ToolStripMenuItem item,string kind){while(item.DropDownItems.Count>0){var old=item.DropDownItems[0];item.DropDownItems.RemoveAt(0);old.Dispose();}string chosen=kind=="mouse"?Devices.SelectedMouse:Devices.SelectedHeadset;var automatic=new ToolStripMenuItem("Автоматический выбор"){Checked=chosen.Length==0,Tag=new MenuInfo("auto","Первое доступное устройство")};automatic.Click+=(s,e)=>{if(kind=="mouse")Devices.SelectedMouse="";else Devices.SelectedHeadset="";SaveOptions();UpdateReadings();};item.DropDownItems.Add(automatic);
  foreach(var row in Devices.AllReadings()){if(row.Kind!=kind)continue;string id=row.Key;var option=new ToolStripMenuItem(row.Name){Checked=id==chosen,Tag=new MenuInfo(kind,row.Level<0?"Нет свежих данных":row.Charging?"Заряжается":"Подключено",false,false,row.Level<0?"—":(row.Approximate?"≈":"")+row.Level+"%")};option.Click+=(s,e)=>{if(kind=="mouse")Devices.SelectedMouse=id;else Devices.SelectedHeadset=id;SaveOptions();UpdateReadings();};item.DropDownItems.Add(option);}
  item.DropDownOpened-=SubMenuOpened;item.DropDownOpened+=SubMenuOpened;
 }
 void SubMenuOpened(object sender,EventArgs e){var item=sender as ToolStripMenuItem;if(item!=null)RoundMenu(item.DropDown);}
 void SaveOptions(){try{File.WriteAllLines(Path.Combine(Program.DataRoot,"settings.txt"),new[]{"offset="+offset,"g435="+Devices.AutoG435.ToString().ToLowerInvariant(),"mouse="+Devices.SelectedMouse,"headset="+Devices.SelectedHeadset});}catch{}}
 void ScanUniversal(){if(Program.Stopping||Interlocked.CompareExchange(ref backendBusy,1,0)!=0)return;ThreadPool.QueueUserWorkItem(o=>{try{Devices.PollUniversal();Program.SaveStatus();}catch{}finally{Interlocked.Exchange(ref backendBusy,0);}});}
 void Scan(bool force,bool discovery=true){if(Interlocked.CompareExchange(ref busy,1,0)!=0)return;ThreadPool.QueueUserWorkItem(o=>{try{Devices.Scan(force,discovery);if(discovery||force)Program.SaveStatus();}catch{}finally{Interlocked.Exchange(ref busy,0);}});}
 void UpdateReadings(){mouse=Devices.Selected("mouse");headset=Devices.Selected("headset");
  string next=mouse.Key+":"+mouse.Level+":"+mouse.Charging+":"+headset.Key+":"+headset.Level+":"+mouse.Detail+":"+headset.Detail+Devices.AllSummary();
  if(next==stamp)return;stamp=next;
  tooltip.SetToolTip(this,Describe(mouse)+"\r\n\r\n"+Describe(headset)+"\r\n\r\n"+Devices.AllSummary()+"\r\n\r\nНажатие — открыть/закрыть панель · «—» — свежих данных нет · ≈ — оценка");RenderOverlay();if(menu.Visible)menu.Invalidate(true);
 }
 string Describe(Reading r){return r.Name+": "+(r.Level<0?"нет данных":r.Level+"%")+"\r\n"+r.Detail+(r.Time==DateTime.MinValue?"":"\r\nОбновлено: "+r.Time.ToLocalTime().ToString("HH:mm"));}
 void PositionBar(){
  var taskbar=Native.FindWindow("Shell_TrayWnd",null);Native.Rect task,tray,foreground;
  if(taskbar==IntPtr.Zero||!Native.GetWindowRect(taskbar,out task)||!Native.IsWindowVisible(taskbar)){if(Visible)Hide();return;}
  var screen=Screen.FromHandle(taskbar);var f=Native.GetForegroundWindow();
  var foregroundClass=new StringBuilder(128);Native.GetClassName(f,foregroundClass,128);string cls=foregroundClass.ToString();
  bool fullscreen=cls!="Progman"&&cls!="WorkerW"&&f!=Handle&&f!=taskbar&&Native.GetWindowRect(f,out foreground)&&foreground.L<=screen.Bounds.Left&&foreground.T<=screen.Bounds.Top&&foreground.R>=screen.Bounds.Right&&foreground.B>=screen.Bounds.Bottom;
  if(fullscreen||task.T>=screen.Bounds.Bottom-2||task.B<=screen.Bounds.Top+2){LayoutLog("Hidden fullscreen="+fullscreen+" foreground="+f+" task="+task.L+","+task.T+","+task.R+","+task.B+" screen="+screen.Bounds);if(Visible)Hide();return;}
  var notify=Native.FindWindowEx(taskbar,IntPtr.Zero,"TrayNotifyWnd",null);
  if(notify==IntPtr.Zero||!Native.GetWindowRect(notify,out tray)){LayoutLog("Hidden: TrayNotifyWnd missing");if(Visible)Hide();return;}
  float scale=screen.Bounds.Height>0?GetScale():1;try{uint dpi=Native.GetDpiForWindow(taskbar);if(dpi>0)scale=dpi/96f;}catch{}int w=(int)(76*scale),h=(int)(42*scale);
  int x=tray.L-w-(int)(8*scale)-offset;int y=task.T+(task.B-task.T-h)/2;
  // Hide if no usable horizontal taskbar area is available.
  if(task.B-task.T>150||x<screen.Bounds.Left){if(Visible)Hide();return;}
  bool changed=!Visible;
  if(!Visible)Show();
  bool embedded=!Program.Preview||previewAttached;
  if(embedded&&Native.GetParent(Handle)!=taskbar){
   // A child shares the taskbar's system Z-order band. Raising an unrelated
   // topmost popup cannot cross Windows 11's shell bands on taskbar activation.
   long style=Native.GetWindowLongPtr(Handle,-16).ToInt64();
   Native.SetWindowLongPtr(Handle,-16,new IntPtr((style|0x40000000L)&~0x80000000L));
   Native.SetParent(Handle,taskbar);
   long extended=Native.GetWindowLongPtr(Handle,-20).ToInt64()&~0x00040008L;
   Native.SetWindowLongPtr(Handle,-20,new IntPtr(extended&~0x00080000L));
   Native.SetWindowLongPtr(Handle,-20,new IntPtr(extended|0x00080000L));changed=true;
  }
  var location=new Native.Point(x,y);if(embedded)Native.ScreenToClient(taskbar,ref location);
  Native.Rect actual;changed=changed||!Native.GetWindowRect(Handle,out actual)||actual.L!=x||actual.T!=y||actual.R-actual.L!=w||actual.B-actual.T!=h;
  if(changed){Native.SetWindowPos(Handle,embedded?IntPtr.Zero:new IntPtr(-1),location.X,location.Y,w,h,0x10|0x40);RenderOverlay();}
  else if(embedded?Native.GetWindow(taskbar,5)!=Handle:!AboveTaskbar(taskbar)){
   Native.SetWindowPos(Handle,embedded?IntPtr.Zero:new IntPtr(-1),0,0,0,0,0x1|0x2|0x10);
  }
  LayoutLog("Visible "+x+","+y+","+w+","+h+" tray="+tray.L+","+tray.T+","+tray.R+","+tray.B);
 }
 bool AboveTaskbar(IntPtr taskbar){
  // Top-level reorder events belong to the desktop container, not necessarily
  // Shell_TrayWnd. Only repair an actual inversion, including while menu is open.
  for(var window=Native.GetWindow(Handle,3);window!=IntPtr.Zero;window=Native.GetWindow(window,3))if(window==taskbar)return false;
  return true;
 }
 float GetScale(){using(var g=CreateGraphics())return g.DpiX/96f;}
 protected override void OnPaint(PaintEventArgs e){}
 void RenderOverlay(){
  if(!IsHandleCreated||Width<=0||Height<=0)return;
  using(var bitmap=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(bitmap)){
    g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    float s=Width/76f;g.ScaleTransform(s,s);
    // Alpha 1 makes each invisible device tile receive mouse events; alpha 0
    // makes Windows pass clicks through the hollow icon to the taskbar below.
    using(var hitArea=new SolidBrush(Color.FromArgb(1,0,0,0))){g.FillRectangle(hitArea,0,0,35,42);g.FillRectangle(hitArea,40,0,36,42);}
    DrawDevice(g,mouse??new Reading("Мышь",""),1,false);DrawDevice(g,headset??new Reading("Наушники",""),41,true);
   }
   var screenDC=Native.GetDC(IntPtr.Zero);var memoryDC=Native.CreateCompatibleDC(screenDC);var hb=bitmap.GetHbitmap(Color.FromArgb(0));var old=Native.SelectObject(memoryDC,hb);
   try{var size=new Native.Size(Width,Height);var origin=new Native.Point(0,0);var blend=new Native.Blend{Op=0,Flags=0,Alpha=255,Format=1};
    if(!Native.UpdateLayeredWindowInPlace(Handle,screenDC,IntPtr.Zero,ref size,memoryDC,ref origin,0,ref blend,2))LayoutLog("Layer error "+System.Runtime.InteropServices.Marshal.GetLastWin32Error());
   }finally{Native.SelectObject(memoryDC,old);Native.DeleteObject(hb);Native.DeleteDC(memoryDC);Native.ReleaseDC(IntPtr.Zero,screenDC);}
  }
 }
 static GraphicsPath Round(float x,float y,float w,float h,float r){var p=new GraphicsPath();p.AddArc(x,y,r,r,180,90);p.AddArc(x+w-r,y,r,r,270,90);p.AddArc(x+w-r,y+h-r,r,r,0,90);p.AddArc(x,y+h-r,r,r,90,90);p.CloseFigure();return p;}
 void DrawDevice(Graphics g,Reading r,int x,bool headphones){
  Color ink=r.Level<0?Color.FromArgb(162,172,189):Color.FromArgb(239,244,251);
  Color accent=r.Level<0?Color.FromArgb(156,167,186):r.Level<=15?Color.FromArgb(255,118,133):r.Level<=30?Color.FromArgb(248,202,118):Color.FromArgb(198,235,215);
  g.TranslateTransform(x,0);
  using(var line=new Pen(ink,1.4f)){line.StartCap=LineCap.Round;line.EndCap=LineCap.Round;line.LineJoin=LineJoin.Round;
   if(headphones){
    using(var band=new GraphicsPath()){band.AddBezier(6,16,5,0,27,0,26,16);g.DrawPath(line,band);}
    using(var inner=new Pen(Color.FromArgb(150,ink),0.9f))g.DrawArc(inner,8,6,16,15,190,160);
    using(var left=Round(5,13,5,9,3))using(var right=Round(22,13,5,9,3))using(var fill=new SolidBrush(Color.FromArgb(42,ink))){g.FillPath(fill,left);g.FillPath(fill,right);g.DrawPath(line,left);g.DrawPath(line,right);}
    g.DrawLine(line,10,15,10,20);g.DrawLine(line,22,15,22,20);
   }else{
    using(var body=new GraphicsPath()){
     body.AddBezier(16,2,10,2,8,6,8,12);body.AddLine(8,12,8,15);body.AddBezier(8,15,8,25,24,25,24,15);body.AddLine(24,15,24,12);body.AddBezier(24,12,24,6,22,2,16,2);body.CloseFigure();
     using(var fill=new SolidBrush(Color.FromArgb(22,ink)))g.FillPath(fill,body);g.DrawPath(line,body);
    }
    g.DrawLine(line,16,3,16,7);g.DrawLine(line,16,12,16,14);
    using(var wheel=Round(14.7f,6,2.6f,5,2))using(var brush=new SolidBrush(accent))g.FillPath(brush,wheel);
    using(var detail=new Pen(Color.FromArgb(140,ink),0.8f)){g.DrawBezier(detail,9,13,12,15,20,15,23,13);g.DrawLine(detail,10.5f,16,10.5f,18);}
   }
  }
  string value=r.Level<0?"—":(r.Approximate?"≈":"")+r.Level+"%";
  using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})using(var brush=new SolidBrush(accent))g.DrawString(value,textFont,brush,new RectangleF(-2,25,36,14),format);
  if(r.Charging)using(var brush=new SolidBrush(accent))g.FillEllipse(brush,26,5,3,3);
  g.TranslateTransform(-x,0);
 }
 protected override void Dispose(bool disposing){if(disposing){if(foregroundHook!=IntPtr.Zero)Native.UnhookWinEvent(foregroundHook);if(reorderHook!=IntPtr.Zero)Native.UnhookWinEvent(reorderHook);timer.Dispose();tooltip.Dispose();menu.Dispose();menuTheme.Dispose();textFont.Dispose();}base.Dispose(disposing);}
}
