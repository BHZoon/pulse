using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Data {
 public Dictionary<DateTime,long> days=new Dictionary<DateTime,long>();
 public string plan="", status="Connecting...", email="";
 public bool connected, cloud;
 public J limits;
 public int agents, skipped;
 public DateTime stamp, last;
 public long Get(DateTime d){long n; days.TryGetValue(d,out n);return n;}
 static object Val(J j,string k){object v;return j!=null && j.TryGetValue(k,out v)?v:null;}
 public static J Obj(J j,string k){return Val(j,k) as J;}
 public static string Str(J j,string k){return Convert.ToString(Val(j,k),CultureInfo.InvariantCulture);}
 static JavaScriptSerializer Parser(){return new JavaScriptSerializer{MaxJsonLength=32000000};}
 public static string Cli(){
  foreach(var p in Process.GetProcessesByName("ChatGPT").Concat(Process.GetProcessesByName("Codex"))){
   try{var path=Path.Combine(Path.GetDirectoryName(p.MainModule.FileName),"resources","codex.exe");if(path.StartsWith(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps","OpenAI.Codex_"),StringComparison.OrdinalIgnoreCase) && File.Exists(path))return path;}catch{}finally{p.Dispose();}
  }
  foreach(string dir in Environment.GetEnvironmentVariable("PATH").Split(';')){
   try{var path=Path.Combine(dir.Trim('"'),"codex.exe");if(Path.IsPathRooted(dir)&&File.Exists(path))return path;}catch{}
  }

  throw new FileNotFoundException();
 }
 public static Data Account(){
  var a=new Data{status="Account unavailable"};
  try{
   var js=Parser();
   var si=new ProcessStartInfo(Cli(),"app-server --listen stdio://"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)};
   using(var p=Process.Start(si)){
    p.BeginErrorReadLine();
    var worker=Task.Run(()=>{
     p.StandardInput.WriteLine(@"{""id"":1,""method"":""initialize"",""params"":{""clientInfo"":{""name"":""pulse_windows"",""title"":""Pulse"",""version"":""1.0.0""},""capabilities"":{""experimentalApi"":true}}}");
     string line;int pending=3;
     while((line=p.StandardOutput.ReadLine())!=null){
      var msg=js.Deserialize<J>(line);var r=Obj(msg,"result");string id=Str(msg,"id");
      if(id=="1" && r!=null){
       p.StandardInput.WriteLine(@"{""method"":""initialized""}");
       p.StandardInput.WriteLine(@"{""id"":2,""method"":""account/read"",""params"":{""refreshToken"":false}}");
       p.StandardInput.WriteLine(@"{""id"":3,""method"":""account/rateLimits/read""}");
       p.StandardInput.WriteLine(@"{""id"":4,""method"":""account/usage/read""}");
       continue;
      }
      if(id=="2"){
       var acct=Obj(r,"account");a.connected=acct!=null;
       a.email=Str(acct,"email");a.plan=Str(acct,"planType");
       a.status=a.connected?"Codex signed in":"Sign in through Codex";
      }else if(id=="3")a.limits=Obj(r,"rateLimits");
      else if(id=="4"){
       var buckets=Val(r,"dailyUsageBuckets") as System.Collections.IEnumerable;
       if(buckets!=null)foreach(J b in buckets){
        DateTime d;
        if(DateTime.TryParseExact(Str(b,"startDate"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d)&&Val(b,"tokens")!=null)a.days[d]=Convert.ToInt64(b["tokens"]);
       }
       a.cloud=a.days.ContainsKey(DateTime.UtcNow.Date);
      }else continue;
      if(--pending==0)break;
     }
    });
    try{if(!worker.Wait(18000))a.status="Sync timed out";}
    finally{try{p.StandardInput.Close();if(!p.WaitForExit(1000))p.Kill();}catch{}}
   }
  }catch(FileNotFoundException){a.status="Open Codex and refresh";}catch{a.status="Sync failed";}
  a.stamp=DateTime.Now;return a;
 }
 class Record{public long size;public DateTime modified;public Data data;}
 static Dictionary<string,Record> cache=new Dictionary<string,Record>();
 public static Data Local(){
  var a=new Data();var js=Parser();
  string root=Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
  foreach(var folder in new[]{"sessions","archived_sessions"}){
   string dir=Path.Combine(root,folder);
   if(!Directory.Exists(dir)){if(folder=="sessions")a.skipped++;continue;}
   try{foreach(var f in new DirectoryInfo(dir).EnumerateFiles("*.jsonl",SearchOption.AllDirectories)){
    if(f.LastWriteTimeUtc<DateTime.UtcNow.Date.AddDays(-28))continue;
    try{
     Record rec;
     if(!cache.TryGetValue(f.FullName,out rec)||rec.size!=f.Length||rec.modified!=f.LastWriteTimeUtc){
      var s=new Data();bool active=false;long prev=0;
      using(var sr=new StreamReader(new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))){
       string line;
       while((line=sr.ReadLine())!=null){
        if(!line.StartsWith("{")||line.IndexOf("\"event_msg\"",0,Math.Min(line.Length,120),StringComparison.Ordinal)<0)continue;
        try{
         var ev=js.Deserialize<J>(line);if(Str(ev,"type")!="event_msg")continue;
         var v=Obj(ev,"payload");var kind=Str(v,"type");
         DateTime t=DateTimeOffset.Parse(Str(ev,"timestamp"),CultureInfo.InvariantCulture).UtcDateTime;
         s.last=t; if(folder=="sessions" && DateTime.UtcNow-f.LastWriteTimeUtc<TimeSpan.FromMinutes(5))s.Track(v,kind,t);
         if(kind=="task_started"||kind=="turn_started")active=true;
         if(kind=="task_complete"||kind=="turn_aborted"||kind=="turn_completed"||kind=="task_aborted")active=false;
         if(kind!="token_count")continue;
         var info=Obj(v,"info");var total=Obj(info,"total_token_usage");
         if(total==null)continue;
         long n=Convert.ToInt64(total["total_tokens"]);
         long delta=n>=prev?n-prev:Convert.ToInt64(Val(Obj(info,"last_token_usage"),"total_tokens"));
         prev=n;s.days[t.Date]=s.Get(t.Date)+delta;
        }catch{s.skipped++;}
       }
      }
      s.agents=active?1:0;
      cache[f.FullName]=rec=new Record{size=f.Length,modified=f.LastWriteTimeUtc,data=s};
     }
     var x=rec.data;
     if(folder=="sessions" && DateTime.UtcNow-x.last<TimeSpan.FromMinutes(5)){if(x.agents>0){x.row.id=Path.GetFileNameWithoutExtension(f.Name);a.rows.Add(x.row);a.agents++;}}
     foreach(var kv in x.days)a.days[kv.Key]=a.Get(kv.Key)+kv.Value;
     a.skipped+=x.skipped;
    }catch{a.skipped++;}
   }}catch{a.skipped++;}
  }
  a.stamp=DateTime.Now;return a;
 }
}
