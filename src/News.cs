using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace StarkinsLauncher {
public sealed class Story {
 public string date,title,body;
 public bool pinned;
 public override string ToString(){return (pinned?"★  ":"")+title;}
}
internal sealed class NewsFeed {
 public int revision {get;set;}
 public Story[] news {get;set;}
 internal static NewsFeed Parse(byte[] data){
  if(data==null||data.Length>1048576)throw new InvalidDataException();
  var f=new JavaScriptSerializer().Deserialize<NewsFeed>(Encoding.UTF8.GetString(data).TrimStart('\ufeff'));
  if(f==null||f.revision<1||f.news==null||f.news.Length>40)throw new InvalidDataException();
  foreach(var n in f.news){
   DateTime dt;
   if(n==null||!DateTime.TryParseExact(n.date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out dt)
      ||String.IsNullOrWhiteSpace(n.title)||n.title.Length>85||String.IsNullOrWhiteSpace(n.body)||n.body.Length>650)throw new InvalidDataException();
  }
  f.news=f.news.OrderByDescending(n=>n.pinned).ThenByDescending(n=>n.date).ToArray();
  return f;
 }
}
internal static partial class Catalogs {
 internal const string Town="Lechon88/Starkins-DirtTown-Launcher";
 internal static byte[] LatestNews(){
  return Feeds(Town,"catalog.json").OrderByDescending(b=>{try{return NewsFeed.Parse(b).revision;}catch{return 0;}}).First();
 }
}
internal sealed partial class MainWindow {
 bool newsPage,loadingNews;
 string feedState="Gespeicherte Meldungen";
 NewsFeed feed=new NewsFeed{news=new Story[0]};
 int article;
 void ReadNewsCache(){
  foreach(var path in new[]{Path.Combine(Catalogs.Legacy,"catalog.json"),Path.Combine(root,"news.json")}){
   try{var n=NewsFeed.Parse(File.ReadAllBytes(path));if(n.revision>feed.revision)feed=n;}catch{}
  }
 }
 internal void SetFeed(byte[] data){
  var n=NewsFeed.Parse(data);
  if(n.revision<feed.revision)throw new IOException();
  feed=n;article=0;
  try{Catalogs.Save(Path.Combine(root,"news.json"),Encoding.UTF8.GetBytes(Catalogs.Json.Serialize(n)));}catch{}
 }
 async void RefreshNews(){
  if(!live||loadingNews)return;
  EnsureUI();loadingNews=true;feedState="Wird aktualisiert …";DrawPage();
  try{var data=await Task.Run(()=>Catalogs.LatestNews());if(IsDisposed)return;SetFeed(data);feedState="Aktuell";}
  catch{feedState=feed.revision==0?"Offline":"Offline · letzter Stand";}
  finally{loadingNews=false;}
  if(!IsDisposed&&newsPage&&main.Visible)DrawPage();
 }
 void DrawNews(){
  L(main,"Neuigkeiten",29,92,600,46,30,Ink,true);
  L(main,"Updates und Ankündigungen von Starkins",31,137,600,24,16,Soft);
  Round(B(main,"Aktualisieren",888,105,175,43,Edge,Ink,delegate{RefreshNews();})).Enabled=!loadingNews;
  L(main,feedState,642,107,223,39,14,Teal).TextAlign=ContentAlignment.MiddleRight;
  var story=Round(P(main,32,182,696,466,Card),16);
  P(story,0,0,696,4,Gold);
  var rail=Round(P(main,750,182,314,356,Card),16);
  L(rail,"Alle Beiträge",18,16,280,34,21,Ink,true);
  if(feed.news.Length==0){
   L(story,loadingNews?"Beiträge werden geladen …":"Noch keine Beiträge",26,35,632,60,24,Ink,true);
  }else{
   article=Math.Min(article,feed.news.Length-1);
   Story n=feed.news[article];
   L(story,(n.pinned?"ANGEPINNT     /     ":"")+DateTime.ParseExact(n.date,"yyyy-MM-dd",null).ToString("dd.MM.yyyy"),24,25,640,24,13,Teal,true);
   var title=L(story,n.title,22,57,646,73,25,Ink,true);title.TextAlign=ContentAlignment.TopLeft;
   var body=L(story,n.body,24,137,644,299,17,Ink);body.TextAlign=ContentAlignment.TopLeft;
   var full=Round(B(story,"Volltext",530,20,139,34,Edge,Ink,delegate{
    using(var box=new Form{Text=n.title,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(680,460),BackColor=Card,Padding=new Padding(24)})
    {box.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=(n.title+"\r\n\r\n"+n.body).Replace("\r\n","\n").Replace("\n","\r\n"),Dock=DockStyle.Fill,Font=Ft(17),BorderStyle=BorderStyle.None,ForeColor=Ink,BackColor=Card});box.ShowDialog(this);}
   }));
   full.Visible=TextRenderer.MeasureText(n.body,body.Font,new Size(body.Width,10000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height>body.Height-4;
   int start=article/4*4;
   for(int i=start;i<Math.Min(start+4,feed.news.Length);i++){
    int j=i;
    var row=Round(B(rail,feed.news[i].ToString(),15,62+(i-start)*57,284,50,i==article?Edge:Card,i==article?Teal:Soft,delegate{article=j;DrawPage();}));
    row.AutoEllipsis=true;row.TextAlign=ContentAlignment.MiddleLeft;row.Padding=new Padding(8,0,6,0);
   }
   Round(B(rail,"‹",16,303,46,36,Edge,Ink,delegate{article=start-4;DrawPage();})).Enabled=start>0;
   Round(B(rail,"›",252,303,46,36,Edge,Ink,delegate{article=start+4;DrawPage();})).Enabled=start+4<feed.news.Length;
   L(rail,(start/4+1)+" / "+((feed.news.Length+3)/4),66,303,182,36,14,Soft,true).TextAlign=ContentAlignment.MiddleCenter;
  }
  Round(B(main,"Starkins Discord",750,553,314,45,Edge,Ink,delegate{Open(Invite);}));
  AdminButton();
 }
 partial void AdminButton();
}
}
