using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
namespace StarkinsLauncher {
class Smoke {
 static IEnumerable<Control> All(Control c){foreach(Control x in c.Controls)if(x.Visible){yield return x;foreach(var n in All(x))yield return n;}}
 static Button Find(Control f,string name){return All(f).OfType<Button>().FirstOrDefault(b=>b.Text.Contains(name));}
 static void Snap(Form f,string file){Application.DoEvents();using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(file+".png");}}
 static void Check(bool test,string msg){if(!test)throw new Exception(msg);}
 static void WaitFor(Form f,string label){
  for(int i=0;i<500;i++){Application.DoEvents();var b=Find(f,label);if(All(f).Any(c=>c.Text.Contains("fehlgeschlagen")))break;if(b!=null&&b.Enabled)return;Thread.Sleep(30);}
  throw new Exception(label+" missing: "+String.Join(" ",All(f).Select(c=>c.Text)));
 }
 static MainWindow Show(string root){
  var f=new MainWindow(root,false);f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-5000,-5000);f.ShowInTaskbar=false;f.Show();Application.DoEvents();return f;
 }
 [STAThread] static int Main(string[] args){try{
 Application.EnableVisualStyles();
 string temp=Path.Combine(Path.GetFullPath("."),"Starkins-"+Guid.NewGuid().ToString("N").Substring(0,8));
 var c=Catalogs.Initial(temp);var dt=c.projects.Single();var asset=dt.baseline.asset;
 var data=File.ReadAllBytes(args[0]);Check(asset.sha256==Catalogs.Hash(data),"hash");
 using(var f=Show(temp)){
   var input=All(f).OfType<TextBox>().Single();input.Text="Starkins";Find(f,"Zu den Projekten").PerformClick();
   Check(Find(f,"Statistik")==null && Find(f,"GitHub")==null,"removed links");
   string opened=null,copied=null;
   f.OpenInvite=url=>opened=url; f.CopyInvite=url=>copied=url;
   Find(f,"Discord öffnen").PerformClick();Find(f,"Link kopieren").PerformClick();
   Check(opened=="https://discord.gg/tTJYVGn5n3" && copied==opened,"invite");
   Find(f,"Projekte").PerformClick();Find(f,"Dashboard").PerformClick();
   Check(Find(f,"Updates prüfen")!=null && Find(f,"Discord öffnen")!=null,"dashboard");
   Check(Find(f,"Laden und öffnen")!=null,"download");Snap(f,"home");
 }
 Catalogs.Save(Catalogs.PathFor(temp,asset),data);
 using(var f=Show(temp)){
  Check(Find(f,"Starkins")!=null,"profile");
  for(int i=0;i<2;i++){
   WaitFor(f,"Öffnen");Find(f,"Öffnen").PerformClick();WaitFor(f,"Alle Projekte");
   Check(All(f).OfType<Form>().Count()==1,"embedded");
   var mod=All(f).OfType<Form>().Single();
   var worker=mod.GetType().Assembly.GetType("StarkinsLauncher.Worker");
   Check((string)worker.GetMethod("ApplicationPath",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null)==Catalogs.PathFor(temp,asset),"worker path");
   Snap(f,"module");Find(f,"Alle Projekte").PerformClick();WaitFor(f,"Öffnen");
  }
 }
 var extra=new Project{id="demo",name="Testprojekt",description="Test",kind="app",repository=dt.repository,baseline=dt.baseline};
 c.projects=new[]{dt,extra};c.revision++;
 Catalogs.Save(Path.Combine(temp,"projects.json"),Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(c)));
 using(var f=Show(temp)){Find(f,"Projekte").PerformClick();Find(f,"Testprojekt").PerformClick();Snap(f,"list");Find(f,"Dashboard").PerformClick();Check(All(f).OfType<Label>().Any(l=>l.Text=="Testprojekt"),"second entry");}
 extra.id=dt.id;
 try{Catalogs.Parse(Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(c)));throw new Exception("duplicate");}catch(InvalidDataException){}
 c.projects=new[]{dt};c.launcher=new LauncherRelease{version="2.1.1",asset=new Asset{file="next.exe",url=Catalogs.Raw(Catalogs.Repo)+"packages/2.1.1/next.exe",sha256=asset.sha256,bytes=asset.bytes}};
 Catalogs.Save(Path.Combine(temp,"projects.json"),Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(c)));
 using(var f=Show(temp)){Check(Find(f,"Jetzt aktualisieren")!=null&&Find(f,"Öffnen")==null,"mandatory gate");}
 Console.WriteLine("PASS dashboard, Discord open + copy targets, name, launcher gate, multi-project, nested Dirt Town, cached reload, worker path and navigation");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
}


