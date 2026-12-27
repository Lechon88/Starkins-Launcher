using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
[assembly: AssemblyTitle("Starkins Launcher")]
[assembly: AssemblyProduct("Starkins Launcher")]
[assembly: AssemblyCompany("Starkins")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace StarkinsLauncher {
internal sealed partial class MainWindow : Form {
 static Color Bg=Color.FromArgb(16,15,20), Side=Color.FromArgb(10,9,13), Card=Color.FromArgb(28,26,34),
   Edge=Color.FromArgb(55,49,66), Ink=Color.FromArgb(247,245,249), Soft=Color.FromArgb(165,158,177),
   Gold=Color.FromArgb(163,110,255), Teal=Color.FromArgb(181,150,255), Warn=Color.FromArgb(255,151,108);
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int on=1;try{DwmSetWindowAttribute(Handle,20,ref on,4);}catch{}}
 static Font Ft(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 static Panel P(Control parent,int x,int y,int w,int h,Color bg) {var p=new Panel{Location=new Point(x,y),Size=new Size(w,h),BackColor=bg};parent.Controls.Add(p);return p;}
 static Label L(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold=false) {var l=new Label{Text=text,UseMnemonic=false,Font=Ft(size,bold),ForeColor=color,BackColor=Color.Transparent,Location=new Point(x,y),Size=new Size(w,h),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};parent.Controls.Add(l);return l;}
 static Button B(Control parent,string text,int x,int y,int w,int h,Color bg,Color fg,EventHandler click){
  var b=new Button{Text=text,UseMnemonic=false,Location=new Point(x,y),Size=new Size(w,h),Font=Ft(15,true),ForeColor=fg,BackColor=bg,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(Math.Min(255,bg.R+18),Math.Min(255,bg.G+18),Math.Min(255,bg.B+18));b.Click+=click;parent.Controls.Add(b);return b;
 }
 async void UpdateLauncher(){
  if(busy||catalog.launcher.asset==null||new Version(catalog.launcher.version)<=Catalogs.Current)return;
  var a=catalog.launcher.asset;busy=true;Cover("Update wird installiert","Version "+catalog.launcher.version+" wird geladen und geprüft.");gateMessage.SetBounds(28,263,472,100);gateMessage.ForeColor=Gold;
  Progress(5,"Launcher-Update wird geladen ...");
  try{
   string p=await Task.Run(()=>Catalogs.Package(root,Catalogs.Repo,a,n=>Post(5+n*80/100,"Launcher-Update "+n+" %")));
   if(Catalogs.HashFile(p)!=a.sha256||Worker.VersionOf(p)<new Version(catalog.launcher.version))throw new IOException("Prüfsumme falsch.");
   Progress(100,"Update bereit. Der Launcher startet jetzt neu ...");
   Process.Start(new ProcessStartInfo(p,"--finish-update "+Process.GetCurrentProcess().Id+" "+a.sha256){UseShellExecute=true,WindowStyle=ProcessWindowStyle.Hidden});
   busy=false;Close();
  }catch(Exception e){busy=false;RequireUpdate(e.Message);}
 }
}
internal static class Program {
 [STAThread] static int Main(string[] args){

  if(args.Length==3&&args[0]=="--finish-update")return Worker.Finish(args[1],args[2]);
  try{if(Worker.Bootstrap())return 0;}catch(Exception ex){MessageBox.Show(ex.Message,"Starkins Launcher");return 1;}
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool created;using(var mutex=new Mutex(true,@"Local\Starkins.DirtTownLauncher",out created)){
   if(!created)return 0;
   try{Application.Run(new MainWindow());}catch(Exception ex){MessageBox.Show(ex.Message,"Starkins Launcher",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
  }
 return 0;
 }
}
}
