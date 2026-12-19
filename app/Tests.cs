using System;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
class Tests{
 public static bool Failed;
 static void ConfigTests(string dir){
  string path=Path.Combine(dir,"invalid-test.json");
  File.WriteAllText(path,"{bad");
  if(Options.Load(path).snow!=2)throw new Exception("invalid settings");
  File.WriteAllText(path,@"{""snow"":999,""speed"":-3,""size"":55}");
  var opt=Options.Load(path);
  if(opt.snow!=3||opt.speed!=.55||opt.size!=1.5)throw new Exception("range");
  if(Client.DataDirectory(dir,false)!=Path.Combine(dir,"SnowData"))throw new Exception("data path");
 }
 class Probe:Form{
  protected override bool ShowWithoutActivation{get{return true;}}
 }
 public static void Windows(Client c,string dir){
  c.o.snow=1;c.o.speed=.55;c.o.size=.7;c.o.bottomSnow=false;c.o.plow=true;c.Changed();
  string log=Path.Combine(dir,"windows.txt");
  File.WriteAllText(log,"Light, small, slow; no seeded snow\n");
  var test=new Probe{Text="Wiland Snow",TopMost=true,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
   Left=80,Top=185,Width=580,Height=185};
  test.Show();c.layer.BringToFront();
  var timer=new Timer{Interval=1650};int stage=0;
  timer.Tick+=(sender,e)=>{
   try{
    int samples,painted;
    c.layer.MeasureEdge(test.Handle,out samples,out painted);
    string label=new[]{"normal","maximized","untitled","disabled","enabled","minimized","restored"}[stage];
    File.AppendAllText(log,string.Format("{0} visible={1} painted={2}\n",label,samples,painted));
    bool expect=stage!=3&&stage!=5;
    if(expect?(samples<10||painted<samples*.5):(samples!=0))Failed=true;
    switch(stage++){
     case 0:test.WindowState=FormWindowState.Maximized;break;
     case 1:test.WindowState=FormWindowState.Normal;test.Top=4;test.Text="";break;
     case 2:c.o.onWindows=false;c.Changed();break;
     case 3:c.o.onWindows=true;c.Changed();break;
     case 4:test.WindowState=FormWindowState.Minimized;break;
     case 5:test.WindowState=FormWindowState.Normal;test.Top=140;break;
     default:File.AppendAllText(log,Failed?"FAIL":"PASS");timer.Dispose();test.Dispose();c.ExitThread();break;
    }
   }catch(Exception err){Failed=true;File.AppendAllText(log,err.ToString());timer.Dispose();test.Dispose();c.ExitThread();}
  };timer.Start();
 }
 public static void Bench(Client c,string dir){
  c.o.snow=1;c.o.size=.7;c.o.speed=.55;c.o.bottomSnow=true;c.o.eco=true;
  var times=new System.Collections.Generic.List<double>();
  double last=0;
  string file=Path.Combine(dir,"frames.txt");
  File.WriteAllText(file,"");
  c.layer.Sample=ms=>{
   if(last>0)times.Add(ms-last);
   last=ms;
   if(ms<(c.o.eco?4800:9600))return;
   times.RemoveRange(0,Math.Min(10,times.Count));
   double sum=0;foreach(var n in times)sum+=n;
   times.Sort();
   if(times.Count>0)File.AppendAllText(file,string.Format("eco={0} fps={1:F1} median={2:F2} p95={3:F2} max={4:F2}\n",c.o.eco,times.Count*1000/sum,times[times.Count/2],times[(int)(.95*times.Count)],times[times.Count-1]));
   if(!c.o.eco){c.layer.Sample=null;c.layer.BeginInvoke((Action)c.ExitThread);}
   c.o.eco=false;times.Clear();
  };
 }
 public static void Run(Client c,string dir){
  Timer timer=new Timer{Interval=1400};
  int stage=0,previous=0;
  string log=Path.Combine(dir,"test.txt");File.WriteAllText(log,"start\n");
  timer.Tick+=(s,e)=>{
   try{
    Snow w=c.layer;
    var p=Process.GetCurrentProcess();
    File.AppendAllText(log,string.Format("{0} private={1} handles={2} {3}\n",stage,p.PrivateMemorySize64,p.HandleCount,w==null?"off":string.Format("{0}x{1} frames={2} banks={3} hits={4} plow={5}",w.W,w.H,w.Frames,w.Strips,w.Hits,w.Passes)));
    switch(stage++){
     case 0:
      ConfigTests(dir);File.AppendAllText(log,"Config OK\n");
      if(!w.IsShown)throw new Exception("invisible");if(w.Frames<8)throw new Exception("no animation");
      c.o.bottomSnow=true;c.o.snow=3;c.o.speed=1.7;c.Changed();c.Open();break;
     case 1:
      c.Snapshot(Path.Combine(dir,"menu.png"));c.Page();c.Snapshot(Path.Combine(dir,"options.png"));
      previous=w.SeedTest(c.PanelHandle);c.MoveTest();break;
     case 2:
      File.AppendAllText(log,"Move "+(w.Released-previous)+" settled "+w.Settled+"\n");
      if(w.Released<=previous)throw new Exception("movement");
      previous=w.SeedTest(c.PanelHandle);c.HidePanel();break;
     case 3:
      File.AppendAllText(log,"Close "+(w.Released-previous)+" settled "+w.Settled+"\n");
      if(w.Released<=previous||w.Settled==0)throw new Exception("close");
      if(w.Hits==0)throw new Exception("no impacts");
      c.Clear();c.Toggle();break;
     case 4:
      if(w!=null)throw new Exception("pause");
      c.Toggle();for(int i=0;i<8;i++){c.Toggle();c.Toggle();}
      c.o.eco=true;c.Changed();break;
     case 5:if(!w.IsShown||w.Frames<5||c.Failed)throw new Exception("resume or save");break;
     case 10:
      if(w.Passes<1)throw new Exception("no plow");
      c.Snooze();break;
     case 11:
      if(w!=null||!Options.Load(Path.Combine(dir,"settings.json")).enabled)throw new Exception("snooze persisted");
      c.Toggle();c.o.onWindows=false;c.o.bottomSnow=false;c.Changed();break;
     case 12:
      if(w==null||w.Strips!=0)throw new Exception("banks disabled");
      c.Reset();break;
     case 13:
      if(w==null||!w.IsShown||c.o.bottomSnow||c.o.snow!=2||c.Failed)throw new Exception("reset");
      File.AppendAllText(log,"Snooze, banks, reset OK\n");
      File.AppendAllText(log,"PASS");timer.Dispose();c.ExitThread();break;
    }
   }catch(Exception err){Failed=true;File.AppendAllText(log,err.ToString());timer.Dispose();c.ExitThread();}
  };timer.Start();
 }
}



sealed partial class Snow{
 internal void MeasureEdge(IntPtr id,out int samples,out int painted){
  samples=painted=0;
  foreach(var b in banks)if(b.id==id){
   for(int i=1;i<b.visible.Length-1;i++){
    if(!b.visible[i])continue;
    samples++;
    if(b.snow[i]>=1&&image.GetPixel(b.x+i*step,b.y-1).A>=100)painted++;
   }
  }
 }
}
