using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;

sealed partial class Snow: Form {
 [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr w,IntPtr dc,ref Point p,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,int[] info,int usage,out IntPtr pixels,IntPtr file,int offset);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll")] static extern bool EnumWindows(Visit cb,IntPtr p);
 delegate bool Visit(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w,int i);
 [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr w);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w,out Rectangle r);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w,int a,out Rectangle r,int size);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w,int a,out int r,int size);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,System.Text.StringBuilder name,int n);
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80800A0;return p;}}
 protected override void OnPaintBackground(PaintEventArgs e){}
 readonly Options opt;
 readonly Random random=new Random();
 readonly Stopwatch watch=Stopwatch.StartNew();

 readonly Visit visit;
 readonly Rectangle bounds;
 readonly float scale;
 IntPtr dc,dib,old;
 Bitmap image;
 Graphics g;
 float now,nextScan,nextPlow=7,truck,age;
 int ground;
 bool hidden;
 public bool IsShown{get{return IsWindowVisible(Handle);}}
 public Action<double> Sample;
 public int Frames,Hits,Passes;
 public int Strips{get{return banks.Count;}}
 public readonly int W,H;
 public Snow(Options settings,float dpi){
  opt=settings; scale=dpi;visit=Inspect;
  bounds=Screen.PrimaryScreen.Bounds;W=bounds.Width;H=bounds.Height;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Bounds=bounds;

  for(int i=0;i<flakes.Length;i++)Reset(ref flakes[i],true);
  StartClock();
 }
 void Allocate(){
  IntPtr pixels;
  dc=CreateCompatibleDC(IntPtr.Zero);
  int[] info=new int[10];info[0]=40;info[1]=W;info[2]=-H;info[3]=0x200001;
  dib=CreateDIBSection(dc,info,0,out pixels,IntPtr.Zero,0);
  if(dib==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
  old=SelectObject(dc,dib);
  image=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,pixels);
  g=Graphics.FromImage(image);g.SmoothingMode=SmoothingMode.AntiAlias;
 }
 void Release(){
  if(g!=null){g.Dispose();g=null;}
  if(image!=null){image.Dispose();image=null;}
  if(dc!=IntPtr.Zero){SelectObject(dc,old);DeleteObject(dib);DeleteDC(dc);dc=IntPtr.Zero;}
 }
 protected override void Dispose(bool disposing){
  if(disposing){stopping=true;mist.Dispose();Release();}
  base.Dispose(disposing);
 }
 struct Flake{public float x,y,v,r,phase,drift,visibility;public bool front;}
 int active;
 readonly Flake[] flakes=new Flake[1600];
 float Rand(){return (float)random.NextDouble();}
 void Reset(ref Flake f,bool initial){
  float z=Rand();z*=z;
  f.x=Rand()*W;f.y=initial?Rand()*H:-10-Rand()*20;f.front=Rand()<.42;
  f.v=(38+68*z+Rand()*15)*scale;f.r=(1+z*2.9f)*scale;f.phase=Rand()*6.28f;f.drift=0;
 }
 class Bank{
  public IntPtr id;public int x,y,right;
  public PointF[] mesh; public float[] snow,texture;public float settleAfter;public bool[] visible;public bool seen;
 }
 struct Edge{public IntPtr id;public int x,y,right,bottom;}
 readonly List<Edge> edges=new List<Edge>(40);
 readonly List<Bank> banks=new List<Bank>(40);
 Bank plow,man;
 const int step=6;
 readonly System.Text.StringBuilder name=new System.Text.StringBuilder(100);
 bool Desktop(IntPtr w){
  GetClassName(w,name,100);string n=name.ToString();
  return n=="Progman"||n=="WorkerW"||n.StartsWith("Shell_")||n=="Windows.UI.Core.CoreWindow"&&GetWindowTextLength(w)==0;
 }
 bool Inspect(IntPtr w,IntPtr l){
  if(w==Handle||!IsWindowVisible(w)||IsIconic(w)||(GetWindowLong(w,-20)&0x80000A0)!=0)return true;
  if(GetWindowTextLength(w)==0&&(GetWindowLong(w,-16)&0x00C00000)!=0x00C00000)return true;
  Rectangle r;int hiddenFlag;
  // DWM returns a RECT: Width and Height hold the right and bottom coordinates.
  if(DwmGetWindowAttribute(w,9,out r,16)!=0&&!GetWindowRect(w,out r))return true;
  if(r.Width-r.X<170||r.Height-r.Y<90||r.Width<=0||r.X>=W||r.Height<=0||r.Y>=H)return true;
  if(DwmGetWindowAttribute(w,14,out hiddenFlag,4)!=0||hiddenFlag!=0||Desktop(w))return true;
  edges.Add(new Edge{id=w,x=Math.Max(0,r.X),y=r.Y,right=Math.Min(W,r.Width),bottom=r.Height});
  return edges.Count<40;
 }
 bool Full(){
  IntPtr w=GetForegroundWindow();Rectangle r;
  return opt.fullscreen&&w!=IntPtr.Zero&&w!=GetShellWindow()&&!Desktop(w)&&GetWindowRect(w,out r)
   &&r.X==0&&r.Y==0&&r.Width==W&&r.Height==H;
 }
 void Add(Edge edge,int index){
  if(edge.y< -16*scale||edge.y>ground||edge.right-edge.x<20)return;
  // A maximized window has no visible pixels above its frame.
  // Reserve only a thin rim inside the top edge, clear of title-bar text.
  if(index>=0)edge.y=Math.Max(edge.y,(int)Math.Ceiling(6*scale));
  Bank b=null;
  foreach(var v in banks)if(v.id==edge.id){b=v;break;}
  if(b==null){b=new Bank{id=edge.id};banks.Add(b);}
  if(b.x!=edge.x||b.y!=edge.y||b.right!=edge.right){
   int n=(edge.right-edge.x)/step+1;
   if(b.snow!=null){
    float dx=edge.x-b.x,dy=edge.y-b.y;
    float distance=(float)Math.Sqrt(dx*dx+dy*dy);
    if(distance>0||n<b.snow.Length){
     Shake(b,dx,dy,distance,n);
     b.settleAfter=now+.2f;
     if(plow==b)plow=null;
    }
   }
   b.x=edge.x;b.y=edge.y;b.right=edge.right;
   if(b.snow==null||n!=b.snow.Length){
    int previous=b.snow==null?0:b.snow.Length;
    b.mesh=new PointF[n+3];Array.Resize(ref b.snow,n);
    Array.Resize(ref b.texture,n);
    for(int k=previous;k<n;k++)
     b.texture[k]=(float)(1+.19*Math.Sin(.28*k)+.11*Math.Cos(.74*k)+.12*Rand());
    Array.Resize(ref b.visible,n);
   }
  }
  b.seen=true;
  for(int i=0;i<b.visible.Length;i++)b.visible[i]=true;
  for(int j=0;j<index;j++){
   Edge e=edges[j];
   if(e.y>b.y||e.bottom<=b.y)continue;
   int end=Math.Min(b.visible.Length,(e.right-b.x+step-1)/step);
   for(int k=Math.Max(0,(e.x-b.x)/step);k<end;k++)b.visible[k]=false;
  }
 }
 void Scan(){
  ground=Screen.PrimaryScreen.WorkingArea.Bottom;
  foreach(var b in banks)b.seen=false;
  edges.Clear();
  if(opt.onWindows){
   EnumWindows(visit,IntPtr.Zero);
   for(int i=0;i<edges.Count;i++)Add(edges[i],i);
  }
  if(opt.bottomSnow)Add(new Edge{right=W,y=ground},-1);
  for(int j=banks.Count-1;j>=0;j--){
   var b=banks[j];if(b.seen)continue;
   if(plow==b)plow=null;
   if(opt.onWindows&&b.id!=IntPtr.Zero)Shake(b,0,0,0,0);
   if(man==b)man=null;
   banks.RemoveAt(j);
  }
 }
 Point pointer;
 public void ClearSnow(){
  foreach(var b in banks){Array.Clear(b.snow,0,b.snow.Length);b.settleAfter=now+3;}
  count=0;man=plow=null;nextPlow=now+8;
 }
 bool Land(Flake f,float oldY,float r){
  foreach(var b in banks){
   if((f.front&&b.id!=IntPtr.Zero)||f.x<b.x||f.x>=b.right||oldY>b.y||f.y+r<b.y-32*scale)continue;
   int i=(int)(f.x-b.x)/step;
   if(!b.visible[i]||f.y+r<b.y-b.snow[i]||oldY>b.y-b.snow[i]+3)continue;
   float cap=DepthLimit(b);
   if(b.snow[i]>=cap&&Rand()<.12f)Scatter(b,i,0);
   for(int k=Math.Max(0,i-2);k<=Math.Min(i+2,b.snow.Length-1);k++)
    b.snow[k]=Math.Min(cap,b.snow[k]+r*(3-Math.Abs(k-i))*.22f);
   Hits++;return true;
  }
  return false;
 }
 float DepthLimit(Bank b){
  return b.id==IntPtr.Zero?26*scale:Math.Min(15*scale,b.y-1);
 }
 // Fine powder builds between visible impacts, even with small slow flakes.
 void Settle(Bank b,float dt){
  if(b.id==IntPtr.Zero||now<b.settleAfter)return;
  float cap=DepthLimit(b);
  float level=(2.7f+.55f*opt.snow)*scale;
  float rate=dt*scale*(2.1f+.45f*opt.snow);
  for(int i=0;i<b.visible.Length;i++){
   if(!b.visible[i])continue;
   float target=Math.Min(cap,level*b.texture[i]);
   if(b.snow[i]<target)b.snow[i]=Math.Min(target,b.snow[i]+rate*b.texture[i]);
  }
 }
 int plowIndex;
 void DrawBank(Bank b){
  int i=0;
  while(i<b.snow.Length){
   if(!b.visible[i]||b.snow[i]<.25f){i++;continue;}
   int start=i;
   while(i<b.snow.Length&&b.visible[i]&&b.snow[i]>=.25f)i++;
   int n=0,x=b.x+start*step;
   b.mesh[n++]=new PointF(x,b.y);
   for(int k=start;k<i;k++){
    float a=b.snow[k],left=k==start?a:b.snow[k-1],right=k==i-1?a:b.snow[k+1];
    b.mesh[n++]=new PointF(b.x+k*step,b.y-(left+2*a+right)*.25f);
   }
   int end=Math.Min(b.right,b.x+i*step);
   b.mesh[n++]=new PointF(end,b.y-b.snow[i-1]);
   b.mesh[n++]=new PointF(end,b.y);
   if(i-start>4){
    for(int k=n;k<b.mesh.Length;k++)b.mesh[k]=b.mesh[0];
    g.FillPolygon(Brushes.AliceBlue,b.mesh);
   }else{
    for(int k=start;k<i;k++)g.FillRectangle(Brushes.AliceBlue,b.x+k*step,b.y-b.snow[k],Math.Min(step,b.right-b.x-k*step),b.snow[k]);
   }
  }
 }
 void Banks(float dt){
  Point p=opt.brush?Cursor.Position:pointer;
  foreach(var b in banks){
   Settle(b,dt);
   if(p!=pointer&&Math.Abs(p.Y-b.y)<30*scale&&p.X>=b.x&&p.X<b.right){
    int j=(p.X-b.x)/step;
    for(int k=Math.Max(0,j-5);k<=Math.Min(j+5,b.snow.Length-1);k++)
     if(b.visible[k]&&p.Y>b.y-b.snow[k]-12*scale&&p.Y<b.y+10*scale)Scatter(b,k,Math.Sign(p.X-pointer.X)*100);
   }
   DrawBank(b);
   if(b.y>25*scale&&opt.plow&&plow==null&&now>=nextPlow&&b.right-b.x>240)
    for(int i=0;i<b.snow.Length;i++)if(b.visible[i]&&b.snow[i]>2){
     plow=b;truck=b.x;plowIndex=0;Passes++;break;
    }
  }
  pointer=p;
  if(plow!=null){
   truck+=dt*137*scale;
   if(!opt.plow||truck+17*scale>=plow.right){plow=null;nextPlow=now+14+Rand()*10;}
   else{
    int i=(int)(truck+15*scale-plow.x)/step;
    while(plowIndex<=i){
     if(plow.visible[plowIndex])Scatter(plow,plowIndex,110*scale);
     plowIndex++;
    }
    if(plow.visible[i]){
     var state=g.Save();g.TranslateTransform(truck,plow.y);g.ScaleTransform(scale,scale);
     g.FillRectangle(Brushes.Orange,-13,-13,23,10);g.FillRectangle(Brushes.Gold,-10,-20,12,10);
     g.FillRectangle(Brushes.DarkSlateGray,-8,-18,8,6);g.FillRectangle(Brushes.OrangeRed,-7,-23,5,3);
     g.FillRectangle(Brushes.Orange,10,-10,6,9);
     for(int n=-8;n<=5;n+=13){g.FillEllipse(Brushes.MidnightBlue,n-4,-8,8,8);g.FillEllipse(Brushes.LightGray,n-2,-6,4,4);}
     g.Restore(state);
    }
   }
  }
  Figure();
 }
 void Tick(){
  float dt=Step();now+=dt;
  if(now>=nextScan){
   if(Full()){
    if(!hidden){Hide();Release();hidden=true;}
    divisor=0;nextScan=now;return;
   }
   nextScan=now+(opt.onWindows?(Control.MouseButtons==MouseButtons.Left?0f:.065f):.45f);
   Scan();
  }
  if(dc==IntPtr.Zero)Allocate();
  float blendRate=1-(float)Math.Exp(-dt*5);
  speed+=((float)opt.speed-speed)*blendRate;
  size+=((float)opt.size-size)*blendRate;
  g.Clear(Color.Transparent);
  float wind=(float)Math.Sin(now*.4)*19+6;
  int n=(int)(Math.Min(1.9,Math.Max(.6,W*(double)H/scale/scale/1800000))*(opt.snow==1?145:opt.snow==2?355:735));
  float inertia=1-(float)Math.Exp(-dt*2.7);
  int limit=Math.Max(n,active);
  active=n;
  for(int i=0;i<limit;i++){
   Flake f=flakes[i];
   float fade=dt*(1.15f+.15f*f.phase);
   f.visibility=Frames==0?1:i<n?Math.Min(1,f.visibility+fade):Math.Max(0,f.visibility-fade);
   if(f.visibility<=0){flakes[i]=f;continue;}
   active=Math.Max(active,i+1);
   float y=f.y,r=f.r*size*f.visibility*f.visibility*(3-2*f.visibility);
   float sway=(float)Math.Sin(now*(.65f+.08f*f.phase)+f.phase);
   float gust=(float)Math.Sin(now*1.35+f.y/H*4+f.phase);
   float target=(wind*.77f+12*sway+6*gust)*scale;
   f.drift+=(target-f.drift)*inertia;
   f.x+=dt*f.drift;
   f.y+=dt*f.v*speed*(1+.045f*gust);
   if(f.x>W+r)f.x=-r;if(f.x< -r)f.x=W+r;
   if(f.y>H+r||(r>.25f&&Land(f,y,r)))Reset(ref f,false);
   else if(r>.1f)g.FillEllipse(f.front?Brushes.White:mist,f.x-r,f.y-r,r*2,r*2);
   flakes[i]=f;
  }
  Banks(dt);
  Fall(dt,wind);
  g.Flush();
  int blend=0x1ff0000;Point zero=Point.Empty,pos=bounds.Location;Size extent=bounds.Size;
  if(UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref extent,dc,ref zero,0,ref blend,2)){
   if(Sample!=null)Sample(watch.Elapsed.TotalMilliseconds);
   Frames++;if(!Visible){Show();hidden=false;}
  }
 }
}

