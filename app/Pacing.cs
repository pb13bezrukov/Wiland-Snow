using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

sealed partial class Snow {
 const int FrameMessage=0x8000+183;
 [DllImport("dwmapi.dll")] static extern int DwmFlush();
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int message,IntPtr w,IntPtr l);
 [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr device,int index);
 volatile bool stopping;
 volatile int divisor;
 int pending;
 double refresh,previousTime,filtered;
 float speed,size;
 Thread clock;
 void StartClock(){
  using(var display=Graphics.FromHwnd(IntPtr.Zero)){
   IntPtr device=display.GetHdc();
   refresh=GetDeviceCaps(device,116);
   display.ReleaseHdc(device);
  }
  if(refresh<24||refresh>500)refresh=60;
  speed=(float)opt.speed;size=(float)opt.size;
  Tick();
  IntPtr window=Handle;
  clock=new Thread(()=>Pump(window)){IsBackground=true,Name="Wiland display sync"};
  clock.Start();
 }
 void Pump(IntPtr window){
  // Only one frame can be queued, even during a blocking window operation.
  int cycles=0;
  while(!stopping){
   int skip=divisor;
   if(skip==0){Thread.Sleep(500);}
   else{
    long start=Stopwatch.GetTimestamp();
    int result=DwmFlush();
    double elapsed=(Stopwatch.GetTimestamp()-start)/(double)Stopwatch.Frequency;
    if(result!=0||elapsed<.18/refresh)
     Thread.Sleep(Math.Max(1,(int)Math.Round(1000*(1/refresh-elapsed))));
    if(++cycles<skip)continue;
   }
   cycles=0;
   if(!stopping&&Interlocked.Exchange(ref pending,1)==0&&!PostMessage(window,FrameMessage,IntPtr.Zero,IntPtr.Zero))
    Interlocked.Exchange(ref pending,0);
  }
 }
 protected override void WndProc(ref Message message){
  if(message.Msg!=FrameMessage){base.WndProc(ref message);return;}
  Interlocked.Exchange(ref pending,0);
  if(!stopping)Tick();
 }
 float Step(){
  int stride=Math.Max(1,(int)Math.Round(refresh/(opt.eco?30:60)));
  double period=stride/refresh;
  double current=watch.Elapsed.TotalSeconds;
  double elapsed=current-previousTime;
  previousTime=current;
  if(divisor!=stride||elapsed>.2)filtered=period;
  else filtered+=.12*(Math.Min(elapsed,period*2)-filtered);
  divisor=stride;
  return (float)Math.Min(.06,filtered);
 }
}

