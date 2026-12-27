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
  if(progress!=null){progress.Width=720*Math.Max(0,Math.Min(100,n))/100;progress.Visible=true;}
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
 void DrawPage(){
  while(main.Controls.Count>0)main.Controls[0].Dispose();
  if(cover!=null){cover.Dispose();cover=null;}
  var active=catalog.projects.FirstOrDefault(x=>x.id==selected)??catalog.projects[0];selected=active.id;
  var head=P(main,0,0,1096,79,Side);
  Picture(head,logo,24,11,52,55);
  L(head,"STARKINS",86,13,185,31,23,Ink,true);
  L(head,"LAUNCHER",88,43,188,21,12,Gold,true);
  B(head,"Projekte",286,13,114,52,Side,Ink,delegate{DrawPage();});
  P(head,286,75,114,4,Gold);
  B(head,"Statistik",412,13,115,52,Side,Soft,delegate{Open(Stats);});
  B(head,"GitHub",537,13,99,52,Side,Soft,delegate{Open("https://github.com/"+Catalogs.Repo);});
  var profile=B(head,user.name+"   ·   Profil",843,18,225,43,Card,Ink,delegate{ShowName();});profile.AutoEllipsis=true;
  L(main,"Meine Projekte",25,106,291,46,26,Ink,true);
  var list=P(main,28,173,274,344,Bg);list.AutoScroll=true;
  int row=0;
  foreach(var p in catalog.projects){
   var item=p;
   bool chosen=p==active;
   var b=B(list,p.name,0,row*66,252,56,chosen?Color.FromArgb(52,37,77):Card,chosen?Ink:Soft,delegate{selected=item.id;DrawPage();});
   b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(17,0,0,0);b.Font=Ft(17,true);b.AutoEllipsis=true;
   if(chosen){P(b,0,0,4,56,Gold);}
   row++;
  }
  list.ScrollControlIntoView(list.Controls[catalog.projects.ToList().IndexOf(active)]);
  L(main,"Launcher "+Catalogs.Current,27,538,251,26,15,Ink,true);
  L(main,connection=="Offline"?"Offline · Lokale Projektliste":"Projektliste aktuell",27,566,260,25,14,connection=="Offline"?Warn:Soft);
  B(main,"Updates prüfen",28,602,249,43,Edge,Ink,delegate{RefreshOnline();});
  var card=P(main,318,109,750,536,Card);
  var art=P(card,0,0,750,316,Side);
  if(Catalogs.Resource("art-"+active.id)!=null)cover=AssetImage("art-"+active.id);
  art.Paint+=delegate(object sender,PaintEventArgs e){
   var g=e.Graphics;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   if(cover!=null){
    var bmp=(Bitmap)cover;
    int w=(int)(art.Height*(double)bmp.Width/bmp.Height);
    using(var brush=new LinearGradientBrush(new Rectangle(0,0,art.Width,art.Height),bmp.GetPixel(1,1),bmp.GetPixel(1,bmp.Height-1),90f))g.FillRectangle(brush,art.ClientRectangle);
    g.DrawImage(bmp,new Rectangle((art.Width-w)/2,0,w,art.Height),2,2,bmp.Width-4,bmp.Height-4,GraphicsUnit.Pixel);
   }else{
    using(var brush=new LinearGradientBrush(art.ClientRectangle,Color.FromArgb(78,47,131),Side,45f))g.FillRectangle(brush,art.ClientRectangle);
    g.DrawImage(logo,327,110,96,96);
   }
  };
  P(card,0,316,750,3,Gold);
  L(card,active.name,22,332,477,47,32,Ink,true);
  var info=B(card,"Projekt auf GitHub",551,338,178,38,Card,Teal,delegate{Open("https://github.com/"+active.repository);});info.Font=Ft(14,true);
  var desc=L(card,active.description,24,385,692,59,16,Soft);desc.TextAlign=ContentAlignment.TopLeft;
  P(card,24,452,702,1,Edge);
  var release=Catalogs.Available(root,active,false);
  bool cached=Catalogs.Matches(Catalogs.PathFor(root,release.asset),release.asset);
  status=L(card,cached?"Version "+release.version+" verfügbar auf diesem PC":"Erster Start   ·   "+(release.asset.bytes/1048576d).ToString("0.0")+" MB Download",23,462,475,63,14,Soft);
  launch=B(card,cached?"Öffnen":"Laden und öffnen",510,471,216,46,Gold,Side,delegate{StartProject(active);});
  progress=P(card,0,532,0,4,Gold);progress.Visible=false;
 }
 async void StartProject(Project item){
  if(busy||Required||project!=null)return;
  EnsureUI();
  busy=true;main.Enabled=false;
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
    Report(item.name+" gestartet.");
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
  }finally{busy=false;main.Enabled=true;launch.Text="Öffnen";if(progress!=null)progress.Visible=false;}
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


