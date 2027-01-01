using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;
using System.Web.Script.Serialization;

class PhoneLink:IDisposable {
 TcpListener server;
 X509Certificate2 cert;
 byte[] secret;
 public volatile string payload;
 public string host;
 public static string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PulseMonitor","phone.bin");
 static bool Private(IPAddress ip){
  var b=ip.GetAddressBytes();
  return b.Length==4&&(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31);
 }
 public static string[] Addresses(){
  return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(u=>u.Address).Where(Private).Select(x=>x.ToString()).Distinct().ToArray();
 }
 public PhoneLink(string address,bool test=false){
  byte[] pfx;
  if(address==null){
   var raw=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
   using(var rd=new BinaryReader(new MemoryStream(raw))){host=rd.ReadString();secret=rd.ReadBytes(32);pfx=rd.ReadBytes(rd.ReadInt32());}
  }else{
   host=address;secret=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(secret);
   using(var key=new RSACng(2048)){
    var req=new CertificateRequest("CN=Pulse",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
    using(var c=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddYears(5)))pfx=c.Export(X509ContentType.Pfx);
   }
  }
  var ip=IPAddress.Parse(host);if(!Private(ip)&&!(test&&IPAddress.IsLoopback(ip)))throw new Exception("Select a private network.");
  cert=new X509Certificate2(pfx,"",X509KeyStorageFlags.UserKeySet);
  server=new TcpListener(ip,48736);server.Start(4);
  try{
   if(address!=null&&!test){
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    using(var ms=new MemoryStream())using(var wr=new BinaryWriter(ms)){
     wr.Write(host);wr.Write(secret);wr.Write(pfx.Length);wr.Write(pfx);wr.Flush();
     File.WriteAllBytes(file,ProtectedData.Protect(ms.ToArray(),null,DataProtectionScope.CurrentUser));
    }
   }
   Task.Run((Action)Listen);
  }catch{Dispose();throw;}
 }
 public string Pair(){
  using(var sha=SHA256.Create())return new JavaScriptSerializer().Serialize(new{host=host,pin=Convert.ToBase64String(sha.ComputeHash(cert.RawData)),key=Convert.ToBase64String(secret)});
 }
 volatile bool closed;
 void Listen(){
  while(!closed)try{
   using(var c=server.AcceptTcpClient()){
    var ip=((IPEndPoint)c.Client.RemoteEndPoint).Address;
    if(!Private(ip)&&!IPAddress.IsLoopback(ip))continue;
    c.ReceiveTimeout=4000;c.SendTimeout=4000;
    using(var tls=new SslStream(c.GetStream(),false)){
     tls.AuthenticateAsServer(cert,false,System.Security.Authentication.SslProtocols.Tls12,false);
     int diff=0;for(int i=0;i<32;i++)diff|=tls.ReadByte()^secret[i];
     var s=payload;if(diff!=0||s==null||closed)continue;
     var bytes=Encoding.UTF8.GetBytes(s);
     tls.Write(BitConverter.GetBytes(IPAddress.HostToNetworkOrder(bytes.Length)));tls.Write(bytes);tls.Flush();
    }
   }
  }catch{if(!closed)System.Threading.Thread.Sleep(100);}
 }
 public void Dispose(){closed=true;server.Stop();cert.Dispose();}
}
partial class Pulse{
 PhoneLink link;
 void Publish(){if(link!=null&&local.stamp!=DateTime.MinValue)link.payload=Snapshot.Export(local,account);}
 void ResumePhone(){
  if(File.Exists(PhoneLink.file))try{link=new PhoneLink(null);}catch{MessageBox.Show("Phone link offline. Pair again if your network address changed.","Pulse");}
 }
 void Phone(){
  try{
   if(link!=null||File.Exists(PhoneLink.file)){
    if(MessageBox.Show(this,"Stop sharing and revoke the pairing file?","Pulse phone link",MessageBoxButtons.YesNo)==DialogResult.Yes){
     if(link!=null)link.Dispose();link=null;File.Delete(PhoneLink.file);Invalidate();
    }return;
   }
   var ips=PhoneLink.Addresses();if(ips.Length==0){MessageBox.Show("Connect to a private Wi-Fi or Ethernet network first.");return;}
   using(var d=new Form{Text="Pair Android phone",ClientSize=new System.Drawing.Size(440,224),StartPosition=FormStartPosition.CenterParent,Font=new System.Drawing.Font("Segoe UI",10)}){
    var list=new ComboBox{Left=20,Top=118,Width=390,DropDownStyle=ComboBoxStyle.DropDownList};list.Items.AddRange(ips);list.SelectedIndex=0;
    d.Controls.AddRange(new Control[]{new Label{Left=20,Top=12,Width=400,Height=103,Text="Share usage, limits and agent task text over TLS while Pulse is open. Anyone with the pairing file can read this data on your network. Choose the address on your phone’s network. Allow private networks only if Windows asks."},list,new Button{Left=190,Top=164,Width=220,Height=40,Text="Save pairing file and start",DialogResult=DialogResult.OK}});
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    using(var save=new SaveFileDialog{FileName="Pulse-pair.json",Filter="Private pairing file|*.json"}){
     if(save.ShowDialog(this)!=DialogResult.OK)return;
     link=new PhoneLink(list.Text);
     try{File.WriteAllText(save.FileName,link.Pair());Publish();Invalidate();}
     catch{link.Dispose();link=null;File.Delete(PhoneLink.file);throw;}
     MessageBox.Show("Transfer the file privately to your phone and import it in Pulse. Delete both copies after pairing. Click Phone • On to revoke access.","Pulse");
    }
   }
  }catch(Exception e){MessageBox.Show(e.Message,"Phone pairing failed");}
 }
}
