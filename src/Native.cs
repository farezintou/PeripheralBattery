using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

static class Native {
 [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X,Y; public Point(int x,int y){X=x;Y=y;} }
 [StructLayout(LayoutKind.Sequential)] internal struct Size { public int W,H; public Size(int w,int h){W=w;H=h;} }
 [StructLayout(LayoutKind.Sequential,Pack=1)] internal struct Blend { public byte Op,Flags,Alpha,Format; }
 [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll",SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dest,ref Point pos,ref Size size,IntPtr source,ref Point origin,uint key,ref Blend blend,uint flags);
 [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int L,T,R,B; }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string c,string t);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr p,IntPtr a,string c,string t);
 [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr h,uint message,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
 [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h,uint command);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW",SetLastError=true)] internal static extern IntPtr SetWindowLongPtr(IntPtr h,int index,IntPtr value);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr h,int index);
 [DllImport("user32.dll",SetLastError=true)] internal static extern IntPtr SetParent(IntPtr h,IntPtr parent);
 [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool ScreenToClient(IntPtr h,ref Point point);
 [DllImport("user32.dll",EntryPoint="UpdateLayeredWindow",SetLastError=true)] internal static extern bool UpdateLayeredWindowInPlace(IntPtr h,IntPtr dest,IntPtr pos,ref Size size,IntPtr source,ref Point origin,uint key,ref Blend blend,uint flags);
 [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint process);
 internal delegate void WinEventCallback(IntPtr hook,uint type,IntPtr hwnd,int objectId,int childId,uint threadId,uint time);
 [DllImport("user32.dll")] internal static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,WinEventCallback callback,uint process,uint thread,uint flags);
 [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h,StringBuilder text,int n);
 [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
 [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern SafeFileHandle CreateFile(string p,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool ReadFile(SafeFileHandle h,byte[] b,int n,out int read,IntPtr o);
 [DllImport("hid.dll")] internal static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
 [DllImport("hid.dll")] internal static extern bool HidD_FreePreparsedData(IntPtr p);
 [DllImport("hid.dll")] internal static extern int HidP_GetCaps(IntPtr p,out Caps c);
 [DllImport("hid.dll")] internal static extern bool HidD_SetOutputReport(SafeFileHandle h,byte[] b,int n);
 [DllImport("hid.dll")] internal static extern bool HidD_GetFeature(SafeFileHandle h,byte[] b,int n);
 [StructLayout(LayoutKind.Sequential)] internal struct Caps {
  public ushort Usage,Page,Input,Output,Feature;
  [MarshalAs(UnmanagedType.ByValArray,SizeConst=17)] public ushort[] Reserved;
  [MarshalAs(UnmanagedType.ByValArray,SizeConst=10)] public ushort[] Counts;
 }
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_Interface_List_SizeW(out uint size,ref Guid g,string id,uint flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out] char[] buf,uint size,uint flags);
 internal class Hid { public string Path; public Caps Caps; }
 internal static List<Hid> Hids() {
  var result=new List<Hid>(); var g=new Guid("4D1E55B2-F16F-11CF-88CB-001111000030"); uint size;
  if(CM_Get_Device_Interface_List_SizeW(out size,ref g,null,0)!=0 || size>1000000)return result;
  var chars=new char[size]; if(CM_Get_Device_Interface_ListW(ref g,null,chars,size,0)!=0)return result;
  foreach(var path in new string(chars).Split(new char[]{'\0'},StringSplitOptions.RemoveEmptyEntries)) {
   if(!path.ToLowerInvariant().Contains("vid_1d57") && !path.ToLowerInvariant().Contains("vid_046d&pid_0acb"))continue;
   using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)) { IntPtr pp; Caps c;
    if(h.IsInvalid || !HidD_GetPreparsedData(h,out pp))continue;
    try { if(HidP_GetCaps(pp,out c)==0x110000)result.Add(new Hid{Path=path,Caps=c}); } finally {HidD_FreePreparsedData(pp);}
   }
  } return result;
 }
 [StructLayout(LayoutKind.Sequential)] struct Dev { public uint Size; public Guid Class; public uint Instance; public UIntPtr Reserved; }
 [StructLayout(LayoutKind.Sequential)] struct Key { public Guid G; public uint P; public Key(string g,uint p){G=new Guid(g);P=p;} }
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(IntPtr g,string e,IntPtr h,uint flags);
 [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInfo(IntPtr s,uint i,ref Dev d);
 [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceProperty(IntPtr s,ref Dev d,ref Key k,out uint type,byte[] b,uint n,out uint required,uint flags);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceInstanceId(IntPtr s,ref Dev d,StringBuilder b,int n,out int needed);
 static string Prop(IntPtr s,ref Dev d,uint pid) { var k=new Key("a45c254e-df1c-4efd-8020-67d146a850e0",pid);uint t,n;var b=new byte[2048];return SetupDiGetDeviceProperty(s,ref d,ref k,out t,b,(uint)b.Length,out n,0)?Encoding.Unicode.GetString(b,0,(int)n).TrimEnd('\0'):""; }
 internal class Battery { public string Name,Id;public int Level; }
 internal static List<Battery> Bluetooth() {
  var result=new List<Battery>();var s=SetupDiGetClassDevs(IntPtr.Zero,null,IntPtr.Zero,6); if(s==new IntPtr(-1))return result;
  try { for(uint i=0;;i++){var d=new Dev();d.Size=(uint)Marshal.SizeOf(d);if(!SetupDiEnumDeviceInfo(s,i,ref d))break;
   var id=new StringBuilder(512);int needed;SetupDiGetDeviceInstanceId(s,ref d,id,512,out needed);
   if(!id.ToString().StartsWith("BTH",StringComparison.OrdinalIgnoreCase))continue;
   var k=new Key("104ea319-6ee2-4701-bd47-8ddbf425bbe5",2);uint t,n;var b=new byte[8];
   if(!SetupDiGetDeviceProperty(s,ref d,ref k,out t,b,8,out n,0)||n==0)continue;
   int level=n>=4?BitConverter.ToInt32(b,0):b[0]; if(level<0||level>100)continue;
   string name=Prop(s,ref d,14);if(name.Length==0)name=Prop(s,ref d,2);
   result.Add(new Battery{Name=name,Id=id.ToString(),Level=level});
  }}finally{SetupDiDestroyDeviceInfoList(s);} return result;
 }
}
