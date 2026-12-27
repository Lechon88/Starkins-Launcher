using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace StarkinsLauncher {
public class Asset { public string file {get;set;} public long bytes {get;set;} public string sha256 {get;set;} public string url {get;set;} }
public class LauncherRelease { public string version {get;set;} public Asset asset {get;set;} }
internal static partial class Catalogs {
 internal const string Repo="Lechon88/Starkins-Launcher";
 internal static readonly Version Current=new Version("2.0.0");
 internal static string StoreRoot { get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Starkins","Launcher");} }
 internal static string Legacy { get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Starkins","DirtTownLauncher");} }
 internal static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=1024*1024,RecursionLimit=32};
 internal static string Hash(byte[] bytes) {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
 internal static string HashFile(string path) {using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}
 internal static byte[] Resource(string name) {using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){if(s==null)return null;using(var result=new MemoryStream()){s.CopyTo(result);return result.ToArray();}}}
 internal static void Save(string path,byte[] data) {
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string temp=Path.Combine(Path.GetDirectoryName(path),Path.GetRandomFileName());
  try{File.WriteAllBytes(temp,data);if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}
  finally{if(File.Exists(temp))File.Delete(temp);}
 }
 // Redirect only to known HTTPS GitHub delivery hosts. Never send credentials.
 internal static byte[] Download(string url,long max,Action<int> progress=null) {
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  Uri next=new Uri(url);
  for(int tries=0;tries<6;tries++) {
   if(next.Scheme!="https"||!next.IsDefaultPort||next.UserInfo!=""||!(new[]{"github.com","api.github.com","raw.githubusercontent.com","release-assets.githubusercontent.com","objects.githubusercontent.com","github-releases.githubusercontent.com"}).Contains(next.Host))throw new IOException("Unzulässiges Download-Ziel.");
   var req=(HttpWebRequest)WebRequest.Create(next);req.AllowAutoRedirect=false;req.Timeout=max==2097152?6500:15000;req.ReadWriteTimeout=max==2097152?6500:20000;req.UserAgent="Starkins-Launcher/2.0.0";req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
   using(var resp=(HttpWebResponse)req.GetResponse()) {
    int code=(int)resp.StatusCode;
    if(code>=300&&code<400){string dest=resp.Headers["Location"];if(String.IsNullOrEmpty(dest))throw new IOException("Download-Weiterleitung fehlt.");next=new Uri(next,dest);continue;}
    if(code!=200||resp.ContentLength>max)throw new IOException("Download zu groß oder nicht verfügbar.");
    using(var stream=resp.GetResponseStream())using(var data=new MemoryStream()){
     var buf=new byte[65536];int n;while((n=stream.Read(buf,0,buf.Length))>0){if(data.Length+n>max)throw new IOException("Download überschreitet die erlaubte Größe.");data.Write(buf,0,n);if(progress!=null && resp.ContentLength>0)progress((int)Math.Min(100,data.Length*100/resp.ContentLength));}return data.ToArray();
    }
   }
  }
  throw new IOException("Zu viele Weiterleitungen.");
 }
}
}

