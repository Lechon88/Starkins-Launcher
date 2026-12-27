using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using System.Text;
namespace StarkinsLauncher {
internal sealed partial class MainWindow {
 readonly string root;
 Registry catalog;
 Panel main;
 Form project;
 string selected,connection="Offline";
 bool busy,closing;
 Label status;
 Image cover;
 Button launch;
 Panel progress;
 internal MainWindow():this(Catalogs.StoreRoot,true){}
 internal MainWindow(string work,bool online){
  root=work;live=online;
  Text="Starkins Launcher";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Font=Ft(15);ForeColor=Ink;BackColor=Bg;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(1096,680);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;AutoScroll=true;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;
  Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
  logo=AssetImage("logo");
  main=P(this,0,0,1096,680,Bg);
  if(live&&!File.Exists(identityFile)){
   var prev=Path.Combine(Catalogs.Legacy,"launcher-user.json");
   if(File.Exists(prev))Catalogs.Save(identityFile,File.ReadAllBytes(prev));
  }
  LoadIdentity();catalog=Catalogs.Initial(root);
  if(live)Cover("Suche nach Updates","Die Launcher-Version wird überprüft …");
  Shown+=delegate{if(live)RefreshOnline();else Route();};
 }
 void Open(string uri){try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}catch(Exception e){Report(e.Message);}}
 void Report(string message){if(status!=null&&!status.IsDisposed)status.Text=message;}
 void Progress(int n,string message){
  if(gateMessage!=null){gateMessage.Text=message;return;}
  if(progress!=null){progress.Width=progress.Parent.ClientSize.Width*Math.Max(0,Math.Min(100,n))/100;progress.Visible=true;}
  Report(message);
 }
 void Post(int n,string message){
  if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{if(busy)Progress(n,message);}));
 }
 static void EnsureUI(){
  if(!(System.Threading.SynchronizationContext.Current is WindowsFormsSynchronizationContext))
   System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
 }
 async void RefreshOnline(){
  if(checking||busy)return;
  EnsureUI();
  checking=true;Cover("Suche nach Updates","Projekte und Launcher-Version werden geprüft …");
  try{catalog=await Task.Run(()=>Catalogs.Refresh(root,catalog));connection="Verbunden";}
  catch{connection="Offline";}
  finally{checking=false;}
  if(!IsDisposed)Route();
 }
 async void StartProject(Project item){
  if(busy||Required||project!=null)return;
  EnsureUI();
  var initialAction=launch.Text;busy=true;main.Enabled=false;
  try{
   Progress(4,"Prüfe "+item.name+" …");
   launch.Text="Prüfe Version …";
   var installed=Catalogs.Available(root,item,false);
   var release=await Task.Run(()=>Catalogs.Available(root,item,live));
   launch.Text="Öffne …";
   if(!Catalogs.Matches(Catalogs.PathFor(root,release.asset),release.asset)){
    launch.Text="Lade Modul …";Progress(5,"Lade "+item.name+" "+release.version+" …");
   }
   string path;
   try{path=await Task.Run(()=>Catalogs.Package(root,item.repository,release.asset,n=>Post(5+n*90/100,"Download   "+n+" %")));}
   catch{
    if(!Catalogs.Matches(Catalogs.PathFor(root,installed.asset),installed.asset))throw;
    release=installed;path=Catalogs.PathFor(root,installed.asset);
   }
   if(!Catalogs.Matches(path,release.asset))throw new IOException("Projektdatei konnte nicht verifiziert werden.");
   if(Worker.VersionOf(path)<new Version(release.version))throw new IOException("Falsche Projektversion.");
   Catalogs.Save(Catalogs.ReleasePath(root,item),Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(release)));
   if(item.kind=="app"){
    Process.Start(new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
    initialAction="Öffnen";Report(item.name+" gestartet.");
   }else{
    var a=Assembly.LoadFile(Path.GetFullPath(path));
    var child=(Form)a.GetType("StarkinsProject.Entry",true).GetMethod("Create",Type.EmptyTypes).Invoke(null,null);
    child.TopLevel=false;child.FormBorderStyle=FormBorderStyle.None;child.Bounds=new Rectangle(0,0,1096,680);
    child.FormClosed+=delegate{
     project=null;
     if(!closing&&!IsDisposed){Text="Starkins Launcher";main.Visible=true;DrawPage();}
    };
    Controls.Add(child);project=child;main.Visible=false;Text="Starkins Launcher · "+item.name;
    child.Show();child.BringToFront();
   }
  }catch(Exception e){
   if(project!=null){project.Dispose();project=null;main.Visible=true;Text="Starkins Launcher";}
   Report("Öffnen fehlgeschlagen. "+e.GetBaseException().Message);status.AccessibleDescription=e.ToString();
  }finally{busy=false;main.Enabled=true;launch.Text=initialAction;if(progress!=null)progress.Visible=false;}
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(busy){e.Cancel=true;return;}
  closing=true;
  if(project!=null){project.Close();if(project!=null){closing=false;e.Cancel=true;return;}}
  base.OnFormClosing(e);
 }
 protected override void Dispose(bool disposing){
  if(disposing){if(logo!=null)logo.Dispose();if(cover!=null)cover.Dispose();}
  base.Dispose(disposing);
 }
}
}


