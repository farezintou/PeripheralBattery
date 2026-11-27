using System;
using System.Runtime.InteropServices;
using System.Security.Principal;

// Only an on-demand interactive launch. HKCU Run continues to control autorun.
// Task Scheduler creates the GUI outside the calling terminal's process/job tree.
static class StandaloneLauncher {
 const string Marker="PeripheralBattery independent interactive launcher (on demand).";
 internal static string TaskName {get{return "PeripheralBattery."+Devices.HashId(WindowsIdentity.GetCurrent().User.Value).Substring(0,12);}}
 internal static void Start(){
  object serviceObject=null,folderObject=null,definitionObject=null,registeredObject=null,runningObject=null;
  try{
   serviceObject=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));dynamic service=serviceObject;service.Connect();
   folderObject=service.GetFolder("\\");dynamic folder=folderObject;
   object previous=null;
   try{previous=folder.GetTask(TaskName);}catch(System.IO.FileNotFoundException){}catch(COMException ex){if(ex.ErrorCode!=unchecked((int)0x80070002))throw;}
   if(previous!=null){try{dynamic old=previous;if((string)old.Definition.RegistrationInfo.Description!=Marker)throw new InvalidOperationException("Имя задачи занято другой программой");}finally{Marshal.FinalReleaseComObject(previous);}}
   definitionObject=service.NewTask(0);dynamic definition=definitionObject;
   definition.RegistrationInfo.Description=Marker;
   definition.Principal.UserId=WindowsIdentity.GetCurrent().User.Value;
   definition.Principal.LogonType=3; // TASK_LOGON_INTERACTIVE_TOKEN, no password.
   definition.Principal.RunLevel=0; // Current user's normal privileges.
   definition.Settings.Enabled=true;
   definition.Settings.AllowDemandStart=true;
   definition.Settings.DisallowStartIfOnBatteries=false;
   definition.Settings.StopIfGoingOnBatteries=false;
   definition.Settings.ExecutionTimeLimit="PT0S";
   definition.Settings.MultipleInstances=2; // Ignore duplicate launch requests.
   dynamic action=definition.Actions.Create(0);
   action.Path=System.Windows.Forms.Application.ExecutablePath;
   action.Arguments="--independent";
   action.WorkingDirectory=Program.Root;
   registeredObject=folder.RegisterTaskDefinition(TaskName,definition,6,WindowsIdentity.GetCurrent().User.Value,null,3,null);
   dynamic registered=registeredObject;runningObject=registered.Run(null);
  }finally{
   foreach(var obj in new[]{runningObject,registeredObject,definitionObject,folderObject,serviceObject})if(obj!=null&&Marshal.IsComObject(obj))Marshal.FinalReleaseComObject(obj);
  }
 }
}
