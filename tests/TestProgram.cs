using System;
using System.Linq;
static class TestProgram {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Main(){
  Devices.AcceptLine("malformed");Devices.AcceptLine("{}");
  AudioGate.IsSilent();
  Check(!AudioGate.LastReason.Contains("InvalidCastException"),"Live Core Audio enumeration must use valid COM interfaces");
  int decoded;bool charging,approx;string mouseName;
  Check(Devices.DecodeMouseFrame(new byte[]{3,0x10,0x40,1,2},5,out decoded,out charging,out approx,out mouseName)&&decoded==20&&approx,"R1/X6 uses 10-percent steps, not raw percent");
  Check(Devices.DecodeMouseFrame(new byte[]{3,0x55,0x40,1,31},5,out decoded,out charging,out approx,out mouseName)&&decoded==31&&!approx,"X11 uses direct percentage");
  Check(!Devices.DecodeMouseFrame(new byte[]{3,0x10,0x40,1,11},5,out decoded,out charging,out approx,out mouseName),"Invalid step must be rejected");
  Check(Devices.DecodeMouseFrame(new byte[]{3,0x4e,0x40,3,0},5,out decoded,out charging,out approx,out mouseName)&&decoded==-1&&charging,"Charging-only frame must not become 0 percent");
  Devices.AcceptLine("{\"type\":\"device\",\"key\":\"test\",\"kind\":\"mouse\",\"name\":\"Test mouse\",\"level\":0}");
  Check(Devices.Selected("mouse").Level==0,"Zero battery must remain zero");
  Devices.SelectedMouse="missing";Check(Devices.Selected("mouse").Level==-1,"Pinned disconnected device must not silently switch");Devices.SelectedMouse="";
  Devices.AcceptLine("{\"type\":\"device\",\"key\":\"test\",\"kind\":\"mouse\",\"name\":\"Test mouse\",\"level\":900}");
  Check(Devices.Selected("mouse").Level==-1,"Out of range battery must be unknown");
  Devices.AcceptHeadsets("{\"devices\":[{\"device\":\"Test headset\",\"id_vendor\":\"0xf00b\",\"id_product\":\"0xa00c\",\"battery\":{\"status\":\"BATTERY_AVAILABLE\",\"level\":42}}]}");
  Check(Devices.Selected("headset").Level==42,"HeadsetControl JSON battery mapping");Check(!Devices.Selected("headset").Charging,"Available does not mean charging");
  Devices.AcceptHeadsets("{\"devices\":[{\"device\":\"Charging headset\",\"battery\":{\"status\":\"BATTERY_CHARGING\",\"level\":75}}]}");
  Check(Devices.AllReadings().Any(r=>r.Name=="Charging headset"&&r.Charging),"Charging status mapping");
  Console.WriteLine("C# battery integration checks passed.");
 }
}
