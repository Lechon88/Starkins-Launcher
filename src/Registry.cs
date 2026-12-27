using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace StarkinsLauncher {
public class Project {
 public string id,name,description,repository,kind;
 public LauncherRelease baseline;
}
public class Registry {
 public int schema,revision;
 public LauncherRelease launcher;
 public Project[] projects;
}
internal static partial class Catalogs {
 internal static string Raw(string repo){return "https://raw.githubusercontent.com/"+repo+"/main/";}
 static void Check(bool ok){if(!ok)throw new InvalidDataException("Ungültige Projektdaten. Bitte erneut prüfen.");}
 static bool Match(string s,string pattern){return s!=null&&Regex.IsMatch(s,@"\A"+pattern+@"\z");}
 internal static Version Validate(string repo,LauncherRelease r,bool requireAsset=true){
  Check(Match(repo,@"Lechon88/Starkins-[a-zA-Z0-9_-]{1,60}"));
  Check(r!=null&&Match(r.version,@"[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}"));
  if(requireAsset||r.asset!=null){
   var a=r.asset;
   Check(a!=null&&a.bytes>=1024&&a.bytes<=100*1024*1024&&Match(a.sha256,"[a-f0-9]{64}")&&Match(a.file,@"[a-zA-Z0-9][a-zA-Z0-9_.-]{1,95}\.exe"));
   Check(a.url==Raw(repo)+"packages/"+r.version+"/"+a.file);
  }
  return new Version(r.version);
 }
 static T Read<T>(byte[] bytes){
  Check(bytes!=null&&bytes.Length<=524288);
  return new JavaScriptSerializer().Deserialize<T>(Encoding.UTF8.GetString(bytes).TrimStart('\ufeff'));
 }
 internal static Registry Parse(byte[] bytes){
  var c=Read<Registry>(bytes);
  Check(c!=null&&c.schema==1&&c.revision>0&&c.projects!=null&&c.projects.Length>0&&c.projects.Length<=100);
  Check(Validate(Repo,c.launcher,false)<=Current||c.launcher.asset!=null);
  var ids=new HashSet<string>();
  foreach(var p in c.projects){
   Check(p!=null&&Match(p.id,"[a-z][a-z0-9-]{0,40}")&&ids.Add(p.id)&&!String.IsNullOrWhiteSpace(p.name)&&p.name.Length<=50&&
    !String.IsNullOrWhiteSpace(p.description)&&p.description.Length<=240&&(p.kind=="winforms-v1"||p.kind=="app"));
   Validate(p.repository,p.baseline);
  }
  return c;
 }
 internal static bool Accept(Registry current,Registry next){
  if(next.revision<current.revision||new Version(next.launcher.version)<new Version(current.launcher.version))return false;
  foreach(var p in next.projects){
   var old=current.projects.FirstOrDefault(x=>x.id==p.id);
   if(old!=null&&(p.repository!=old.repository||new Version(p.baseline.version)<new Version(old.baseline.version)))return false;
  }
  return true;
 }
 static string Index(string root){return Path.Combine(root,"projects.json");}
 internal static Registry Initial(string root){
  var built=Parse(Resource("registry"));
  try{var r=Parse(File.ReadAllBytes(Index(root)));if(Accept(built,r))return r;}catch{}
  return built;
 }
 // Read both the API and raw endpoint. They can temporarily have different revisions.
 static IEnumerable<byte[]> Feeds(string repo,string file){
  var tasks=new[]{true,false}.Select(api=>Task.Run<byte[]>(()=>{
   try{
    if(!api)return Download(Raw(repo)+file,2097152);
    var data=Download("https://api.github.com/repos/"+repo+"/contents/"+file+"?ref=main",2097152);
    var blob=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(data));
    if((string)blob["encoding"]=="base64"&&(string)blob["path"]==file)return Convert.FromBase64String((string)blob["content"]);
   }catch{}
   return null;
  })).ToArray();
  Task.WaitAll(tasks);return tasks.Select(t=>t.Result).Where(b=>b!=null);
 }
 internal static Registry Refresh(string root,Registry current){
  Registry best=null;byte[] data=null;
  foreach(var b in Feeds(Repo,"projects.json")){
   try{var next=Parse(b);if(Accept(current,next)&&(best==null||next.revision>best.revision)){best=next;data=b;}}catch{}
  }
  if(best==null)throw new IOException("Projektliste nicht erreichbar.");
  Save(Index(root),data);return best;
 }
 internal static string ReleasePath(string root,Project p){return Path.Combine(root,"projects","p-"+p.id,"project.json");}
 internal static LauncherRelease Available(string root,Project p,bool refresh){
  var current=p.baseline;
  try{
   var r=Read<LauncherRelease>(File.ReadAllBytes(ReleasePath(root,p)));
   if(Validate(p.repository,r)>new Version(current.version))current=r;
  }catch{}
  if(refresh)foreach(var b in Feeds(p.repository,"project.json")){
   try{
    var next=Read<LauncherRelease>(b);
    if(Validate(p.repository,next)>new Version(current.version))current=next;
   }catch{}
  }
  return current;
 }
 internal static string PathFor(string root,Asset a){return Path.Combine(root,"packages",a.sha256.Substring(0,24),a.file);}
 internal static bool Matches(string path,Asset a){
  return File.Exists(path)&&new FileInfo(path).Length==a.bytes&&HashFile(path)==a.sha256;
 }
 internal static string Package(string root,string repo,Asset a,Action<int> progress){
  var path=PathFor(root,a);
  Integrated.Direct(path);
  if(!Matches(path,a)){
   var data=Download(a.url,a.bytes,progress);
   if(data.LongLength!=a.bytes||Hash(data)!=a.sha256)throw new IOException("Download unvollständig oder Prüfsumme falsch.");
   Save(path,data);
  }
  if(!Matches(path,a))throw new IOException("Dateiprüfung fehlgeschlagen.");
  return path;
 }
}
}