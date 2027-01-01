using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("1.2.0.0")]
[assembly:System.Reflection.AssemblyProduct("Pulse")]
[assembly:System.Reflection.AssemblyDescription("Local usage and agent monitor for Codex")]
partial class Pulse {
 bool loggingIn;
 async void SignIn(){
  if(loggingIn||syncing)return;
  loggingIn=true;Invalidate();
  try{
   string path=Data.Cli();
   var start=new ProcessStartInfo(path,"login"){
    UseShellExecute=false,CreateNoWindow=true,
    WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
   };
   bool ok=await Task.Run(()=>{
    using(var proc=Process.Start(start)){
     if(!proc.WaitForExit(300000)){if(!proc.HasExited)proc.Kill();return false;}
     return proc.ExitCode==0;
    }
   });
   if(!ok)MessageBox.Show(this,"Sign-in did not finish. Open Codex, sign in there and click Refresh.","Pulse");
  }catch(FileNotFoundException){
   if(MessageBox.Show(this,"Pulse needs the Codex CLI or a running desktop app with Codex. If already installed, open the app and click Refresh.\n\nOpen the official Windows setup guide?","Get Codex",MessageBoxButtons.YesNo)==DialogResult.Yes)
    try{Process.Start(new ProcessStartInfo("https://developers.openai.com/codex/app/windows/"){UseShellExecute=true});}catch{MessageBox.Show(this,"Visit https://developers.openai.com/codex/app/windows/");}
  }catch{MessageBox.Show(this,"Open Codex and sign in, then click Refresh.","Pulse");}
  finally{loggingIn=false;if(!IsDisposed)RefreshData(true);}
 }
}
