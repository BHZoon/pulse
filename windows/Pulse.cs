using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Pulse:Form {
 const string white="F5F7FA", muted="A1ACB9", mint="67E5BD", purple="B6A4FF",panel="1B2028", edge="303843", bg="101419";
 Data account=new Data(),local=new Data();
 bool syncing,reading,forceLocal;
 bool left=true;
 decimal starting;
 const string settings=@"HKEY_CURRENT_USER\Software\PulseCodex";
 string CreditKey(){
  using(var sha=System.Security.Cryptography.SHA256.Create())
   return "Credits-"+BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(account.email.ToLowerInvariant())));
 }
 void Mode(bool remaining){
  left=remaining;Invalidate();
  try{Microsoft.Win32.Registry.SetValue(settings,"View",left?"Left":"Used");}catch{}
 }
 void SetCredits(){
  using(var f=new Form{Text="Starting credits",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(400,180),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",10)}){
   var note=new Label{Left=18,Top=14,Width=365,Height=62,Text="Enter the starting balance that represents 100%. Update it after adding credits. Enter 0 to clear it."};
   var input=new NumericUpDown{Left=20,Top=81,Width=355,DecimalPlaces=2,Maximum=1000000000,Value=starting};
   var ok=new Button{Left=275,Top=128,Width=100,Height=32,Text="Save",DialogResult=DialogResult.OK};
   var cancel=new Button{Left=165,Top=128,Width=100,Height=32,Text="Cancel",DialogResult=DialogResult.Cancel};
   f.Controls.AddRange(new Control[]{note,input,ok,cancel});f.AcceptButton=ok;f.CancelButton=cancel;
   input.Select(0,input.Text.Length);
   if(f.ShowDialog(this)==DialogResult.OK){
    starting=input.Value;Invalidate();
    if(account.email!="")try{Microsoft.Win32.Registry.SetValue(settings,CreditKey(),starting.ToString(CultureInfo.InvariantCulture));}catch{}
   }
  }
 }
 int range=7,hover=-1;
 float scale=1,ox,oy;
 Graphics g;
 Timer timer=new Timer{Interval=5000};
 static Color C(string c){return ColorTranslator.FromHtml("#"+c);}
 static GraphicsPath Round(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();float d=Math.Min(Math.Min(w,h),r*2);
  p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 void Box(float x,float y,float w,float h,string color,float r=12,bool border=false){
  using(var p=Round(x,y,w,h,r))using(var b=new SolidBrush(C(color)))using(var pen=new Pen(C(edge))){
   g.FillPath(b,p);if(border)g.DrawPath(pen,p);
  }
 }
 void T(string s,float x,float y,float size,string color=white,bool bold=false,int align=0){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(C(color)))using(var fmt=new StringFormat{Alignment=(StringAlignment)align,FormatFlags=StringFormatFlags.NoWrap}){
   g.DrawString(s,f,b,x,y,fmt);
  }
 }
 void Line(float x,float y,float x2,float y2,string c=edge,float width=1){
  using(var p=new Pen(C(c),width){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(p,x,y,x2,y2);
 }
 static string N(long n){return n.ToString("N0",CultureInfo.InvariantCulture);}
 static string Short(long n){return n>=1000000000?(n/1e9).ToString("0.##")+"B":n>=1000000?(n/1e6).ToString("0.##")+"M":n>=1000?(n/1e3).ToString("0.#")+"K":N(n);}
 static string Date(DateTime d){return d.ToString("MMM d",CultureInfo.InvariantCulture);}
 void Card(int x,string label,string value,string note,string color,int icon){
  Box(x,158,300,140,panel,16,true);
  T(label,x+21,176,15,muted,true);T(value,x+19,199,value.Length>11?32:38,white,true);T(note,x+21,259,14,color);
  float a=x+255;
  if(icon==2){Box(a,181,10,10,color,5);Box(a-5,194,20,6,color,3);}
  else for(int i=0;i<3;i++){int h=(icon==0?i+1:3-i)*5+3;Box(a-4+i*7,200-h,4,h,color,2);}
 }
 void Meter(int x,double remaining){
  remaining=Math.Max(0,Math.Min(100,remaining));
  double pct=left?remaining:100-remaining;
  string color=remaining<=10?"FFB580":mint;
  T(pct.ToString("0.#")+(left?"% left":"% used"),x+268,620,16,color,true,2);
  Box(x,654,268,7,edge,4);
  if(pct>0)Box(x,654,(float)(2.68*pct),7,color,4);
 }
 void Credits(){
  var c=Data.Obj(account.limits,"credits");
  T("Credits",678,620,16,white,true);
  decimal balance;
  if(Data.Str(c,"unlimited")=="True"){T("Unlimited",946,620,16,mint,true,2);return;}
  if(!decimal.TryParse(Data.Str(c,"balance"),NumberStyles.Float,CultureInfo.InvariantCulture,out balance)){
   T("Balance unavailable",678,654,14,muted);return;
  }
  if(starting>0 && balance<=starting){
   Meter(678,(double)balance/(double)starting*100);
   T(balance.ToString("0.##")+" / "+starting.ToString("0.##")+" left",678,674,13,muted);
   T("Edit",946,674,14,mint,true,2);
  }else{
   T(balance.ToString("0.##")+" left",946,620,16,white,true,2);
   T(starting>0?"Balance exceeds starting amount":"Set a starting amount to see %",678,648,13,muted);
   T(starting>0?"Update starting credits":"Set starting credits",678,674,14,mint,true);
  }
 }
 void Limit(J window,int x){
  if(window==null||!window.ContainsKey("usedPercent")||window["usedPercent"]==null){T("No limit data available",x,643,15,muted);return;}
  double used=Convert.ToDouble(window["usedPercent"]);int m=Convert.ToInt32(window["windowDurationMins"]);
  var label=m==10080?"Weekly":m==1440?"Daily":m==0?"Usage":m%60==0?(m/60)+"-hour":m+"-minute";
  T(label+" limit",x,620,16,white,true);Meter(x,100-used);
  long sec=Convert.ToInt64(window["resetsAt"]);
  if(sec>0&&sec<253402300800)T("Resets "+DateTimeOffset.FromUnixTimeSeconds(sec).LocalDateTime.ToString("MMM d  ·  HH:mm",CultureInfo.InvariantCulture)+" local",x,674,13,muted);
 }
 void PaintDashboard(Graphics graphics,int w,int h){
  g=graphics;g.Clear(C(bg));scale=Math.Min(w/1000f,h/772f);ox=(w-scale*1000)/2;oy=(h-scale*772)/2;
  g.TranslateTransform(ox,oy);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  Box(32,24,38,38,mint,11);
  float[] heights={8,19,12,24,11};for(int i=0;i<5;i++)Box(39+i*5,43-heights[i]/2,3,heights[i],bg,1.5f);
  T("Pulse",81,25,24,white,true);Box(165,23,119,39,panel,10,true);T(link==null?"Pair phone":"Phone • On",224,32,15,mint,true,1);
  string state=account.status+(account.plan.Length>0?"  ·  "+CultureInfo.InvariantCulture.TextInfo.ToTitleCase(account.plan):"");
  if(account.connected)Fit(state,530,32,305,26,mint,15); else {Box(650,23,180,39,mint,10); T(loggingIn?"Signing in…":syncing?"Checking…":"Sign in with Codex",740,32,15,bg,true,1);}
  Box(850,23,118,39,"252C35",10,true);T(syncing?"Syncing...":"Refresh",909,32,15,white,true,1);
  Line(32,81,968,81); Tabs(); if(showAgents){AgentPage();return;}
  bool cloud=account.cloud&&!forceLocal;var d=cloud?account:local;
  DateTime now=DateTime.UtcNow.Date;
  T("Usage overview",30,98,29,white,true);
  T(cloud?"Account history   /   UTC":account.cloud?"This PC   /   UTC":"Local Codex history   /   UTC",967,113,15,muted,false,2);
  bool ready=d.stamp!=DateTime.MinValue;
  var values=Enumerable.Range(0,range).Select(i=>d.Get(now.AddDays(i-range+1))).ToArray();
  Card(32,"Today",ready?N(d.Get(now)):"—","Tokens  ·  "+Date(now),mint,0);
  Card(350,"Last 7 days",ready?N(values.Skip(range-7).Sum()):"—","Tokens  ·  "+Date(now.AddDays(-6))+" – "+Date(now),purple,1);
  Card(668,"Running agents",local.stamp==DateTime.MinValue?"—":N(local.agents),"Estimated  ·  this PC only","88C8FF",2);
  Box(32,316,936,220,panel,16,true);
  T("Daily tokens",54,335,19,white,true);
  int sel=hover>=0&&hover<range?hover:range-1;
  T(Date(now.AddDays(sel-range+1))+"   /   "+(ready?N(values[sel]):"—")+" tokens",208,339,15,mint);
  Box(794,331,152,36,bg,10);Box(range==7?797:869,334,74,30,"343E4C",8);
  T("7 days",834,339,14,range==7?white:muted,true,1);T("28 days",906,339,14,range==28?white:muted,true,1);
  long peak=values.Max();float step=826f/range;
  for(int i=0;i<=3;i++){
   float y=489-i*34;Line(118,y,944,y);if(peak>0||i==0)T(Short((long)Math.Round(peak*i/3.0)),105,y-9,13,muted,false,2);
  }
  for(int i=0;i<range;i++){
   float center=118+step*(i+.5f),bar=range==7?55:17;
   float bh=peak>0?Math.Max(3,102f*values[i]/peak):3;
   Box(center-bar/2,489-bh,bar,bh,values[i]==0?"465363":i==sel?mint:"438E80",6);
   var day=now.AddDays(i-range+1);
   if(range==7||i%4==3)T(range==7?day.ToString("ddd",CultureInfo.InvariantCulture):Date(day),center,499,13,i==sel?mint:muted,i==sel,1);
  }
  if(peak==0)T(ready?"No tokens recorded in this period":"Reading usage...",530,425,16,muted,false,1);
  T("Limits & credits",32,555,20,white,true);
  Box(760,548,208,39,panel,11,true);Box(left?763:880,551,left?117:85,33,"343E4C",9);
  T("Remaining",821,557,15,left?white:muted,true,1);T("Used",922,557,15,left?muted:white,true,1);
  Box(32,600,936,112,panel,16,true);Line(344,621,344,691);Line(656,621,656,691);
  Limit(Data.Obj(account.limits,"primary"),54);Limit(Data.Obj(account.limits,"secondary"),366);Credits();
  string footer=local.skipped>0?"Local data incomplete":!account.cloud?"Account daily totals unavailable":cloud?"Show local history":"Show account history";
  T(footer,33,732,14,account.cloud?mint:muted);
  T(account.stamp==DateTime.MinValue?"Connecting to Codex...":"Account checked "+account.stamp.ToString("HH:mm:ss")+"   ·   Agents every 5s",500,732,14,muted,false,1);
  T("About this data",965,731,14,mint,true,2);
 }
 protected override void OnPaint(PaintEventArgs e){PaintDashboard(e.Graphics,ClientSize.Width,ClientSize.Height);}
 async void RefreshData(bool manual){
  if(!reading){reading=true;local=await Task.Run(()=>Data.Local());reading=false;Publish();Invalidate();}
  if(!loggingIn&&!syncing&&(manual||DateTime.Now-account.stamp>TimeSpan.FromMinutes(3))){
   syncing=true;Invalidate();var next=await Task.Run(()=>Data.Account());
   if(next.email!=account.email||account.stamp==DateTime.MinValue){
    starting=0;account=next;
    try{if(account.email!="")decimal.TryParse((string)Microsoft.Win32.Registry.GetValue(settings,CreditKey(),"0"),NumberStyles.Number,CultureInfo.InvariantCulture,out starting);}catch{}
    if(starting<0||starting>1000000000)starting=0;
   }
   account=next;Publish();syncing=false;Invalidate();
  }
 }
 protected override void OnMouseMove(MouseEventArgs e){
  float x=(e.X-ox)/scale,y=(e.Y-oy)/scale;
  if(x>=165&&x<=284&&y>=23&&y<=62){Cursor=Cursors.Hand;return;} if(!account.connected&&x>=650&&x<=830&&y>=23&&y<=62){Cursor=Cursors.Hand;return;} if(Nav(x,y,false)||showAgents)return; int next=x>=118&&x<944&&y>=382&&y<524?(int)((x-118)*range/826):-1;
  if(next!=hover){hover=next;Invalidate();}
  Cursor=(x>=760&&x<=968&&y>=548&&y<=587)||(x>=656&&x<=968&&y>=600&&y<=712)||(x>=850&&y>=23&&y<=62)||(x>=794&&y>=331&&y<=367)||(y>=722&&(x>830||account.cloud&&x<300))?Cursors.Hand:Cursors.Default;
 }
 protected override void OnMouseClick(MouseEventArgs e){
  float x=(e.X-ox)/scale,y=(e.Y-oy)/scale;
  if(x>=165&&x<=284&&y>=23&&y<=62){Phone();return;} if(!account.connected&&x>=650&&x<=830&&y>=23&&y<=62){SignIn();return;} if(x>=850&&y>=23&&y<=62){RefreshData(true);return;} if(Nav(x,y,true)||showAgents)return;
  if(x>=760&&x<=968&&y>=548&&y<=587)Mode(x<880);
  if(x>=656&&x<=968&&y>=600&&y<=712)SetCredits();
  if(x>=794&&x<=946&&y>=331&&y<=367){range=x<870?7:28;hover=-1;Invalidate();}
  if(y>=722&&x<300&&account.cloud){forceLocal=!forceLocal;Invalidate();}
  if(y>=722&&x>830)MessageBox.Show(this,"Codex account: "+(account.email==""?account.status:account.email)+"\n\nUse Sign in with Codex or switch accounts in Codex, then click Refresh. Pulse reads usage and limits through the installed Codex app server every three minutes. Account history appears when daily buckets include today. Missing dates count as zero.\n\nLocal totals include all Codex profiles sharing this history on this PC. They use changes in reported total tokens, including cached input. Days start at midnight UTC. Last 7 days includes today. These totals do not measure API spending or all ChatGPT conversations.\n\nAgents are an estimate of unfinished local Codex threads, including subagents, with activity in the past five minutes. Waiting or interrupted work may be counted and quiet jobs may be missed.\n\nHover over a bar for its total. F5 refreshes. Press 7 or 2 for 7 or 28 days.","About Pulse");
 }
 Pulse(){
  try{left=(string)Microsoft.Win32.Registry.GetValue(settings,"View","Left")!="Used";}catch{}
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Pulse   •   Codex usage";BackColor=C(bg);DoubleBuffered=true;ResizeRedraw=true;StartPosition=FormStartPosition.CenterScreen;
  MinimumSize=new Size(680,550);var area=Screen.PrimaryScreen.WorkingArea;
  float s=Math.Min(1.25f,Math.Min((area.Width-50)/1000f,(area.Height-90)/772f));ClientSize=new Size((int)(1000*s),(int)(772*s));
  FormClosed+=(o,e)=>{if(link!=null)link.Dispose();};Shown+=(o,e)=>{ResumePhone();RefreshData(true);timer.Start();};timer.Tick+=(o,e)=>RefreshData(false);
  KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Tab||e.Control&&e.KeyCode==Keys.A){showAgents=!showAgents;Invalidate();} if(e.KeyCode==Keys.P)Mode(!left);if(e.KeyCode==Keys.F5)RefreshData(true);if(e.KeyCode==Keys.D7||e.KeyCode==Keys.D2){range=e.KeyCode==Keys.D7?7:28;Invalidate();}};
 }
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread]static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();
  var p=new Pulse();
  if(args.Contains("--test")){
   var a=p.account=Data.Account();var l=p.local=Data.Local();
   using(var bmp=new Bitmap(1000,772))using(var graphics=Graphics.FromImage(bmp)){p.PaintDashboard(graphics,1000,772);bmp.Save("preview.png");graphics.ResetTransform();p.showAgents=true;p.PaintDashboard(graphics,1000,772);bmp.Save("agents.png");}
   System.IO.File.WriteAllText("check.txt",a.status+" limits="+(a.limits!=null)+" buckets="+a.days.Count+" today="+a.cloud+" local="+l.days.Count+" agents="+l.agents+" errors="+l.skipped);return;
  }
  Application.Run(p);
 }
}
