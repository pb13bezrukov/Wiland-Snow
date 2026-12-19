using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

class PanelWindow:Form {
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr w,int msg,int a,int b);
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr w,int key,ref int value,int size);
 static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
 static readonly Color bg=C(0x0D1625),card=C(0x1A2A40),ice=C(0xA8E3FF),white=C(0xF5FAFF),dim=C(0xACBDD2);
 static void Round(Graphics g,Color color,RectangleF r,float d){
  using(var p=new GraphicsPath())using(var b=new SolidBrush(color)){
   p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
   p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
   p.CloseFigure();g.FillPath(b,p);
  }
 }
 static void Sky(Graphics g){
  using(var sky=new LinearGradientBrush(new Rectangle(0,0,418,115),C(0x16274B),C(0x548AB8),85f))g.FillRectangle(sky,0,0,418,115);
 }
 class Item:Button{
  public Func<bool> active;
  public int mode;
  public float scale;
  bool hot;
  public Item(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;DoubleBuffered=true;Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;if(Top<60*scale){
    var state=g.Save();
    g.ScaleTransform(scale,scale);
    g.TranslateTransform(-Left/scale,-Top/scale);
    Sky(g);
    g.Restore(state);
   }else g.Clear(bg);
   bool on=active!=null&&active();
   Color fill=mode==1&&on?ice:hot&&Enabled?C(0x30445D):mode==3?bg:card;
   Color ink=!Enabled?C(0x738399):mode==1&&on?bg:mode==4?C(0xFFB7B7):mode==1?dim:white;
   Round(g,fill,ClientRectangle,16*scale);
   var r=ClientRectangle;
   if(mode==2){
    float x=Width-47*scale,y=Height/2-9*scale;
    Round(g,on&&Enabled?ice:C(0x46566D),new RectangleF(x,y,33*scale,18*scale),18*scale);
    g.FillEllipse(on&&Enabled?Brushes.MidnightBlue:Brushes.White,x+(on?17:3)*scale,y+2.5f*scale,13*scale,13*scale);
    r.X=(int)(13*scale);r.Width-=(int)(64*scale);
   }
   TextRenderer.DrawText(g,Text,Font,r,ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|(mode==2?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-4,-4),ink,fill);
  }
 }
 Client owner;float z;
 Font normal,title,small;
 readonly List<Item> dependent=new List<Item>();
 Item power;
 bool settings;
 readonly List<Item> weather=new List<Item>(),system=new List<Item>();
 List<Item> page;
 public void ChangePage(bool showSettings){
  settings=showSettings;
  SuspendLayout();
  foreach(Item b in weather)b.Visible=!settings;
  foreach(Item b in system)b.Visible=settings;
  ResumeLayout();Sync();
 }
 int Px(int n){return (int)Math.Round(n*z);}
 Item Add(string text,int x,int y,int w,int h,int mode,Action fn,Func<bool> active=null){
  var b=new Item{Text=text,AccessibleName=text,Bounds=new Rectangle(Px(x),Px(y),Px(w),Px(h)),Font=normal,scale=z,mode=mode,active=active};
  b.Click+=(s,e)=>fn();Controls.Add(b);if(page!=null)page.Add(b);return b;
 }
 void Group(int y,string[] names,Func<int> get,Action<int> set){
  for(int j=0;j<3;j++){
   int i=j;Add(names[i],20+i*128,y,122,34,1,()=>{set(i);owner.Changed();},()=>get()==i);
  }
 }
 Item Switch(string text,int x,int y,int w,Func<bool> get,Action<bool> set){
  return Add(text,x,y,w,40,2,()=>{set(!get());owner.Changed();},get);
 }
 public PanelWindow(Client c,float dpi){
  owner=c;var area=Screen.FromPoint(Cursor.Position).WorkingArea;
  z=Math.Min(dpi,Math.Min((area.Height-24)/645f,(area.Width-24)/418f));
  AutoScaleMode=AutoScaleMode.None;Text="Wiland Snow";ShowInTaskbar=false;TopMost=true;
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  DoubleBuffered=true;BackColor=bg;ClientSize=new Size(Px(418),Px(645));
  Location=new Point(area.Right-Width-12,area.Bottom-Height-12);
  normal=new Font("Segoe UI",13.5f*z,FontStyle.Regular,GraphicsUnit.Pixel);
  title=new Font("Segoe UI Semibold",23*z,FontStyle.Regular,GraphicsUnit.Pixel);
  small=new Font("Segoe UI Semibold",12*z,FontStyle.Regular,GraphicsUnit.Pixel);
  power=Add("",241,24,107,34,1,c.Toggle,()=>c.o.enabled);
  var cross=Add("✕",356,24,42,34,0,Close);cross.AccessibleName="Скрыть меню";
  Add("Снег и эффекты",20,130,186,37,1,()=>ChangePage(false),()=>!settings);
  Add("Приложение",212,130,186,37,1,()=>ChangePage(true),()=>settings);
  page=weather;
  Group(201,new[]{"Лёгкий","Обычный","Метель"},()=>c.o.snow-1,i=>c.o.snow=i+1);
  Group(267,new[]{"Медленно","Обычно","Быстро"},()=>Math.Sign(c.o.speed-1)+1,i=>c.o.speed=new[]{.55,1,1.7}[i]);
  Group(333,new[]{"Мелкие","Средние","Крупные"},()=>Math.Sign(c.o.size-1)+1,i=>c.o.size=new[]{.7,1,1.5}[i]);
  Switch("На окнах",20,408,186,()=>c.o.onWindows,v=>c.o.onWindows=v);
  Switch("Внизу экрана",212,408,186,()=>c.o.bottomSnow,v=>c.o.bottomSnow=v);
  dependent.Add(Switch("Снегоуборщик",20,454,186,()=>c.o.plow,v=>c.o.plow=v));
  dependent.Add(Switch("Снеговик",212,454,186,()=>c.o.figure,v=>c.o.figure=v));
  dependent.Add(Switch("Сметать курсором",20,500,224,()=>c.o.brush,v=>c.o.brush=v));
  dependent.Add(Add("Убрать сугробы",250,500,148,40,0,c.Clear));
  page=system;
  Switch("Запускать при входе в Windows",20,207,378,()=>Startup.Enabled,Startup.Set);
  Switch("Экономный режим",20,307,378,()=>c.o.eco,v=>c.o.eco=v);
  Switch("Пауза в полноэкранном режиме",20,360,378,()=>c.o.fullscreen,v=>c.o.fullscreen=v);
  Add("Вернуть исходные настройки снега",20,488,378,42,0,c.Reset);
  page=null;
  Add("Скрыть меню",20,574,186,44,0,Close);
  Add("Выйти из Wiland",212,574,186,44,4,c.ExitThread);
  ChangePage(false);
 }
 public void Sync(){
  power.Text=owner.o.enabled?"Пауза":"Включить";
  power.AccessibleName=power.Text;
  foreach(var b in dependent)b.Enabled=owner.o.onWindows||owner.o.bottomSnow;
  Invalidate(true);
 }
 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);int radius=2;DwmSetWindowAttribute(Handle,33,ref radius,4);
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button==MouseButtons.Left&&e.Y<Px(70)){ReleaseCapture();SendMessage(Handle,161,2,0);}
 }
 protected override bool ProcessCmdKey(ref Message m,Keys key){
  if(key==Keys.Escape){Close();return true;}return base.ProcessCmdKey(ref m,key);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  var state=g.Save();g.ScaleTransform(z,z);
  Sky(g);
  var rand=new Random(145);
  for(int j=0;j<64;j++){
   int x=rand.Next(418),y=rand.Next(108);
   if(y<75&&(x<180||x>238))continue;
   float r=rand.Next(1,4)*.68f;g.FillEllipse(Brushes.AliceBlue,x,y,r,r);
  }
  using(var ridge=new SolidBrush(C(0x304D73))){
   g.FillPolygon(ridge,new[]{new Point(0,104),new Point(55,84),new Point(106,98),new Point(194,64),new Point(232,87),new Point(283,66),new Point(355,99),new Point(418,76),new Point(418,116),new Point(0,116)});
  }
  using(var forest=new SolidBrush(C(0x182D49))){
   for(int i=0;i<55;i++){
    int x=rand.Next(418),h=rand.Next(12,39),y=104+(int)(7*Math.Sin(x*.034));
    for(int k=0;k<3;k++){
     int top=y-h+k*h/5,w=h*(k+2)/12;
     g.FillPolygon(forest,new[]{new Point(x,top),new Point(x-w,top+h/2),new Point(x+w,top+h/2)});
    }
   }
  }
  using(var snow=new SolidBrush(C(0xC6E7FF)))g.FillEllipse(snow,-50,95,540,67);
  using(var dark=new SolidBrush(bg))g.FillRectangle(dark,0,115,418,50);
  g.TranslateTransform(218,108);g.ScaleTransform(.62f,.62f);Snow.DrawMan(g,3,.6f);
  g.Restore(state);
  TextRenderer.DrawText(g,"Wiland Snow",title,new Point(Px(17),Px(14)),white);
  TextRenderer.DrawText(g,owner.o.enabled?"Снег включён":"На паузе",small,new Point(Px(20),Px(48)),ice);
  if(!settings){
   string[] names={"Густота","Скорость падения","Размер снежинок","Сугробы и эффекты"};
   int[] y={178,244,310,384};
   for(int i=0;i<4;i++)TextRenderer.DrawText(g,names[i],small,new Point(Px(20),Px(y[i])),dim);
  }else{
   TextRenderer.DrawText(g,"Автозапуск",small,new Point(Px(20),Px(183)),dim);
   TextRenderer.DrawText(g,"При автозапуске меню остаётся скрытым.",normal,new Point(Px(20),Px(256)),dim);
   TextRenderer.DrawText(g,"Производительность",small,new Point(Px(20),Px(284)),dim);
   TextRenderer.DrawText(g,"Экономный режим снижает частоту кадров.\nПауза освобождает память для игр и видео.",normal,new Rectangle(Px(20),Px(416),Px(380),Px(60)),dim,TextFormatFlags.WordBreak);
  }
  using(var divider=new Pen(card,z))g.DrawLine(divider,Px(20),Px(557),Px(398),Px(557));
 }
 protected override void Dispose(bool disposing){
  if(disposing){normal.Dispose();small.Dispose();title.Dispose();}base.Dispose(disposing);
 }
}

