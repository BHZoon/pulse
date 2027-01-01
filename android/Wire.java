package app.pulse.codexmonitor;
import java.io.*;
import java.net.*;
import java.security.*;
import java.security.cert.X509Certificate;
import javax.net.ssl.*;
import java.util.Base64;

class Wire {
 static String fetch(String host,String pin,String key) throws Exception{
  byte[] expected=Base64.getDecoder().decode(pin), token=Base64.getDecoder().decode(key);
  SSLContext ctx=SSLContext.getInstance("TLSv1.2");
  ctx.init(null,new TrustManager[]{new X509TrustManager(){
   public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}
   public void checkClientTrusted(X509Certificate[] chain,String type)throws java.security.cert.CertificateException{throw new java.security.cert.CertificateException();}
   public void checkServerTrusted(X509Certificate[] chain,String type)throws java.security.cert.CertificateException{
    try{
     chain[0].checkValidity();
     if(!MessageDigest.isEqual(expected,MessageDigest.getInstance("SHA-256").digest(chain[0].getEncoded())))throw new GeneralSecurityException();
    }catch(Exception e){throw new java.security.cert.CertificateException(e);}
   }
  }},null);
  try(SSLSocket s=(SSLSocket)ctx.getSocketFactory().createSocket()){
   s.connect(new InetSocketAddress(host,48736),4500);s.setSoTimeout(6000);s.setEnabledProtocols(new String[]{"TLSv1.2"});s.startHandshake();
   s.getOutputStream().write(token);s.getOutputStream().flush();
   DataInputStream in=new DataInputStream(s.getInputStream());int n=in.readInt();if(n<1||n>2000000)throw new IOException();
   byte[] b=new byte[n];in.readFully(b);return new String(b,"UTF-8");
  }
 }
}
