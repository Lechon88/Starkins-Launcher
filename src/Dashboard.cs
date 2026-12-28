using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace StarkinsLauncher {
internal sealed partial class MainWindow {
 const string Invite="https://discord.gg/tTJYVGn5n3";
 bool library;
 internal Action<string> OpenInvite=uri=>Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});
 internal Action<string> CopyInvite=uri=>Clipboard.SetText(uri);

 static T Round<T>(T c,int r=10) where T:Control {
  int d=2*r,w=c.Width,h=c.Height;
  using(var path=new GraphicsPath()){
   path.AddArc(0,0,d,d,180,90);path.AddArc(w-d,0,d,d,270,90);
   path.AddArc(w-d,h-d,d,d,0,90);path.AddArc(0,h-d,d,d,90,90);
   path.CloseFigure();c.Region=new Region(path);
  }
  return c;
 }
 void Navigate(bool projects){
  if(!newsPage&&library==projects)return;newsPage=false;
  library=projects;DrawPage();
 }
 void DrawPage(){
  main.SuspendLayout();
  try{
   while(main.Controls.Count>0)main.Controls[0].Dispose();
   if(cover!=null){cover.Dispose();cover=null;}
   var active=catalog.projects.FirstOrDefault(x=>x.id==selected)??catalog.projects[0];
   selected=active.id;
   var head=P(main,0,0,1096,75,Side);
   Picture(head,logo,26,12,48,50);
   L(head,"STARKINS",82,11,166,30,22,Ink,true);
   L(head,"LAUNCHER",84,40,166,19,12,Teal,true);
   B(head,"Dashboard",264,10,125,54,Side,library||newsPage?Soft:Ink,delegate{Navigate(false);});
   B(head,"Projekte",409,10,104,54,Side,library&&!newsPage?Ink:Soft,delegate{Navigate(true);});
   B(head,"News",526,10,89,54,Side,newsPage?Ink:Soft,delegate{if(!newsPage){newsPage=true;DrawPage();RefreshNews();}});
   P(head,newsPage?538:library?418:276,71,newsPage?66:library?86:101,3,Gold);
   var profile=Round(B(head,user.name+"   ·   Profil",842,17,222,41,Card,Ink,delegate{ShowName();}));
   profile.AutoEllipsis=true;profile.AccessibleName="Profil bearbeiten";
   P(main,0,75,1096,1,Card);
   if(newsPage){DrawNews();return;}
   L(main,library?"Meine Projekte":"Hallo, "+user.name+"!",29,92,1028,46,30,Ink,true);
   L(main,library?"Wähle ein Projekt aus der Liste aus.":"Willkommen zurück im Starkins Launcher.",31,137,1030,24,16,Soft);
   DrawProject(active);
   if(library)DrawList(active);
   else DrawCommunity();
   DrawUpdates();
  }finally{main.ResumeLayout(true);}
 }
 void DrawProject(Project active){
  var card=Round(P(main,32,182,648,466,Card),16);
  var art=P(card,0,0,648,263,Side);
  if(Catalogs.Resource("art-"+active.id)!=null)cover=AssetImage("art-"+active.id);
  art.Paint+=delegate(object sender,PaintEventArgs e){
   var g=e.Graphics;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   if(cover!=null){
    var bmp=(Bitmap)cover;
    int w=(int)(art.Height*(double)bmp.Width/bmp.Height);
    using(var brush=new LinearGradientBrush(art.ClientRectangle,bmp.GetPixel(1,1),bmp.GetPixel(1,bmp.Height-1),90f))g.FillRectangle(brush,art.ClientRectangle);
    var state=g.Save();
    g.SetClip(new Rectangle((art.Width-w)/2+2,0,w-4,art.Height),CombineMode.Intersect);
    g.DrawImage(bmp,new Rectangle((art.Width-w)/2,0,w,art.Height),2,2,bmp.Width-4,bmp.Height-4,GraphicsUnit.Pixel);
    g.Restore(state);
   }else{
    using(var brush=new LinearGradientBrush(art.ClientRectangle,Color.FromArgb(78,47,131),Side,45f))g.FillRectangle(brush,art.ClientRectangle);
    g.DrawImage(logo,(art.Width-96)/2,(art.Height-96)/2,96,96);
   }
  };
  P(card,0,263,648,3,Gold);
  L(card,active.name,22,278,598,42,29,Ink,true);
  var desc=L(card,active.description,23,324,602,51,16,Soft);desc.TextAlign=ContentAlignment.TopLeft;
  P(card,24,379,600,1,Edge);
  var release=Catalogs.Available(root,active,false);
  bool cached=Catalogs.Matches(Catalogs.PathFor(root,release.asset),release.asset);
  status=L(card,cached?"Version "+release.version+"   ·   Installiert":"Version "+release.version+"   ·   "+(release.asset.bytes/1048576d).ToString("0.0")+" MB Download",22,387,387,65,14,Soft);
  launch=Round(B(card,cached?"Öffnen":"Laden und öffnen",422,397,202,46,Gold,Side,delegate{StartProject(active);}));
  progress=P(card,0,462,0,4,Gold);progress.Visible=false;
 }
 void DrawList(Project active){
  var box=Round(P(main,702,182,362,269,Card),16);
  L(box,"Projektliste",20,14,312,34,21,Ink,true);
  var list=P(box,18,59,326,192,Card);list.AutoScroll=true;
  int row=0;
  foreach(var p in catalog.projects){
   var item=p;
   bool chosen=p==active;
   var b=Round(B(list,p.name,0,row*56,303,48,chosen?Color.FromArgb(65,44,96):Edge,Ink,delegate{selected=item.id;DrawPage();}));
   b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(13,0,0,0);b.Font=Ft(16,true);b.AutoEllipsis=true;
   if(chosen)P(b,0,0,5,48,Gold);
   row++;
  }
  list.ScrollControlIntoView(list.Controls[catalog.projects.ToList().IndexOf(active)]);
 }
 void DrawCommunity(){
  var box=Round(P(main,702,182,362,269,Color.FromArgb(42,33,73)),16);
  box.Paint+=delegate(object sender,PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var fill=new LinearGradientBrush(box.ClientRectangle,Color.FromArgb(48,34,85),Color.FromArgb(65,65,167),25f))g.FillRectangle(fill,box.ClientRectangle);
   using(var pen=new Pen(Color.FromArgb(58,176,154,255),1.2f))
    for(int j=0;j<14;j++)g.DrawBezier(pen,160+j*7,-12,230+j*6,97,320+j*7,-24,373,129-j*7);
   // Two overlapping chat bubbles.
   using(var back=new SolidBrush(Color.FromArgb(175,153,255))){
    g.FillEllipse(back,292,34,44,35);
    g.FillPolygon(back,new[]{new Point(315,64),new Point(332,74),new Point(328,56)});
   }
   g.FillEllipse(Brushes.White,272,20,51,40);
   g.FillPolygon(Brushes.White,new[]{new Point(280,48),new Point(276,65),new Point(294,55)});
   using(var dots=new SolidBrush(Color.FromArgb(69,54,148)))
    for(int i=0;i<3;i++)g.FillEllipse(dots,285+10*i,37,6,6);
  };
  L(box,"COMMUNITY",21,21,170,22,12,Color.FromArgb(207,196,255),true);
  L(box,"Starkins Discord",19,48,248,39,26,Ink,true);
  L(box,"Zeig uns deine Projekte, hol dir Hilfe oder schlag eine neue Mod vor.",20,96,319,58,16,Color.FromArgb(230,225,250));
  var note=L(box,Invite.Substring("https://".Length),21,157,320,29,14,Color.FromArgb(211,202,253));
  Round(B(box,"Discord öffnen",22,201,164,45,Ink,Color.FromArgb(45,34,89),delegate{
   try{OpenInvite(Invite);note.Text=Invite;}catch{note.Text="Öffnen fehlgeschlagen. Link kopieren.";}
  }));
  Round(B(box,"Link kopieren",196,201,144,45,Color.FromArgb(84,71,157),Ink,delegate{
   try{CopyInvite(Invite);note.Text="Einladungslink kopiert";}catch{note.Text=Invite;}
  }));
 }
 void DrawUpdates(){
  var box=Round(P(main,702,471,362,177,Card),16);
  L(box,"Launcher",20,17,190,34,22,Ink,true);
  var version=Round(P(box,256,19,84,31,Edge));
  L(version,"v"+Catalogs.Current,0,0,84,31,14,Teal,true).TextAlign=ContentAlignment.MiddleCenter;
  bool offline=connection=="Offline";
  Round(P(box,23,70,10,10,offline?Warn:Color.FromArgb(99,224,171)),5);
  L(box,offline?"Offline · Lokale Projektliste":"Launcher und Projektliste aktuell",40,60,302,29,15,Soft);
  Round(B(box,"Updates prüfen",22,110,318,45,Edge,Ink,delegate{RefreshOnline();}));
 }
}
}

