using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed partial class Snow {
 readonly Brush mist=new SolidBrush(Color.FromArgb(188,220,239,255));
 struct Puff {
  public float x,y,vx,vy,r,phase;
  public IntPtr source;
 }
 readonly Puff[] spray=new Puff[1100];
 int count;
 public int Released,Settled;
 public int SeedTest(IntPtr id){
  Scan();
  foreach(var b in banks)if(b.id==id){
   for(int i=0;i<b.snow.Length;i++)b.snow[i]=8;
   return Released;
  }
  throw new Exception("Test window missing");
 }
 float rebuildAt,manX;
 void Emit(float x,float y,float vx,float vy,float radius,IntPtr source){
  if(count==spray.Length)return;
  spray[count++]=new Puff{x=x,y=y,vx=vx,vy=vy,r=radius,phase=Rand()*6.28f,source=source};
  Released++;
 }
 void Scatter(Bank b,int i,float dx){
  Spill(b,i,1,dx,0);
 }
 void Spill(Bank b,int i,float share,float dx,float dy){
  if(!b.visible[i])return;
  float depth=b.snow[i],mass=depth*share;
  b.snow[i]-=mass;
  if(mass<.08f)return;
  float x=b.x+i*step,y=b.y-depth;
  int chunks=Math.Min(4,1+(int)(mass/(4*scale)));
  float r=(float)Math.Sqrt(mass*step/chunks*.29f);
  for(int j=0;j<chunks;j++){
   Emit(x+Rand()*step,y+Rand()*mass,dx+(Rand()-.5f)*65*scale,dy-Rand()*55*scale,Math.Max(.7f,r),b.id);
   if(mass>1&&Rand()<.65f)
    Emit(x,y,dx*.65f+(Rand()-.5f)*170*scale,dy-Rand()*110*scale,scale*(.45f+Rand()*.65f),b.id);
  }
 }
 void Shake(Bank b,float dx,float dy,float distance,int remaining){
  float strength=1-(float)Math.Exp(-distance/(100*scale));
  float vx=Math.Max(-220*scale,Math.Min(220*scale,dx*2.7f));
  float vy=Math.Max(-120*scale,Math.Min(130*scale,dy*2));
  for(int i=0;i<b.snow.Length;i++){
   if(i>=remaining){Spill(b,i,1,vx,vy);continue;}
   if(b.snow[i]<=0||strength<=0)continue;
   float edge=dx>0?1-i/(float)b.snow.Length:i/(float)b.snow.Length;
   if(Rand()<Math.Min(1,strength*(1.1f+edge)))
    Spill(b,i,Math.Min(1,.32f+Rand()*.55f+strength*.38f),vx,vy);
  }
  if(man==b&&(remaining==0||distance>30*scale||manX>b.x+remaining*step)){
   for(int j=0;j<3&&now-age>j*.5f;j++){
    float y=b.y-(17+j*24)*scale;
    Emit(manX,y,vx+(Rand()-.5f)*105*scale,vy-(40+j*28)*scale,(12-j*2)*scale,b.id);
    for(int k=0;k<8;k++)Emit(manX,y,vx+(Rand()-.5f)*200*scale,vy-Rand()*130*scale,(1+Rand()*2)*scale,b.id);
   }
   man=null;rebuildAt=now+2.6f;
  }
 }
 void Fall(float dt,float wind){
  for(int i=count-1;i>=0;i--){
   Puff p=spray[i];
   float old=p.y,bulk=Math.Min(1,p.r/(4*scale));
   float drift=scale*(wind+26*(float)Math.Sin(now*2+p.phase));
   p.vx+=(drift-p.vx)*dt*(2.2f-bulk*1.6f);
   float limit=(175+490*bulk)*scale;
   p.vy=Math.Min(limit,p.vy+dt*(290+620*bulk)*scale);
   p.x+=dt*p.vx;p.y+=dt*p.vy;
   Bank target=null;int at=0;float best=H+p.r;
   if(p.vy>0)foreach(var b in banks){
    if(b.id==p.source||p.x<b.x||p.x>=b.right||old>b.y||p.y+p.r<b.y-32*scale)continue;
    int j=(int)(p.x-b.x)/step;
    float surface=b.y-b.snow[j];
    if(!b.visible[j]||surface>=best||old+p.r>surface+1||p.y+p.r<surface)continue;
    best=surface;target=b;at=j;
   }
   if(target!=null||p.y-p.r>=H||p.x< -40||p.x>W+40){
    spray[i]=spray[--count];
    if(target==null)continue;
    Settled++;
    float cap=(target.id==IntPtr.Zero?26:15)*scale;
    int width=Math.Min(6,1+(int)(p.r/step));
    for(int j=Math.Max(0,at-width);j<=Math.Min(target.snow.Length-1,at+width);j++){
     float gain=p.r*p.r*2.6f/step*(width+1-Math.Abs(j-at))/((width+1)*(width+1));
     target.snow[j]=Math.Min(cap,target.snow[j]+gain);
    }
    if(p.r>2*scale&&p.vy>160*scale)
     for(int j=0;j<4;j++)Emit(p.x,best,(Rand()-.5f)*160*scale,-Rand()*95*scale,.85f*scale,target.id);
    continue;
   }
   spray[i]=p;
   float r=p.r;
   g.FillEllipse(r<scale?mist:Brushes.AliceBlue,p.x-r,p.y-r,2*r,2*r);
   if(r>2*scale)g.FillEllipse(Brushes.White,p.x-r*.3f,p.y-r*1.15f,r*1.5f,r*1.4f);
  }
 }
 static void Ball(Graphics canvas,float x,float y,float r){
  var box=new RectangleF(x-r,y-r,2*r,2*r);
  using(var brush=new LinearGradientBrush(box,Color.White,Color.FromArgb(154,200,232),55f))
   canvas.FillEllipse(brush,box);
  canvas.FillEllipse(Brushes.White,x-r*.58f,y-r*.64f,r*.42f,r*.27f);
 }
 public static void DrawMan(Graphics canvas,float t,float wave){
  Ball(canvas,0,-16,17);
  if(t<.5f)return;
  using(var pen=new Pen(Color.FromArgb(104,67,48),1.8f)){
   pen.EndCap=LineCap.Round;
   for(int d=-1;d<=1;d+=2){
    float h=-51+(d==1?wave*4:0);
    canvas.DrawLine(pen,d*8,-37,d*25,h);
    canvas.DrawLine(pen,d*20,h+4,d*20,h-4);
   }
  }
  Ball(canvas,0,-40,13);
  for(int i=0;i<3;i++)canvas.FillEllipse(Brushes.MidnightBlue,-1,-43+i*13,3,3);
  if(t<1)return;
  Ball(canvas,0,-60,11);
  canvas.FillRectangle(Brushes.Firebrick,4,-51,6,14);
  canvas.FillRectangle(Brushes.Crimson,-11,-53,22,6);
  canvas.FillRectangle(Brushes.LightCoral,5,-42,5,2);
  canvas.FillPie(Brushes.Crimson,-11,-79,22,24,180,180);
  canvas.FillRectangle(Brushes.White,-12,-68,24,4);
  Ball(canvas,-3,-79,3.8f);
  for(int d=-1;d<=1;d+=2){
   canvas.FillEllipse(Brushes.MidnightBlue,d*4-1.6f,-63,3.2f,3.4f);
   canvas.FillEllipse(Brushes.LightPink,d*7-1.5f,-59,3.4f,2.4f);
  }
  canvas.FillPolygon(Brushes.DarkOrange,new[]{new PointF(-1,-60),new PointF(10,-58),new PointF(-1,-57)});
  canvas.DrawArc(Pens.DarkSlateGray,-4,-59,8,4,20,140);
 }
 void Figure(){
  if(!opt.figure||now<rebuildAt){man=null;return;}
  foreach(var b in banks){
   if(b.right-b.x<180*scale||b.y<95*scale)continue;
   int j=(int)(b.right-b.x-65*scale)/step;
   if(!b.visible[j]||b.snow[j]<.5f||plow==b&&Math.Abs(truck-b.x-j*step)<40*scale)continue;
   if(man!=b){man=b;age=now;}
   manX=b.x+j*step;
   var save=g.Save();g.TranslateTransform(manX,b.y-b.snow[j]*.55f-1);g.ScaleTransform(scale,scale);
   DrawMan(g,now-age,(float)Math.Sin(now*2));g.Restore(save);return;
  }
  man=null;
 }
}

