using System;
using System.Collections.Generic;
using System.Threading;
using System.IO;
using Microsoft.Win32.SafeHandles;

sealed class Reading {
 internal string Key="",Kind="";internal int StaleSeconds=150;internal bool Approximate;
 internal string Name,Detail; internal int Level=-1; internal bool Charging; internal DateTime Time=DateTime.MinValue;
 internal Reading(string name,string detail){Name=name;Detail=detail;}
 internal Reading Copy(){return (Reading)MemberwiseClone();}
}
static partial class Devices {
 internal static readonly object Sync=new object();
 internal static readonly object NativeIo=new object();
 internal static Reading Mouse=new Reading("Мышь","Ожидание данных приёмника / Bluetooth");
 internal static Reading Headset=new Reading("Наушники","Нет данных");
 static readonly HashSet<string> listening=new HashSet<string>();
 internal static bool AutoG435=true;
 static Native.Hid headsetHid;
 static DateTime nextHeadset=DateTime.MinValue,quietSince=DateTime.MinValue;
 internal static long HeadsetChecks,HeadsetReads;
 internal static string Diagnostic="";
 internal static void Scan(bool force,bool discovery=true) {
  try {
   if(!discovery){PollHeadset(force);return;}
   var hids=Native.Hids();bool oldG435=false;var diagnostics=new List<string>();
   headsetHid=null;NativeHeadsetPresent=false;
   foreach(var hid in hids) {
    var c=hid.Caps;var match=System.Text.RegularExpressions.Regex.Match(hid.Path,"VID_[0-9A-F]{4}&PID_[0-9A-F]{4}",System.Text.RegularExpressions.RegexOptions.IgnoreCase);diagnostics.Add(match.Value+" page="+c.Page.ToString("X")+" in="+c.Input+" out="+c.Output+" feature="+c.Feature);
    if(hid.Path.ToLowerInvariant().Contains("vid_1d57")&&c.Page==10&&c.Input>=5&&c.Input<256) {
     lock(Sync) {if(listening.Add(hid.Path)) {var captured=hid;var t=new Thread(()=>Listen(captured));t.IsBackground=true;t.Start();}}
    }
    if(hid.Path.ToLowerInvariant().Contains("pid_0acb")&&c.Page==0xffc0) {
     oldG435=true;
     NativeHeadsetPresent=true;Headset.Name="Logitech G435";
     headsetHid=hid;
    }
   }
   PollHeadset(force);
   var bt=new List<Native.Battery>(); // Universal backend owns grouped Bluetooth connection/battery data.
   foreach(var battery in bt){diagnostics.Add("Bluetooth "+battery.Name+" "+battery.Level+"%");string low=battery.Name.ToLowerInvariant();
    bool mouse=low.Contains("mouse")||low.Contains("мыш")||low.Contains("shark")||battery.Id.IndexOf("00001812",StringComparison.OrdinalIgnoreCase)>=0;
    bool audio=low.Contains("head")||low.Contains("g435")||low.Contains("науш")||low.Contains("buds")||low.Contains("airpod")||low.Contains("audio")||low.Contains("wh-");
    if(!mouse&&!audio)continue;
    lock(Sync){var r=mouse?Mouse:Headset;r.Name=battery.Name;r.Level=battery.Level;r.Detail="Bluetooth · данные Windows";r.Time=DateTime.UtcNow;r.Charging=false;}
   }
   lock(Sync){
    if(Mouse.Level>=0&&DateTime.UtcNow-Mouse.Time>TimeSpan.FromSeconds(90)){Mouse.Level=-1;Mouse.Detail="Нет свежих данных · сон / отключено";}
    if(!oldG435&&Headset.Detail.StartsWith("USB")){Headset.Level=-1;Headset.Detail="Приёмник отключён";}
    if(Headset.Level>=0&&DateTime.UtcNow-Headset.Time>TimeSpan.FromMinutes(30)){Headset.Level=-1;Headset.Detail="Данные устарели · ожидается обновление";}
    Diagnostic=string.Join(Environment.NewLine,diagnostics.ToArray());
   }
  }catch(Exception ex){lock(Sync)Diagnostic="Ошибка сканирования: "+ex;}
 }
 static void PollHeadset(bool force){
  if(Program.Stopping)return;
  if(headsetHid==null||(!AutoG435&&!force)||(!force&&DateTime.UtcNow<nextHeadset))return;
  // The UI scheduler runs every 2 s. Allow for its small timing jitter so a tick
  // a few milliseconds early does not accidentally double the interval to 4 s.
  HeadsetChecks++;var started=DateTime.UtcNow;nextHeadset=started.AddMilliseconds(1700);
  if(!AudioGate.IsSilent()){quietSince=DateTime.MinValue;lock(Sync)Headset.Detail="USB · "+AudioGate.LastReason;return;}
  if(quietSince==DateTime.MinValue)quietSince=started;
  // Avoid using brief pauses in speech/music as an opportunity to enter the USB bridge.
  if(started-quietSince<TimeSpan.FromSeconds(4)){lock(Sync)Headset.Detail="USB · ожидание устойчивой тишины";return;}
  try{lock(NativeIo){if(Program.Stopping)return;HeadsetReads++;ReadG435(headsetHid);}}
  catch(Exception ex){nextHeadset=DateTime.UtcNow.AddSeconds(60);quietSince=DateTime.MinValue;lock(Sync){Headset.Level=-1;Headset.Detail="Ошибка чтения (повтор через минуту): "+ex.Message;}}
 }
 static void Listen(Native.Hid hid) {
  try {using(var h=Native.CreateFile(hid.Path,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
   if(h.IsInvalid)return;var b=new byte[hid.Caps.Input];int n;int previous=-1;int state=-1;
   while(Native.ReadFile(h,b,b.Length,out n,IntPtr.Zero)) {
    int level;bool charging,approx;string name;if(!DecodeMouseFrame(b,n,out level,out charging,out approx,out name))continue;
    if(previous==level&&state==b[3])lock(Sync){
     string key="native:"+HashId(hid.Path);Reading row;bool had=all.TryGetValue(key,out row);row=had?row.Copy():new Reading(name,"");
     if(level>=0){row.Level=level;row.Time=DateTime.UtcNow;}
     row.Name=name;row.Charging=charging;row.Key=key;row.Kind="mouse";row.StaleSeconds=90;row.Approximate=approx||level<0;
     row.Detail=charging?"USB 2,4 ГГц · зарядка":approx?"USB 2,4 ГГц · ступени по 10%":"USB 2,4 ГГц";
     all[key]=row;Mouse=row.Copy();
    }
    previous=level;state=b[3];
   }
  }}catch{}finally{lock(Sync)listening.Remove(hid.Path);}
 }
 internal static bool DecodeMouseFrame(byte[] b,int n,out int level,out bool charging,out bool approximate,out string name){
  level=-1;charging=false;approximate=false;name="Беспроводная мышь";
  if(n<5||b.Length<5||b[0]!=3||b[2]!=0x40||b[3]<1||b[3]>3)return false;
  charging=b[3]==3;
  if(b[1]==0x10){if(b[4]>10)return false;level=b[4]*10;approximate=true;name="Attack Shark (R1/X6)";return true;}
  switch(b[1]){case 0x55:name="Attack Shark X11";break;case 0x4e:name="Attack Shark X3 Max";charging=b[3]>=2;break;case 0x3f:name="Delux M900 Pro";break;case 0x95:case 0x90:case 0x93:case 0x99:name="Inphic mouse";break;case 0xe5:break;default:return false;}
  if(b[4]>100)return false;
  if(b[3]==1||b[1]==0xe5)level=b[4]; // Charging-only frames retain the last valid numeric reading.
  return true;
 }
 static void Send(SafeFileHandle h,Native.Hid hid,byte[] body){var b=new byte[hid.Caps.Output];b[0]=6;Array.Copy(body,0,b,1,body.Length);if(!Native.HidD_SetOutputReport(h,b,b.Length))throw new IOException("USB output "+System.Runtime.InteropServices.Marshal.GetLastWin32Error());Thread.Sleep(35);}
 static byte[] Reply(SafeFileHandle h,Native.Hid hid,byte[] pattern){var end=DateTime.UtcNow.AddMilliseconds(1200);do {var b=new byte[hid.Caps.Feature];b[0]=6;
   if(Native.HidD_GetFeature(h,b,b.Length)) {for(int i=0;i<=b.Length-pattern.Length;i++){bool ok=true;for(int j=0;j<pattern.Length;j++)if(b[i+j]!=pattern[j]){ok=false;break;}if(ok){var tail=new byte[b.Length-i];Array.Copy(b,i,tail,0,tail.Length);return tail;}}}
   Thread.Sleep(25);
  }while(DateTime.UtcNow<end);return null;}
 static void Command(SafeFileHandle h,Native.Hid hid,byte[] pa){var b=new byte[pa.Length+4];b[0]=4;b[1]=3;b[2]=(byte)pa.Length;Array.Copy(pa,0,b,4,pa.Length);Send(h,hid,b);}
 static int Voltage(SafeFileHandle h,Native.Hid hid,byte seq){Command(h,hid,new byte[]{0x50,0x41,6,seq,1,0,0x31});var b=Reply(h,hid,new byte[]{7,0,6,(byte)(seq|0x80),0});if(b==null||b.Length<7)return -1;int mv=b[5]|b[6]<<8;return mv>=2500&&mv<=4600?mv:-1;}
 internal static int Percent(int mv){int[] v={4200,4150,4100,4050,4000,3950,3900,3850,3800,3750,3700,3650,3600,3550,3500,3400};int[] p={100,95,90,85,80,75,70,62,55,45,35,25,15,10,5,0};if(mv>=4200)return 100;for(int i=1;i<v.Length;i++)if(mv>=v[i])return p[i]+(p[i-1]-p[i])*(mv-v[i])/(v[i-1]-v[i]);return 0;}
 static void ReadG435(Native.Hid hid){
  if(hid.Caps.Output<16||hid.Caps.Feature<8)throw new IOException("Неизвестный HID layout");
  using(var h=Native.CreateFile(hid.Path,0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
   if(h.IsInvalid)throw new IOException("Нет доступа к приёмнику");
   try {
    Send(h,hid,new byte[]{1,3});
    Command(h,hid,new byte[]{0x50,0x41,0x0e,1,1,0xe3});
    var connected=Reply(h,hid,new byte[]{2,0,0xe3});
    if(connected==null||connected.Length<4)throw new IOException("Нет ответа о подключении");
    if(connected[3]==0){lock(Sync){Headset.Level=-1;Headset.Detail="USB · наушники выключены";}return;}
    int mv=Voltage(h,hid,2);
    if(mv<0){Command(h,hid,new byte[]{0x50,0x41,0x0e,3,2,0xe1,1});Thread.Sleep(50);mv=Voltage(h,hid,4);}
    if(mv<0)throw new IOException("Нет достоверного напряжения");
    lock(Sync){Headset.Level=Percent(mv);Headset.Time=DateTime.UtcNow;Headset.Detail="USB · ≈ по напряжению "+mv+" мВ";}
   }finally {bool left=false;for(int attempt=0;attempt<3&&!left;attempt++){try{Send(h,hid,new byte[]{8,3});left=true;}catch{Thread.Sleep(100);}}if(!left)throw new IOException("Не удалось закрыть мост G435; переподключи приёмник");}
  }
 }
}
