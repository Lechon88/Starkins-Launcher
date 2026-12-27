using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace StarkinsLauncher {
 internal static class Integrated {
  internal static void Direct(string path) {
   for(string p=Path.GetFullPath(path);!String.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
    if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
     throw new IOException("Verknüpfter Zielpfad. Bitte den direkten Ordner nutzen.");
  }
 }
 internal static class Worker {
  internal static string ApplicationPath(){return System.Windows.Forms.Application.ExecutablePath;}
  internal static string Stable {get{return Path.Combine(Catalogs.Legacy,"Starkins_DirtTown_Launcher.exe");}}
  internal static bool IsStable {get{return Path.GetFullPath(ApplicationPath()).Equals(Path.GetFullPath(Stable),StringComparison.OrdinalIgnoreCase);}}
  internal static bool Bootstrap(){
   if(IsStable){CreateShortcut();return false;}
   Integrated.Direct(Stable);
   if(!File.Exists(Stable)||VersionOf(Stable)<Catalogs.Current)Catalogs.Save(Stable,File.ReadAllBytes(ApplicationPath()));
   Process.Start(new ProcessStartInfo(Stable){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(Stable)});
   return true;
  }
  static void CreateShortcut(){
   // One per-user Start menu shortcut, no removal or modification of existing shortcuts.
   try{
    string dir=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    string path=Path.Combine(dir,"Starkins Launcher.lnk");
    if(File.Exists(path))return;
    var type=Type.GetTypeFromProgID("WScript.Shell");
    object shell=Activator.CreateInstance(type);
    object shortcut=type.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});
    var st=shortcut.GetType();
    st.InvokeMember("TargetPath",BindingFlags.SetProperty,null,shortcut,new object[]{Stable});
    st.InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,shortcut,new object[]{Path.GetDirectoryName(Stable)});
    st.InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,new object[0]);
   }catch{}
  }
  internal static Version VersionOf(string file){try{return new Version(FileVersionInfo.GetVersionInfo(file).FileVersion);}catch{return new Version(0,0);}}
  internal static void ReplaceVerified(string source,string target,string digest){
   Integrated.Direct(source);Integrated.Direct(target);
   byte[] b=File.ReadAllBytes(source);
   if(Catalogs.Hash(b)!=digest||VersionOf(source)<=VersionOf(target))throw new IOException("Launcher-Update ungültig oder älter.");
   Catalogs.Save(target,b);
   if(Catalogs.HashFile(target)!=digest)throw new IOException("Launcher-Prüfsumme nach Austausch falsch.");
  }
  internal static int Finish(string pid,string hash){
   try{
    int old=int.Parse(pid);
    try{using(var p=Process.GetProcessById(old)){if(!p.WaitForExit(30000))throw new IOException("Launcher konnte nicht geschlossen werden.");}}catch(ArgumentException){}
    ReplaceVerified(ApplicationPath(),Stable,hash);
    Process.Start(new ProcessStartInfo(Stable){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(Stable)});return 0;
   }catch(Exception e){try{Catalogs.Save(Path.Combine(Catalogs.StoreRoot,"update-error.txt"),Encoding.UTF8.GetBytes(e.Message));if(File.Exists(Stable))Process.Start(Stable);}catch{}return 1;}
  }
 }
}

