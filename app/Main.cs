using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Reflection;
[assembly:AssemblyTitle("Wiland Snow")]
[assembly:AssemblyProduct("Wiland Snow")]
[assembly:AssemblyVersion("6.2.2.0")]
class Options {
 public bool enabled=true,onWindows=true,bottomSnow=false,plow=true,figure=true,brush=true,eco=false,fullscreen=false;
 public int snow=2;
 public double size=1,speed=1;
 public static Options Load(string path){
  try{
   var o=new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(path));
   o.snow=Math.Max(1,Math.Min(3,o.snow));
   o.size=o.size<.9?.7:o.size>1.1?1.5:1;
   o.speed=o.speed<.9?.55:o.speed>1.1?1.7:1;
   return o;
  }catch{return new Options();}
 }
}
class Client:ApplicationContext {
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Icon blue,grey;
 readonly ContextMenuStrip quick=new ContextMenuStrip();
 readonly Control dispatch=new Control();
 readonly string file;
 readonly float dpi;
 public Options o;
 public Snow layer;
 PanelWindow panel;
 bool ended,locked;
 public bool Failed;
 readonly System.Windows.Forms.Timer signal=new System.Windows.Forms.Timer{Interval=300};
 readonly System.Windows.Forms.Timer save=new System.Windows.Forms.Timer{Interval=400};
 readonly System.Windows.Forms.Timer snooze=new System.Windows.Forms.Timer{Interval=900000};
 readonly ToolStripMenuItem toggle;
 public Client(string dir,EventWaitHandle open,EventWaitHandle close,bool test){
  file=Path.Combine(dir,"settings.json");
  if(test)Directory.CreateDirectory(dir);
  o=test?new Options():Options.Load(file);
  using(var g=Graphics.FromHwnd(IntPtr.Zero))dpi=g.DpiX/96f;
  IntPtr handle=dispatch.Handle;
  var assembly=Assembly.GetExecutingAssembly();
  blue=new Icon(assembly.GetManifestResourceStream("on.ico"));
  grey=new Icon(assembly.GetManifestResourceStream("off.ico"));
  tray.Icon=blue;
  quick.Items.Add("Открыть настройки",null,(s,e)=>Open());
  toggle=new ToolStripMenuItem("Пауза",null,(s,e)=>Toggle());quick.Items.Add(toggle);
  var delay=quick.Items.Add("Пауза на 15 минут",null,(s,e)=>{Snooze();});
  var clear=quick.Items.Add("Убрать сугробы",null,(s,e)=>Clear());
  quick.Items.Add(new ToolStripSeparator());
  quick.Items.Add("Выйти из Wiland Snow",null,(s,e)=>ExitThread());
  quick.Opening+=(s,e)=>{delay.Enabled=o.enabled;clear.Enabled=layer!=null&&(o.onWindows||o.bottomSnow);};
  tray.ContextMenuStrip=quick;
  tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Open();};
  tray.Visible=true;
  snooze.Tick+=(s,e)=>{snooze.Stop();o.enabled=true;Changed();};
  save.Tick+=(s,e)=>Save();
  signal.Tick+=(s,e)=>{if(close.WaitOne(0)){ExitThread();return;}if(open.WaitOne(0))Open();};
  signal.Start();
  SystemEvents.DisplaySettingsChanged+=Display;
  SystemEvents.SessionSwitch+=Session;
  SystemEvents.SessionEnding+=Ending;
  SystemEvents.PowerModeChanged+=Power;
  RefreshLayer();
 }
 void Display(object s,EventArgs e){Post(()=>{Drop();RefreshLayer();});}
 void Session(object s,SessionSwitchEventArgs e){
  if(e.Reason==SessionSwitchReason.SessionLock||e.Reason==SessionSwitchReason.SessionUnlock)
   Post(()=>{locked=e.Reason==SessionSwitchReason.SessionLock;RefreshLayer();});
 }
 bool suspended;
 void Power(object s,PowerModeChangedEventArgs e){
  if(e.Mode!=PowerModes.StatusChange)Post(()=>{suspended=e.Mode==PowerModes.Suspend;RefreshLayer();});
 }
 void Ending(object s,SessionEndingEventArgs e){Post(ExitThread);}
 void Post(Action action){
  try{if(!ended)dispatch.BeginInvoke((Action)(()=>{if(!ended)action();}));}catch(InvalidOperationException){}
 }
 public void Snooze(){snooze.Stop();snooze.Start();o.enabled=false;Changed();}
 public void Toggle(){snooze.Stop();o.enabled=!o.enabled;Changed();}
 public void Clear(){if(layer!=null)layer.ClearSnow();}
 public void Reset(){Drop();snooze.Stop();o=new Options();Clear();Changed();}
 public void Changed(){
  RefreshLayer();save.Stop();save.Start();
  if(panel!=null)panel.Sync();
 }
 void Save(){
  save.Stop();
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   var json=new JavaScriptSerializer();
   string data=json.Serialize(o);
   if(snooze.Enabled){
    var saved=json.Deserialize<Options>(data);
    saved.enabled=true;data=json.Serialize(saved);
   }
   File.WriteAllText(file+".new",data);
   if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);
   Failed=false;
  }catch{Failed=true;tray.Text="Wiland Snow • Не удалось сохранить настройки";}
 }
 void Drop(){if(layer!=null){var w=layer;layer=null;w.Dispose();}}
 void RefreshLayer(){
  if(!o.enabled||locked||suspended)Drop();
  else if(layer==null)layer=new Snow(o,dpi);
  toggle.Text=o.enabled?"Приостановить снег":"Включить снег";
  tray.Icon=o.enabled?blue:grey;
  tray.Text=o.enabled?"Wiland Snow • Настройки":"Wiland Snow • На паузе";
 }
 public void Open(){
  if(panel==null){
   panel=new PanelWindow(this,dpi);
   panel.FormClosed+=(s,e)=>panel=null;
   panel.Show();
  }
  panel.Activate();
 }
 public void HidePanel(){if(panel!=null)panel.Close();}
 public void MoveTest(){panel.Left-=185;panel.Top-=50;}
 public IntPtr PanelHandle{get{return panel.Handle;}}
 public void Page(){panel.ChangePage(true);}
 public void Snapshot(string path){
  using(var b=new Bitmap(panel.Width,panel.Height)){panel.DrawToBitmap(b,panel.ClientRectangle);b.Save(path,System.Drawing.Imaging.ImageFormat.Png);}
 }
 protected override void ExitThreadCore(){
  if(ended)return;
  ended=true;
  SystemEvents.DisplaySettingsChanged-=Display;SystemEvents.SessionSwitch-=Session;
  SystemEvents.SessionEnding-=Ending;SystemEvents.PowerModeChanged-=Power;
  if(snooze.Enabled){o.enabled=true;save.Start();}
  if(save.Enabled||Failed)Save();
  save.Dispose();snooze.Dispose();signal.Dispose();
  Drop();HidePanel();tray.Visible=false;tray.Dispose();quick.Dispose();
  blue.Dispose();grey.Dispose();dispatch.Dispose();
  base.ExitThreadCore();
 }
 public static string DataDirectory(string location,bool test){
  if(test)return Path.GetFullPath(Path.Combine(location,"..","SnowTest"));
  var legacy=Path.GetFullPath(Path.Combine(location,"..","SnowData"));
  if(string.Equals(Path.GetFileName(location),"Wiland",StringComparison.OrdinalIgnoreCase)
     &&File.Exists(Path.Combine(legacy,"settings.json")))return legacy;
  return Path.Combine(location,"SnowData");
 }
 [STAThread]static int Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool bench=Array.IndexOf(args,"--bench")>=0;
  bool windows=Array.IndexOf(args,"--windows-test")>=0;
  bool test=windows||bench||Array.IndexOf(args,"--test")>=0;
  bool exit=Array.IndexOf(args,"--exit")>=0;
  string dir=DataDirectory(Application.StartupPath,test);
  string key=@"Local\WilandSnow6"+(test?"Test":"");
  bool first;
  using(var mutex=new Mutex(true,key,out first))
  using(var open=new EventWaitHandle(false,EventResetMode.AutoReset,key+"Open"))
  using(var close=new EventWaitHandle(false,EventResetMode.AutoReset,key+"Exit")){
   if(!first){if(test)return 2;if(exit)close.Set();else if(Array.IndexOf(args,"--startup")<0)open.Set();return 0;}
   if(exit)return 0;
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   using(var c=new Client(dir,open,close,test)){
    try{
     if(windows)Tests.Windows(c,dir);else if(bench)Tests.Bench(c,dir);else if(test)Tests.Run(c,dir);
     if(Array.IndexOf(args,"--settings")>=0)c.Open();
     Application.Run(c);
     if(test&&Tests.Failed)return 1;
    }finally{c.ExitThread();}
   }
   mutex.ReleaseMutex();
  }
  return 0;
 }
}


