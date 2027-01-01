package app.pulse.codexmonitor;
import android.app.*;
import android.os.*;
import android.widget.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.view.*;
import android.content.*;
import org.json.*;
import java.util.*;
import java.text.*;
import java.io.*;
import java.net.*;

public class Main extends Activity {
 static final int BG=0xff101419, PANEL=0xff1b2028, FG=0xfff5f7fa, DIM=0xffa1acb9, MINT=0xff67e5bd, LILAC=0xffb6a4ff;
 LinearLayout root,body;
 ScrollView scroll;
 JSONObject data;
 boolean agents,month,used;
 String status="";
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 void pad(View v,int n){int p=dp(n);v.setPadding(p,p,p,p);}
 void box(View v,int c){GradientDrawable g=new GradientDrawable();g.setColor(c);g.setCornerRadius(dp(15));v.setBackground(g);}
 LinearLayout layout(LinearLayout p,boolean horizontal){
  LinearLayout l=new LinearLayout(this);l.setOrientation(horizontal?0:1);l.setGravity(Gravity.CENTER_VERTICAL);if(p!=null)p.addView(l,-1,-2);return l;
 }
 LinearLayout card(){LinearLayout l=layout(body,false);box(l,PANEL);pad(l,16);((LinearLayout.LayoutParams)l.getLayoutParams()).bottomMargin=dp(12);return l;}
 TextView text(LinearLayout p,String s,int size,int color){
  TextView t=new TextView(this);t.setText(s);t.setTextSize(size);t.setTextColor(color);t.setPadding(0,dp(4),0,dp(4));t.setGravity(Gravity.CENTER_VERTICAL);
  if(size>=18)t.setTypeface(Typeface.DEFAULT_BOLD);
  if(p.getOrientation()==0)p.addView(t,new LinearLayout.LayoutParams(0,-2,1));else p.addView(t,-1,-2);return t;
 }
 TextView button(LinearLayout p,String label,boolean on,View.OnClickListener click){
  TextView v=text(p,label,15,on?BG:MINT);v.setGravity(Gravity.CENTER);v.setMinHeight(dp(48));v.setTypeface(Typeface.DEFAULT_BOLD);box(v,on?MINT:BG);v.setOnClickListener(click);return v;
 }
 String num(long n){return NumberFormat.getIntegerInstance().format(n);}
 void dashboard(){
  int pos=scroll.getScrollY();body.removeAllViews();
  JSONArray rows=data.optJSONArray("agents"),days=data.optJSONArray("days");
  LinearLayout tabs=layout(body,true);
  button(tabs,"Usage",!agents,v->{agents=false;scroll.scrollTo(0,0);dashboard();});
  button(tabs,"Agents · "+rows.length(),agents,v->{agents=true;scroll.scrollTo(0,0);dashboard();});
  text(body,status,13,DIM).setMinHeight(dp(44));
  if(agents){
   if(rows.length()==0)text(card(),"No active agents",18,FG);
   for(int i=0;i<rows.length();i++){
    JSONObject r=rows.optJSONObject(i);LinearLayout a=card();
    text(a,r.optString("action"),18,MINT);
    text(a,r.optString("id")+"  ·  "+r.optString("time"),13,DIM);
    text(a,"TASK",12,LILAC);text(a,r.optString("task","Unavailable"),16,FG);
    text(a,"LATEST UPDATE",12,LILAC);text(a,r.optString("update","Waiting for an update"),15,DIM);
   }
   text(body,"Unfinished local turns with activity in the last five minutes.",13,DIM);
  }else{
   LinearLayout a=card();
   text(a,"Today  /  tokens · UTC",14,MINT);text(a,num(days.optLong(27)),32,FG);
   long sum=0,peak=1;int start=month?0:21;
   for(int i=start;i<28;i++){sum+=days.optLong(i);peak=Math.max(peak,days.optLong(i));}
   text(a,num(sum)+" over "+(28-start)+" days",16,DIM);
   LinearLayout choice=layout(a,true);button(choice,"7 days",!month,v->{month=false;dashboard();});button(choice,"28 days",month,v->{month=true;dashboard();});
   a=card();LinearLayout title=layout(a,true);text(title,"Limits",19,FG);
   button(title,used?"Used ▾":"Remaining ▾",false,v->{used=!used;dashboard();});
   JSONArray limits=data.optJSONArray("limits");
   if(limits==null||limits.length()==0)text(a,"Limits unavailable",15,DIM);
   else for(int i=0;i<limits.length();i++){
    JSONObject l=limits.optJSONObject(i);double pct=l.optDouble("pct",0);if(!used)pct=100-pct;
    text(a,l.optString("name")+"     "+new DecimalFormat("0.#").format(pct)+"%",16,FG);
    meter(a,pct,LILAC);
    if(l.optLong("reset")>0)text(a,"Resets "+new SimpleDateFormat("MMM d · HH:mm",Locale.getDefault()).format(new Date(l.optLong("reset")*1000)),13,DIM);
   }
   text(a,"Credits   "+data.optString("credits","Unavailable"),15,DIM);
   a=card();text(a,"Daily tokens",19,FG);text(a,data.optString("source"),13,DIM);
   SimpleDateFormat date=new SimpleDateFormat("MMM d",Locale.getDefault());date.setTimeZone(TimeZone.getTimeZone("UTC"));
   for(int i=27;i>=start;i--){
    LinearLayout line=layout(a,true);text(line,date.format(new Date(data.optLong("stamp")-(27-i)*86400000L)),14,DIM);
    text(line,num(days.optLong(i)),14,FG).setGravity(Gravity.END);
    meter(a,100.0*days.optLong(i)/peak,MINT);
   }
  }
  scroll.post(()->scroll.scrollTo(0,pos));
 }
 void meter(LinearLayout p,double pct,int color){
  ProgressBar b=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);b.setMax(1000);b.setProgress((int)(pct*10));b.setProgressTintList(android.content.res.ColorStateList.valueOf(color));p.addView(b,-1,dp(12));
 }
 SharedPreferences prefs;
 Handler h=new Handler(Looper.getMainLooper());
 long shown=-1;
 boolean lastRun;
 Runnable tick=new Runnable(){public void run(){
  if(shown!=Monitor.updated||lastRun!=Monitor.running){shown=Monitor.updated;lastRun=Monitor.running;render();}
  h.postDelayed(this,1000);
 }};
 protected void onCreate(Bundle b){
  super.onCreate(b);
  prefs=getSharedPreferences("pulse",0);
  root=layout(null,false);root.setBackgroundColor(BG);
  root.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(dp(16),i.getSystemWindowInsetTop()+dp(10),dp(16),i.getSystemWindowInsetBottom());return i;});
  LinearLayout head=layout(root,true);
  ImageView icon=new ImageView(this);icon.setImageResource(R.drawable.pulse);head.addView(icon,dp(34),dp(34));
  text(head,"  Pulse",25,FG);
  button(head,"Phone link",false,v->settings());
  scroll=new ScrollView(this);root.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
  body=layout(null,false);scroll.addView(body,-1,-2);body.setPadding(0,dp(14),0,dp(24));
  setContentView(root);render();
 }
 protected void onResume(){super.onResume();h.post(tick);}
 protected void onPause(){h.removeCallbacks(tick);super.onPause();}
 void render(){
  data=Monitor.latest;status=Monitor.status;
  if(data!=null&&Monitor.running){dashboard();return;}
  body.removeAllViews();LinearLayout c=card();
  boolean paired=prefs.contains("pair");
  text(c,Monitor.running?status:paired?"Monitoring paused":"Connect your PC",22,FG);
  if(!paired){
   text(c,"1   Open Pulse on Windows and choose Pair phone.",16,FG);
   text(c,"2   Save Pulse-pair.json and transfer it privately to this phone.",16,FG);
   text(c,"3   Join the same network, then import the file below. Delete both copies afterward.",16,FG);
   button(c,"Import pairing file",true,v->pick());
  }else{
   text(c,"Keep Pulse open on Windows and both devices on the same network. Allow Pulse through Windows Firewall on private networks.",16,DIM);
   button(c,Monitor.running?"Stop monitoring":"Start monitoring",true,v->{if(Monitor.running)stopService(new Intent(this,Monitor.class));else start();});
  }
  text(body,"Your notification shows remaining usage and active agents. Limits refresh about every 3 minutes. Agent counts refresh every 15 seconds.",14,DIM);
 }
 void settings(){
  if(!prefs.contains("pair")){pick();return;}
  new AlertDialog.Builder(this).setTitle("Phone link").setItems(new String[]{Monitor.running?"Stop monitoring":"Start monitoring","Forget PC","Notification settings"},(d,i)->{
   if(i==0){if(Monitor.running)stopService(new Intent(this,Monitor.class));else start();}
   if(i==1){stopService(new Intent(this,Monitor.class));prefs.edit().clear().apply();Monitor.latest=null;render();}
   if(i==2)startActivity(new Intent("android.settings.APP_NOTIFICATION_SETTINGS").putExtra("android.provider.extra.APP_PACKAGE",getPackageName()));
  }).show();
 }
 void pick(){startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*"),44);}
 protected void onActivityResult(int r,int code,Intent i){
  super.onActivityResult(r,code,i);if(r!=44||code!=RESULT_OK||i==null)return;
  try(InputStream in=getContentResolver().openInputStream(i.getData())){
   ByteArrayOutputStream buf=new ByteArrayOutputStream();int b;
   while((b=in.read())!=-1){if(buf.size()>2048)throw new IOException();buf.write(b);}
   JSONObject p=new JSONObject(buf.toString("UTF-8"));String host=p.getString("host");
   if(!host.matches("[0-9]{1,3}(\\.[0-9]{1,3}){3}")||!InetAddress.getByName(host).isSiteLocalAddress())throw new IOException();
   for(String key:new String[]{"pin","key"})if(Base64.getDecoder().decode(p.getString(key)).length!=32)throw new IOException();
   prefs.edit().putString("pair",p.toString()).apply();render();start();
  }catch(Exception e){Toast.makeText(this,"Choose Pulse-pair.json from Windows Pulse.",Toast.LENGTH_LONG).show();}
 }
 void start(){
  if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0){
   requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},11);return;
  }
  startForegroundService(new Intent(this,Monitor.class));
 }
 public void onRequestPermissionsResult(int r,String[] p,int[] g){
  super.onRequestPermissionsResult(r,p,g);
  if(r==11&&g.length>0&&g[0]==0)start();else Toast.makeText(this,"Allow notifications under Phone link > Notification settings.",Toast.LENGTH_LONG).show();
 }
}
