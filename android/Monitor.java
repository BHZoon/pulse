package app.pulse.codexmonitor;
import android.app.*;
import android.os.*;
import android.content.*;
import org.json.*;
import java.util.concurrent.*;
import java.text.*;
import java.util.*;
public class Monitor extends Service {
 static volatile JSONObject latest;
 static volatile String status="Connecting…";
 static volatile boolean running;
 static volatile long updated;
 final ScheduledExecutorService jobs=Executors.newSingleThreadScheduledExecutor();
 boolean started;
 volatile boolean closed;
 static final String CHANNEL="monitor";
 public IBinder onBind(Intent i){return null;}
 public void onCreate(){
  NotificationChannel c=new NotificationChannel(CHANNEL,"Pulse live usage",NotificationManager.IMPORTANCE_LOW);
  c.setShowBadge(false);getSystemService(NotificationManager.class).createNotificationChannel(c);
 }
 Notification note(String title,String detail){
  PendingIntent open=PendingIntent.getActivity(this,1,new Intent(this,Main.class).addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP),PendingIntent.FLAG_IMMUTABLE);
  PendingIntent stop=PendingIntent.getService(this,2,new Intent(this,Monitor.class).setAction("stop"),PendingIntent.FLAG_IMMUTABLE);
  return new Notification.Builder(this,CHANNEL).setSmallIcon(R.drawable.status).setContentTitle(title).setContentText(detail)
   .setStyle(new Notification.BigTextStyle().bigText(detail)).setOnlyAlertOnce(true).setOngoing(true).setColor(0xff67e5bd)
   .setVisibility(Notification.VISIBILITY_PRIVATE).setContentIntent(open).setShowWhen(true)
   .addAction(new Notification.Action.Builder(android.graphics.drawable.Icon.createWithResource(this,R.drawable.status),"Stop",stop).build()).build();
 }
 public int onStartCommand(Intent i,int flags,int id){
  if(i!=null&&"stop".equals(i.getAction())){stopSelf();return START_NOT_STICKY;}
  if(!started){
   startForeground(17,note("Pulse · Connecting","Looking for your Windows PC"));
   started=true;running=true;status="Connecting…";
   jobs.scheduleWithFixedDelay(this::poll,0,15,TimeUnit.SECONDS);
  }
  return START_NOT_STICKY;
 }
 synchronized void post(JSONObject j,String s,String title,String detail){
  if(closed)return;
  latest=j;status=s;updated=System.currentTimeMillis();
  getSystemService(NotificationManager.class).notify(17,note(title,detail));
 }
 void poll(){
  try{
   JSONObject pair=new JSONObject(getSharedPreferences("pulse",0).getString("pair",""));
   JSONObject j=new JSONObject(Wire.fetch(pair.getString("host"),pair.getString("pin"),pair.getString("key")));
   long stamp=j.getLong("stamp");
   if(Math.abs(System.currentTimeMillis()-stamp)>120000)throw new Exception();
   String time=new SimpleDateFormat("HH:mm:ss",Locale.getDefault()).format(new Date(stamp));
   JSONArray a=j.getJSONArray("limits");
   String left="Limits unavailable",more="";
   for(int k=0;k<a.length();k++){
    JSONObject l=a.getJSONObject(k);String pct=new DecimalFormat("0.#").format(Math.max(0,100-l.getDouble("pct")))+"% left";
    if(k==0)left=pct;more+=(k==0?"":"  ·  ")+l.getString("name")+" "+pct;
   }
   int n=j.getInt("count");
   String count=n+(n==1?" agent":" agents");
   String label="Updated "+time+(j.optBoolean("partial")?" · Partial history":"");
   post(j,label,left+"  ·  "+count,(more.isEmpty()?"Check Codex sign-in on PC":more)+"\n"+label);
  }catch(Exception e){post(null,"PC offline · Retrying every 15 seconds","Pulse · Data unavailable","Check Wi-Fi, PC clock and Pulse on Windows. Retrying…");}
 }
 public synchronized void onDestroy(){closed=true;running=false;jobs.shutdownNow();latest=null;status="Stopped";stopForeground(true);super.onDestroy();}
}
