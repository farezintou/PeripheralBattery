using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;

// Fail closed: any meter failure postpones the G435 read. Check render AND capture.
static class AudioGate {
 internal static string LastReason="Ещё не проверено";
 internal static float PlaybackPeak,MicrophonePeak;
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum {
  [PreserveSig] int EnumAudioEndpoints(int flow,uint state,out ICollection devices);
 }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICollection {
  [PreserveSig] int GetCount(out uint count); [PreserveSig] int Item(uint i,out IDevice d);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice {
  [PreserveSig] int Activate(ref Guid iid,uint context,IntPtr parameters,[MarshalAs(UnmanagedType.IUnknown)]out object result);
  [PreserveSig] int OpenPropertyStore(uint mode,out IProperties store);
 }
 [StructLayout(LayoutKind.Sequential)] struct Key {public Guid G;public uint P;}
 [StructLayout(LayoutKind.Explicit,Size=24)] struct Value {[FieldOffset(0)]public ushort Type;[FieldOffset(8)]public IntPtr Text;}
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IProperties {
  [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i,out Key k); [PreserveSig] int GetValue(ref Key k,out Value v);
 }
 [DllImport("ole32.dll")] static extern int PropVariantClear(ref Value v);
 static string Name(IDevice d){IProperties p=null;Value v=new Value();try{if(d.OpenPropertyStore(0,out p)!=0)return "";var k=new Key{G=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),P=14};if(p.GetValue(ref k,out v)!=0||v.Type!=31)return "";return Marshal.PtrToStringUni(v.Text)??"";}finally{PropVariantClear(ref v);if(p!=null)Marshal.ReleaseComObject(p);}}
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter {
  [PreserveSig] int GetPeakValue(out float peak);
 }
 static bool SilentSample() {
  IEnum e=null;ICollection collection=null;
  try {e=(IEnum)new Enumerator();bool foundPlayback=false;PlaybackPeak=0;MicrophonePeak=0;
   for(int flow=0;flow<2;flow++){
    if(e.EnumAudioEndpoints(flow,1,out collection)!=0){LastReason="Не удалось получить аудиоустройства";return false;}
    uint n;if(collection.GetCount(out n)!=0){LastReason="Не удалось прочитать список аудиоустройств";return false;}
    for(uint i=0;i<n;i++){IDevice d=null;object o=null;
     try {if(collection.Item(i,out d)!=0){LastReason="Ошибка доступа к аудиоустройству";return false;}string name=Name(d);if(name.IndexOf("G435",StringComparison.OrdinalIgnoreCase)<0)continue;
      if(flow==0)foundPlayback=true;var g=new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");int activated=d.Activate(ref g,23,IntPtr.Zero,out o);if(activated!=0){LastReason="Недоступен измеритель звука G435: 0x"+activated.ToString("X");return false;}
      float peak;int measured=((IMeter)o).GetPeakValue(out peak);if(measured!=0){LastReason="Не удалось измерить звук G435: 0x"+measured.ToString("X");return false;}
      if(flow==0)PlaybackPeak=Math.Max(PlaybackPeak,peak);else MicrophonePeak=Math.Max(MicrophonePeak,peak);
     }finally{if(o!=null)Marshal.ReleaseComObject(o);if(d!=null)Marshal.ReleaseComObject(d);}
    }
    Marshal.ReleaseComObject(collection);collection=null;
   }
   if(!foundPlayback){LastReason="Не найден активный выход G435";return false;}
   // Ignore the microphone noise floor, but retain a conservative speech threshold.
   bool quiet=PlaybackPeak<0.001f&&MicrophonePeak<0.01f;
   LastReason=(quiet?"Тихо":"Есть звук")+" · выход "+PlaybackPeak.ToString("F5")+" · микрофон "+MicrophonePeak.ToString("F5");return quiet;
  }catch(Exception ex){LastReason="Ошибка проверки звука: "+ex.GetType().Name;return false;}finally{if(collection!=null)Marshal.ReleaseComObject(collection);if(e!=null)Marshal.ReleaseComObject(e);}
 }
 internal static bool IsSilent(){if(!SilentSample())return false;Thread.Sleep(150);return SilentSample();}
}
