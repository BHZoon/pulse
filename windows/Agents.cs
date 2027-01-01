using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Data {
 public class Agent {
  public string id="",task="",update="",action="Turn started";
  public DateTime seen;
 }
 public Agent row=new Agent();
 public List<Agent> rows=new List<Agent>();
 static string Body(J item){
  var parts=Val(item,"content") as System.Collections.IEnumerable;
  return parts==null?"":string.Join(" ",parts.Cast<object>().Select(p=>Str(p as J,"text"))).Trim();
 }
 void Track(J v,string kind,DateTime time){
  if(kind=="task_started"||kind=="turn_started")row=new Agent();
  row.seen=time;
  var item=Obj(v,"item");
  string k=Str(item,"type");
  if(kind=="user_message"||k=="UserMessage"){
   var msg=item==null?Str(v,"message"):Body(item);
   if(msg!=""&&!msg.StartsWith("<environment_context>"))row.task=msg;
  }
  if(kind=="agent_message"||k=="AgentMessage"){
   var msg=item==null?Str(v,"message"):Body(item);
   if(msg!="")row.update=msg;
   row.action="Progress update";
  }
  if(kind=="exec_command_begin"||k=="CommandExecution")row.action=kind=="item_completed"||Str(item,"status")=="completed"?"Ran a command":"Running a command";
  if(kind=="exec_command_end")row.action="Ran a command";
  if(k=="FileChange"||kind=="patch_apply_end")row.action="Editing files";
  if(k=="McpToolCall")row.action="Tool · "+Str(item,"tool");
  if(k=="WebSearch")row.action="Web search";
  if(k=="CollabAgentToolCall")row.action="Coordinating agents";
 }
}
partial class Pulse {
 bool showAgents;
 int page;
 int LastPage {get{return Math.Max(0,(local.rows.Count-1)/3);}}
 Data.Agent[] VisibleRows(){return local.rows.OrderByDescending(r=>r.seen).Skip(page*3).Take(3).ToArray();}
 void Tabs(){
  Box(302,23,202,40,panel,11,true);
  Box(showAgents?403:305,26,98,34,"343E4C",9);
  T("Usage",354,32,15,showAgents?muted:mint,true,1);
  T("Agents",452,32,15,showAgents?mint:muted,true,1);
 }
 void Fit(string text,int x,int y,int width,int height,string color,int size=16){
  using(var font=new Font("Segoe UI",size,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(C(color)))
  using(var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.LineLimit})
   g.DrawString(System.Text.RegularExpressions.Regex.Replace(text,@"\s+"," "),font,b,new RectangleF(x,y,width,height),fmt);
 }

 void AgentPage(){
  page=Math.Min(page,LastPage);
  T("Active agents  ·  "+local.agents,30,98,28,white,true);
  T("This PC   /   Updated every 5s",967,111,15,muted,false,2);
  int y=155;
  foreach(var r in VisibleRows()){
   Box(32,y,936,174,panel,16,true);
   Box(54,y+24,9,9,mint,5);
   T("Agent  "+r.id.Substring(Math.Max(0,r.id.Length-8)),72,y+15,18,white,true);
   Fit(r.action,295,y+17,465,26,mint);
   T("Last event  "+r.seen.ToLocalTime().ToString("HH:mm:ss"),943,y+18,14,muted,false,2);
   Line(54,y+51,946,y+51);
   T("TASK",54,y+66,13,purple,true);
   Fit(r.task==""?"Task unavailable":r.task,153,y+62,790,47,white);
   T("UPDATE",54,y+119,13,muted,true);
   Fit(r.update==""?"No progress message yet":r.update,153,y+115,790,47,muted);
   y+=186;
  }
  if(local.agents==0){
   T(local.stamp==DateTime.MinValue?"Reading local sessions…":local.skipped>0?"No active agents found in readable sessions":"No active agents",500,340,22,white,true,1);
   T("New local Codex tasks appear here automatically.",500,382,16,muted,false,1);
  }
  T("Unfinished turns active in the last 5 min  ·  Select a card for details",32,730,14,muted);
  if(LastPage>0){
   T("Previous",710,730,15,page>0?mint:muted,true);
   T((page+1)+" / "+(LastPage+1),843,730,15,white,true,1);
   T("Next",967,730,15,page<LastPage?mint:muted,true,2);
  }
 }
 bool Nav(float x,float y,bool click){
  bool tab=x>=302&&x<=504&&y>=23&&y<=63;
  bool card=!showAgents&&x>=668&&x<=968&&y>=158&&y<=298;
  int index=(int)((y-155)/186);
  bool detail=showAgents&&x>=32&&x<=968&&y>=155&&(y-155)%186<174&&index<VisibleRows().Length;
  bool paging=showAgents&&LastPage>0&&y>=720&&((x>=700&&x<=790)||(x>=900&&x<=968));
  bool hit=tab||card||detail||paging;
  if(showAgents||hit)Cursor=hit||(x>=850&&y>=23&&y<=62)?Cursors.Hand:Cursors.Default;
  if(click&&hit){
   if(tab||card){showAgents=card||x>=403;page=0;}
   if(paging)page=Math.Max(0,Math.Min(LastPage,page+(x<800?-1:1)));
   if(detail){
    var r=VisibleRows()[index];
    using(var f=new Form{Text="Pulse   /   "+r.id,ClientSize=new Size(720,480),StartPosition=FormStartPosition.CenterParent}){
     f.Controls.Add(new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=C(panel),ForeColor=C(white),Font=new Font("Segoe UI",12),Text=("TASK\n"+r.task+"\n\nLATEST UPDATE\n"+r.update+"\n\nLAST ACTION\n"+r.action+"  ·  "+r.seen.ToLocalTime()).Replace("\r","").Replace("\n","\r\n")});
     f.ShowDialog(this);
    }
   }
   Invalidate();
  }
  return hit;
 }
}
