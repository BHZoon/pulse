using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class Snapshot {
 static string Clip(string s,string fallback){return String.IsNullOrWhiteSpace(s)?fallback:s.Length>2400?s.Substring(0,2400)+"…":s;}
 public static string Export(Data local,Data account){
  var d=account.cloud?account:local;
  var credits=Data.Obj(account.limits,"credits");
  var balance=Data.Str(credits,"balance");
  var limits=new List<object>();
  foreach(var k in new[]{"primary","secondary"}){
   var l=Data.Obj(account.limits,k); if(l==null||Data.Str(l,"usedPercent")=="")continue;
   int m;int.TryParse(Data.Str(l,"windowDurationMins"),out m);
   limits.Add(new{name=m==10080?"Weekly":m==1440?"Daily":m==0?"Usage":m%60==0?m/60+" hours":m+" minutes",pct=l["usedPercent"],reset=Data.Str(l,"resetsAt")});
  }
  var now=DateTime.UtcNow;
  return new JavaScriptSerializer().Serialize(new{
   stamp=new DateTimeOffset(local.stamp).ToUnixTimeMilliseconds(),count=local.agents,partial=local.skipped>0,
   source=account.cloud?"Account history · UTC":"Local history · UTC",
   days=Enumerable.Range(0,28).Select(i=>d.Get(now.Date.AddDays(i-27))).ToArray(),
   credits=Data.Str(credits,"unlimited")=="True"?"Unlimited":balance==""?"Unavailable":balance,
   limits=limits,
   agents=local.rows.OrderByDescending(r=>r.seen).Take(80).Select(r=>new{id=r.id.Substring(Math.Max(0,r.id.Length-8)),action=r.action,time=r.seen.ToLocalTime().ToString("HH:mm:ss"),task=Clip(r.task,"Unavailable"),update=Clip(r.update,"No update yet")}).ToArray()
  });
 }
 }
