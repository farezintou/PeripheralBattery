using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

static partial class Devices {
 static readonly Dictionary<string,Reading> all=new Dictionary<string,Reading>();
 internal static bool NativeHeadsetPresent;
 internal static string SelectedMouse="",SelectedHeadset="",BackendStatus="Ожидание первого опроса";
 internal static double BackendCpuMs,BackendWallMs;internal static long BackendPeakBytes;
 static Process backendProcess,headsetProcess;static readonly object processSync=new object();
 internal static string HashId(string key){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","").Substring(0,24).ToLowerInvariant();}
 internal static Reading[] AllReadings(){lock(Sync){
  var rows=all.Values.Select(r=>r.Copy()).ToList();
  if(NativeHeadsetPresent){var r=Headset.Copy();r.Key="native:g435";r.Kind="headset";r.StaleSeconds=1800;r.Approximate=r.Detail.Contains("≈");rows.Add(r);}
  foreach(var r in rows)if(r.Time!=DateTime.MinValue&&DateTime.UtcNow-r.Time>TimeSpan.FromSeconds(r.StaleSeconds)){r.Level=-1;r.Detail="Нет свежих данных · сон / отключено";r.Charging=false;}
  return rows.OrderBy(r=>r.Kind).ThenBy(r=>r.Name).ToArray();
 }}
 internal static Reading Selected(string kind){var rows=AllReadings().Where(r=>r.Kind==kind).ToArray();string id=kind=="mouse"?SelectedMouse:SelectedHeadset;
  if(id.Length>0){var chosen=rows.FirstOrDefault(r=>r.Key==id);if(chosen!=null)return chosen;return new Reading(kind=="mouse"?"Мышь":"Наушники","Выбранное устройство отключено");}
  return rows.OrderBy(r=>r.Level<0?1:0).ThenBy(r=>r.Key.StartsWith("native:")?0:1).FirstOrDefault()??new Reading(kind=="mouse"?"Мышь":"Наушники","Устройства пока не передают заряд");
 }
 internal static string AllSummary(){var rows=AllReadings();return string.Join("\r\n",rows.Select(r=>r.Name+": "+(r.Level<0?"—":(r.Approximate?"≈":"")+r.Level+"%")+" · "+r.Detail).ToArray());}
 internal static void StopBackends(){lock(processSync){foreach(var p in new[]{backendProcess,headsetProcess})try{if(p!=null&&!p.HasExited)p.Kill();}catch{}}}
 static object Get(Dictionary<string,object> d,string k,object fallback){object value;return d.TryGetValue(k,out value)?value:fallback;}
 static int Level(object value){int n;return value!=null&&!(value is bool)&&int.TryParse(Convert.ToString(value),out n)&&n>=0&&n<=100?n:-1;}
 internal static void AcceptLine(string line){if(string.IsNullOrWhiteSpace(line)||line.Length>32768)return;
  try{var d=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(line);if(Convert.ToString(Get(d,"type",""))!="device")return;
   string kind=Convert.ToString(Get(d,"kind",""));if(kind!="mouse"&&kind!="headset")return;
   int level=Level(Get(d,"level",-1));
   string key="provider:"+Convert.ToString(Get(d,"key",""));if(key=="provider:")return;
   var row=new Reading(Convert.ToString(Get(d,"name","Устройство")),Convert.ToString(Get(d,"source",""))){Key=key,Kind=kind,Level=level,Charging=Convert.ToBoolean(Get(d,"charging",false)),Approximate=Convert.ToBoolean(Get(d,"approximate",false)),Time=DateTime.UtcNow};
   if(row.Approximate)row.Detail+=" · приблизительно";
   lock(Sync)all[key]=row;
  }catch{}
 }
 static void RunReader(string exe,string args,bool headset){
  if(!File.Exists(exe))throw new FileNotFoundException("Не найден модуль: "+Path.GetFileName(exe));
  using(var p=new Process()){
   var elapsed=Stopwatch.StartNew();
   p.StartInfo=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Program.Root,StandardOutputEncoding=Encoding.UTF8};
   var output=new StringBuilder();var errors=new List<string>();
   p.OutputDataReceived+=(s,e)=>{if(e.Data==null)return;if(headset){lock(output)if(output.Length<1024*1024)output.AppendLine(e.Data);}else{AcceptLine(e.Data);try{var row=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(e.Data);if(Convert.ToString(Get(row,"type",""))=="error")lock(errors)errors.Add(Convert.ToString(Get(row,"provider",""))+": "+Convert.ToString(Get(row,"error","")));}catch{}}};
   p.ErrorDataReceived+=(s,e)=>{};
   lock(processSync){if(Program.Stopping)return;p.Start();if(headset)headsetProcess=p;else backendProcess=p;}
   try{p.BeginOutputReadLine();p.BeginErrorReadLine();int deadline=headset?10000:30000;
    while(!p.WaitForExit(100)){
     if(elapsed.ElapsedMilliseconds>deadline){p.Kill();p.WaitForExit(2000);throw new IOException("Истекло время ожидания модуля");}
     if(!headset)try{p.Refresh();lock(Sync){BackendCpuMs=p.TotalProcessorTime.TotalMilliseconds;BackendPeakBytes=p.PeakWorkingSet64;}}catch{}
    }
    p.WaitForExit();if(!headset)lock(Sync)BackendWallMs=elapsed.Elapsed.TotalMilliseconds;
    if(headset)AcceptHeadsets(output.ToString());
    else lock(Sync)BackendStatus=errors.Count==0?"Опрос провайдеров завершён":string.Join("; ",errors.ToArray());
   }finally{lock(processSync){if(headset)headsetProcess=null;else backendProcess=null;}}
  }
 }
 internal static void AcceptHeadsets(string json){
  try{var root=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);var devices=Get(root,"devices",new object[0]) as System.Collections.IEnumerable;if(devices==null)return;
   foreach(var entry in devices){var d=entry as Dictionary<string,object>;if(d==null)continue;var b=Get(d,"battery",null) as Dictionary<string,object>;if(b==null)continue;
    int level=Level(Get(b,"level",-1));string status=Convert.ToString(Get(b,"status",""));if(status.IndexOf("UNAVAILABLE",StringComparison.OrdinalIgnoreCase)>=0||status.IndexOf("ERROR",StringComparison.OrdinalIgnoreCase)>=0)level=-1;
    string name=Convert.ToString(Get(d,"device",""));if(name.Length==0)name=Convert.ToString(Get(d,"name","USB-гарнитура"));
    var row=new Reading(name,"USB · HeadsetControl"){Key="hsc:"+HashId(name+Convert.ToString(Get(d,"id_vendor",""))+Convert.ToString(Get(d,"id_product",""))),Kind="headset",Level=level,Charging=status.Equals("BATTERY_CHARGING",StringComparison.OrdinalIgnoreCase),Time=DateTime.UtcNow};
    lock(Sync){if(!all.Values.Any(r=>r.Name.Equals(name,StringComparison.OrdinalIgnoreCase)&&r.Level>=0&&DateTime.UtcNow-r.Time<TimeSpan.FromSeconds(30)))all[row.Key]=row;}
   }
  }catch{}
 }
 internal static void PollUniversal(){
  try{RunReader(Path.Combine(Program.Root,"runtime","python.exe"),"-I -B \""+Path.Combine(Program.Root,"backend","snapshot.py")+"\"",false);}catch(Exception ex){lock(Sync)BackendStatus=ex.Message;}
  if(Program.Stopping)return;
  try{RunReader(Path.Combine(Program.Root,"third_party","headsetcontrol.exe"),"-b -o json",true);}catch(Exception ex){lock(Sync)BackendStatus+="; HeadsetControl: "+ex.Message;}
 }
}
