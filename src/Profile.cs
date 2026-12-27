using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using System.Threading.Tasks;
using System.Drawing.Drawing2D;
namespace StarkinsLauncher {
public class LocalUser {
 public string name {get;set;}
 public string id {get;set;} public bool participate {get;set;}
 public long last {get;set;}
}
internal sealed partial class MainWindow {
 const string Stats="https://starkins-dirttown-stats.lechon88.chatgpt.site";
 Panel overlay;

 Image logo;
 Label gateMessage;
 LocalUser user;
 bool checking,live;
 string identityFile {get{return Path.Combine(root,"launcher-user.json");}}
 static Image AssetImage(string name){using(var s=new MemoryStream(Catalogs.Resource(name)))using(var i=Image.FromStream(s))return new Bitmap(i);}
 static void Picture(Control p,Image i,int x,int y,int w,int h){p.Controls.Add(new PictureBox{Location=new Point(x,y),Size=new Size(w,h),Image=i,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Transparent});}
 internal static bool ValidName(string name){return !String.IsNullOrWhiteSpace(name)&&name.Length<=22&&!name.Any(c=>Char.IsControl(c)||Char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format);}
 void LoadIdentity(){
  try{user=Catalogs.Json.Deserialize<LocalUser>(File.ReadAllText(identityFile));if(!ValidName(user.name))user=null;else if(!System.Text.RegularExpressions.Regex.IsMatch(user.id??"","^[0-9a-f]{32}$"))user.id=null;}catch{user=null;}
 }
 async void CountUsage(){
  var u=user;
  if(!live||u==null||!u.participate||u.id==null||(u.last<=DateTime.UtcNow.Ticks&&DateTime.UtcNow.Ticks-u.last<TimeSpan.TicksPerDay))return;
  try{
   await Task.Run(()=>{
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    var req=(HttpWebRequest)WebRequest.Create(Stats+"/active");
    req.AllowAutoRedirect=false;req.Method="POST";req.Timeout=6000;req.ReadWriteTimeout=6000;req.ContentLength=0;req.Headers["X-Installation"]=u.id;
    using(var resp=(HttpWebResponse)req.GetResponse())using(var reader=new StreamReader(resp.GetResponseStream())){
     if(resp.StatusCode!=HttpStatusCode.OK||reader.ReadLine()!="OK")throw new IOException();
    }
   });
   if(user==u&&!IsDisposed){u.last=DateTime.UtcNow.Ticks;Catalogs.Save(identityFile,Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(u)));}
  }catch{}
 }
 bool Required {get{return new Version(catalog.launcher.version)>Catalogs.Current;}}
 void HideOverlay(){
  AcceptButton=null;gateMessage=null;
  if(overlay!=null){overlay.Dispose();overlay=null;}
  main.Visible=true;
 }
 Panel Cover(string title,string subtitle){
  HideOverlay();main.Visible=false;
  overlay=P(this,0,0,1096,680,Side);
  overlay.Paint+=delegate(object s,PaintEventArgs e){
   using(var b=new LinearGradientBrush(new Rectangle(0,0,1096,680),Color.FromArgb(48,28,76),Bg,36f))e.Graphics.FillRectangle(b,0,0,1096,680);
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var pen=new Pen(Color.FromArgb(40,181,137,255),1.2f))
    for(int j=0;j<20;j++)e.Graphics.DrawBezier(pen,-60,285+18*j,295,36+18*j,760,740-19*j,1180,394-18*j);
  };
  var panel=P(overlay,284,82,528,515,Card);
  Picture(panel,logo,224,28,80,80);
  var brand=L(panel,"STARKINS   /   LAUNCHER",28,117,472,21,13,Gold,true);brand.TextAlign=ContentAlignment.MiddleCenter;
  var header=L(panel,title,12,149,504,48,29,Ink,true);header.TextAlign=ContentAlignment.MiddleCenter;
  var description=L(panel,subtitle,34,200,460,53,15,Soft);description.TextAlign=ContentAlignment.MiddleCenter;
  gateMessage=L(panel,"",30,459,468,49,13,Warn);gateMessage.TextAlign=ContentAlignment.MiddleCenter;
  return panel;
 }
 void ShowName(){
  bool edit=user!=null;
  var panel=Cover(edit?"Dein Profil":"Willkommen bei Starkins","Wähle einen Anzeigenamen für diesen PC.\nDu brauchst weder Passwort noch E-Mail.");
  var frame=P(panel,48,262,432,47,Edge);
  var input=new TextBox{MaxLength=22,Font=Ft(19),BackColor=Edge,ForeColor=Ink,Location=new Point(13,10),Width=406,BorderStyle=BorderStyle.None,Text=edit?user.name:"",AccessibleName="Anzeigename"};
  frame.Controls.Add(input);
  var opt=new CheckBox{Location=new Point(49,318),Size=new Size(433,30),Text="Meine Installation freiwillig mitzählen",Font=Ft(15,true),Checked=edit&&user.participate,Cursor=Cursors.Hand};
  panel.Controls.Add(opt);
  L(panel,"Eine zufällige Kennung geht an die öffentliche 30-Tage-Statistik. Dein Name bleibt auf diesem PC.",48,348,433,46,13,Soft);
  var save=B(panel,edit?"Speichern":"Zu den Projekten",48,404,edit?289:432,44,Gold,Side,delegate{
   var name=input.Text.Trim();
   if(!ValidName(name)){gateMessage.Text="Bitte gib einen Namen mit 1 bis 22 Zeichen ein.";input.Focus();return;}
   var next=new LocalUser{name=name,participate=opt.Checked,id=(edit?user.id:null)??(opt.Checked?Guid.NewGuid().ToString("N"):null),last=edit?user.last:0};
   try{Catalogs.Save(identityFile,Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(next)));user=next;HideOverlay();DrawPage();CountUsage();}
   catch(Exception ex){if(gateMessage!=null)gateMessage.Text=ex.Message;}
  });
  if(edit)B(panel,"Abbrechen",346,404,134,44,Edge,Ink,delegate{HideOverlay();DrawPage();});
  AcceptButton=save;input.Select();input.SelectAll();
 }
 void RequireUpdate(string error){
  var panel=Cover("Update erforderlich","Launcher "+catalog.launcher.version+" ist verfügbar. Du nutzt "+Catalogs.Current+".\nAktualisiere den Launcher, um fortzufahren.");
  var install=B(panel,"Jetzt aktualisieren",48,282,432,49,Gold,Side,delegate{UpdateLauncher();});
  install.Enabled=catalog.launcher.asset!=null;
  B(panel,"Erneut prüfen",48,344,207,42,Edge,Ink,delegate{RefreshOnline();});
  B(panel,"Beenden",272,344,208,42,Edge,Ink,delegate{Close();});
  gateMessage.SetBounds(28,391,472,110);
  gateMessage.Text=error??(install.Enabled?"Nach der Prüfung des Downloads startet der Launcher neu.":"Download fehlt. Bitte erneut prüfen.");
  if(error==null&&install.Enabled)gateMessage.ForeColor=Soft;
  AcceptButton=install;
 }
 void Route(){
  if(Required){RequireUpdate(null);return;}
  if(user==null){ShowName();return;}
  HideOverlay();DrawPage();CountUsage();
 }
}
}