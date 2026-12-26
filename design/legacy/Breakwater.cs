using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Globalization;

class Native {
 public delegate bool Each(IntPtr h,IntPtr l);
 [DllImport("user32")] public static extern bool EnumWindows(Each cb,IntPtr l);
 [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] public static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h,int n);
 [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32")] public static extern int GetWindowTextLengthW(IntPtr h);
 [DllImport("user32")] public static extern bool ShowWindowAsync(IntPtr h,int s);
 [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h,out Box r);
 [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
 [DllImport("user32")] public static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32")] public static extern bool RegisterShellHookWindow(IntPtr h);
 [DllImport("user32")] public static extern bool DeregisterShellHookWindow(IntPtr h);
 [DllImport("user32")] public static extern int RegisterWindowMessage(string s);
 [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(IntPtr h,int n,out int v,int len);
 [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dc,ref Point xy,ref Size size,IntPtr src,ref Point zero,int key,ref Blend blend,int flags);
 [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr h);
 [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr h,IntPtr o);
 [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr h);
 [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr h);
 public struct Box{public int L,T,R,B;}
 [StructLayout(LayoutKind.Sequential,Pack=1)] public struct Blend{public byte op,flags,alpha,format;}
 public static void Present(IntPtr h,Bitmap b,Point xy){
  var dc=CreateCompatibleDC(IntPtr.Zero);var bmp=b.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,bmp);
  try{var zero=Point.Empty;var sz=b.Size;var blend=new Blend{alpha=255,format=1};
   if(!UpdateLayeredWindow(h,IntPtr.Zero,ref xy,ref sz,dc,ref zero,0,ref blend,2))throw new InvalidOperationException("Windows could not draw the dock.");
  }finally{SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);}
 }
}
class Slot {
 public string path,key,name;
 public List<IntPtr> handles=new List<IntPtr>();
 public bool pin;
 public Slot(string label,string file,string proc=null,bool pinned=true){
  path=file;name=label;pin=pinned;key=(proc??Path.GetFileNameWithoutExtension(file)).ToLowerInvariant();
 }
}
class Clip {public int x{get;set;}public int y{get;set;}public int fps{get;set;}}
class Sheet {public Dictionary<string,Clip> animations{get;set;}}
class Dock:Form {
 const int Y=174, H=68, Step=55, L=175, R=166;
 const string Root="assets/";
 string[] forms={"Volt","Tide","Nox"};string[] hues={"55E8FF","54FFCF","CD98FF"};
 int skin=0; string hue{get{return hues[skin];}}
 Bitmap sheet,boat,harbour;
 Dictionary<string,Clip> clips;
 Dictionary<string,Bitmap> icons=new Dictionary<string,Bitmap>();
 List<Slot> pins=new List<Slot>(),all=new List<Slot>(),shown=new List<Slot>();
 List<string> mail=new List<string>();
 string current="",hover="",lastFlash="";
 int selected=-1,mid,width,monitor=0,limit=10,unread=0;float scale=1,zoom=1;
 bool plates=false;
 bool autoHide=false,tucked=false;double leftAt=0;Point origin;
 bool quiet=false,hidden=false,full=false,rest=false,demo=false,first=true,small=false,menuOpen=false;
 double now,fromX,toX,flyAt=-30,boatAt=-30,petAt=-30,lastScan=-2,lastPaint=-2,flashAt=-30;
 DateTime end=DateTime.MinValue;
 bool focus{get{return end>DateTime.Now;}}
 bool calm{get{return focus||quiet;}}
 double phase{get{return Math.Min(1,Math.Max(0,(now-flyAt)/.62));}}
 double X{get{double t=phase;return fromX+(toX-fromX)*t*t*(3-2*t);}}
 int midX{get{return small?12:12+L+10;}}
 int rightX{get{return midX+mid+10;}}
 int At(int i){return midX+97+i*Step;}
 Screen display{get{var s=Screen.AllScreens;return monitor<s.Length?s[monitor]:Screen.PrimaryScreen;}}
 Stopwatch clock=Stopwatch.StartNew();
 Timer timer=new Timer{Interval=40};
 NotifyIcon tray;int shell;
 static string Win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
 static string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string Roam=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
 static string PF=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 static string X86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
 void Pin(string name,params string[] files){
  string path=files.FirstOrDefault(File.Exists);
  if(path!=null&&!pins.Any(s=>s.path==path))pins.Add(new Slot(name,path));
 }
 void Defaults(){
  Pin("File Explorer",Win+@"\explorer.exe");
  Pin("Microsoft Edge",X86+@"\Microsoft\Edge\Application\msedge.exe",PF+@"\Microsoft\Edge\Application\msedge.exe");
  Pin("Google Chrome",PF+@"\Google\Chrome\Application\chrome.exe",Local+@"\Google\Chrome\Application\chrome.exe");
  Pin("Visual Studio Code",Local+@"\Programs\Microsoft VS Code\Code.exe",PF+@"\Microsoft VS Code\Code.exe");
  Pin("Spotify",Roam+@"\Spotify\Spotify.exe");
  Pin("Discord",Local+@"\Discord\Discord.exe");
  Pin("Notepad",Win+@"\System32\notepad.exe");
  Pin("PowerShell",Win+@"\System32\WindowsPowerShell\v1.0\powershell.exe");
 }
 public Dock(bool preview){
  demo=preview;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;AutoScaleMode=AutoScaleMode.None;Text="Breakwater";
  clips=new JavaScriptSerializer().Deserialize<Sheet>(File.ReadAllText(Root+"Atlas.json")).animations;
  sheet=new Bitmap(Root+"Volt.png");boat=new Bitmap(Root+"boat.png");harbour=new Bitmap(Root+"harbour-wide.jpg");Defaults();
  if(preview){
   all=pins.ToList(); current=all[Math.Min(3,all.Count-1)].key;foreach(int i in new[]{0,2,3,4})if(all.Count>i)all[i].handles.Add((IntPtr)1);LayoutBar();return;
  }
  monitor=Array.IndexOf(Screen.AllScreens,Screen.PrimaryScreen);if(monitor<0)monitor=0;
  StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(display.WorkingArea.Location,new Size(1,1));
 }
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x80;return cp;}}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override void OnShown(EventArgs e){
  base.OnShown(e);shell=Native.RegisterWindowMessage("SHELLHOOK");Native.RegisterShellHookWindow(Handle);
  tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,Text="Breakwater • Right-click for controls",Visible=true};
  tray.MouseClick+=(a,b)=>{if(b.Button==MouseButtons.Left){hidden=!hidden;Tick();}else Options();};
  timer.Tick+=(a,b)=>Tick();Tick();timer.Start();
 }
 protected override void OnFormClosed(FormClosedEventArgs e){
  timer.Stop();if(tray!=null){tray.Visible=false;tray.Dispose();}Native.DeregisterShellHookWindow(Handle);base.OnFormClosed(e);
 }
 protected override void WndProc(ref Message m){
  if(shell!=0 && m.Msg==shell && m.WParam.ToInt64()==0x8006){
   var target=m.LParam;var a=all.FirstOrDefault(s=>s.handles.Contains(target));
   if(a!=null && (a.key!=lastFlash||now-flashAt>15)){lastFlash=a.key;flashAt=now;Deliver(a.name+" needs attention");}
  }
  base.WndProc(ref m);
 }
 void Deliver(string msg){
  mail.Insert(0,DateTime.Now.ToString("HH:mm")+"    "+msg);if(mail.Count>7)mail.RemoveAt(7);unread=Math.Min(9,unread+1);if(!calm)boatAt=now;lastPaint=-1;
 }
 void Scan(){
  var fg=Native.GetForegroundWindow();Native.Box b;var scr=display.Bounds;
  foreach(var s in pins)s.handles.Clear();
  var list=pins.ToList();string front=null;
  Native.EnumWindows((h,z)=>{
   int c,pid;
   if(h==Handle||!Native.IsWindowVisible(h)||Native.GetWindowTextLengthW(h)==0||(Native.GetWindowLong(h,-20)&128)!=0||Native.GetWindow(h,4)!=IntPtr.Zero||(Native.DwmGetWindowAttribute(h,14,out c,4)==0&&c!=0))return true;
   Native.GetWindowThreadProcessId(h,out pid);
   try{using(var proc=Process.GetProcessById(pid)){
    string key=proc.ProcessName.ToLowerInvariant();
    if(new[]{"shellexperiencehost","searchhost","startmenuexperiencehost","textinputhost","lockapp","widgets","systemsettingsadminflows","breakwater"}.Contains(key))return true;
    var s=list.FirstOrDefault(a=>a.key==key);
    if(s==null){
     var previous=all.FirstOrDefault(a=>a.key==key);string path=previous==null?null:previous.path;if(path==null)try{path=proc.MainModule.FileName;}catch{}
     s=new Slot(proc.ProcessName,path,key,false);list.Add(s);
    }
    s.handles.Add(h);if(h==fg)front=key;
   }}catch{}
   return true;
  },IntPtr.Zero);
  full=front!=null && Native.GetWindowRect(fg,out b) && b.L<=scr.Left && b.T<=scr.Top && b.R>=scr.Right && b.B>=scr.Bottom && !Native.IsIconic(fg);
  if(front!=null)current=front;
  all=list.OrderBy(s=>s.pin?0:1).ThenBy(s=>s.pin?"":s.key).ToList();
  scale=Math.Max(.8f,Math.Min(2.5f,Native.GetDpiForWindow(Handle)/96f*zoom));
  small=display.WorkingArea.Width/scale<800;
  limit=Math.Max(2,Math.Min(14,(int)((display.WorkingArea.Width/scale-(small?300:485))/Step)));
  LayoutBar();
 }
 void LayoutBar(){
  shown=all.Take(limit).ToList();var active=all.FirstOrDefault(s=>s.key==current);
  if(active!=null&&!shown.Contains(active))shown[shown.Count-1]=active;
  selected=shown.IndexOf(active);mid=80+Step*shown.Count;width=rightX+R+12;
  int target=selected<0?midX+33:At(selected);
  if(target!=toX){fromX=first?target:X;toX=target;flyAt=first?-2:now;first=false;}
 }
 void Tick(){
  now=clock.Elapsed.TotalSeconds;
  if(end!=DateTime.MinValue&&!focus){end=DateTime.MinValue;Deliver("Focus complete  ·  Time to stretch");}
  if(hidden){leftAt=now;if(Visible)Hide();timer.Interval=400;return;}
  if(now-lastScan>(tucked?.9:.48)){Scan();lastScan=now;}
  if(full){leftAt=now;if(Visible)Hide();timer.Interval=300;return;}
  if(!Visible){lastPaint=-3;Show();}
  timer.Interval=tucked?100:calm?200:((phase<1||now-boatAt<3||now-petAt<1||now-flyAt<1.35)?35:90);
  if(calm&&now-lastPaint<.8)return;
  lastPaint=now;
  var wa=display.WorkingArea;
  var mouse=PointToClient(Cursor.Position);
  if(!autoHide || menuOpen || (!tucked&&mouse.X>=9*scale&&mouse.X<(width-8)*scale&&mouse.Y>=65*scale&&mouse.Y<(Y+H+8)*scale))leftAt=now;
  if(autoHide && !menuOpen && now-leftAt>1.8 && now-boatAt>2.8){
   int tw=(int)(138*scale),th=(int)(19*scale);
   var edge=new Point(wa.Left+(wa.Width-tw)/2,wa.Bottom-th);
   if(tucked&&origin==edge)return;
   using(var strip=new Bitmap(tw,th,PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(strip)){g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
     Box(g,1,1,136,17,8,"101C37",242);Box(g,38,8,62,3,1.5f,unread>0?"FFB65D":hue);
    }
    Native.Present(Handle,strip,edge);
   }
   origin=edge;tucked=true;return;
  }
  tucked=false;
  int w=(int)Math.Ceiling(width*scale),h=(int)Math.Ceiling((Y+H+14)*scale);
  using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(bmp)){g.ScaleTransform(scale,scale);Draw(g);}
   origin=new Point(wa.Left+(wa.Width-w)/2,wa.Bottom-h);Native.Present(Handle,bmp,origin);
  }
 }


 static Color C(string s,int a=255){return Color.FromArgb(a,Color.FromArgb(Convert.ToInt32(s,16)));}
 static GraphicsPath Shape(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();var d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void Box(Graphics g,float x,float y,float w,float h,float r,string col,int alpha=255){
  using(var b=new SolidBrush(C(col,alpha)))using(var p=Shape(x,y,w,h,r))g.FillPath(b,p);
 }
 static void Line(Graphics g,string c,int a,float w,params float[]xy){
  using(var p=new Pen(C(c,a),w)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
  var v=new PointF[xy.Length/2];for(int i=0;i<v.Length;i++)v[i]=new PointF(xy[2*i],xy[2*i+1]);g.DrawLines(p,v);}
 }
 static void TextAt(Graphics g,string text,float x,float y,float size,string col,bool bold=false,bool center=false){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(C(col)))using(var sf=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center})g.DrawString(text,f,b,x,y,sf);
 }
 static void Glow(Graphics g,float x,float y,float rx,float ry,string tint,int a){
  using(var p=new GraphicsPath()){p.AddEllipse(x-rx,y-ry,rx*2,ry*2);using(var b=new PathGradientBrush(p)){b.CenterColor=C(tint,a);b.SurroundColors=new[]{C(tint,0)};g.FillPath(b,p);}}
 }
 void Glass(Graphics g,int x,int w){
  for(int i=1;i<=4;i++)Box(g,x-i,Y+4-i,w+2*i,H+2*i,21+i,"010416",37);
  using(var path=Shape(x,Y,w,H,21)){
   using(var fill=new LinearGradientBrush(new Rectangle(x,Y-1,w,H+2),C("273857",248),C("080E20",249),90f)){
    fill.InterpolationColors=new ColorBlend{Colors=new[]{C("394D6D",240),C("182442",244),C("0A1129",247),C("101B31",247)},Positions=new[]{0f,.16f,.85f,1f}};g.FillPath(fill,path);}
   using(var pen=new Pen(C("C8E5FF",108),1))g.DrawPath(pen,path);
   var st=g.Save();g.SetClip(path);Glow(g,x+w*.5f,Y+H+10,w*.55f,23,hue,45);
   for(int i=0;i<5;i++){
    float xx=x+((float)(i*91+(calm?0:now*9))%(w+30))-20;
    Line(g,hue,70,1,xx,Y+H-3-i%3,xx+11+i,Y+H-3-i%3);
   }
   g.Restore(st);
  }
  Line(g,"E6F7FF",92,1,x+23,Y+1,x+w-23,Y+1);
 }
 void Symbol(Graphics g,string glyph,float x,float y,float size,string color){
  using(var f=new Font("Segoe MDL2 Assets",size,FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(C(color)))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})g.DrawString(glyph,f,b,x,y,fmt);
 }
 Bitmap IconFor(Slot s){
  if(string.IsNullOrEmpty(s.path))return null;
  if(!icons.ContainsKey(s.path)){
   if(icons.Count>96){foreach(var bmp in icons.Values)if(bmp!=null)bmp.Dispose();icons.Clear();}
   Bitmap b=null;try{using(var ic=System.Drawing.Icon.ExtractAssociatedIcon(s.path))if(ic!=null)b=ic.ToBitmap();}catch{}
   icons[s.path]=b;
  }
  return icons[s.path];
 }
 void Star(Graphics g,float x,float y,float s,string color,int a){
  Line(g,color,a,1,x-s,y,x+s,y);Line(g,color,a,1,x,y-s,x,y+s);Box(g,x-1,y-1,2,2,1,"FFFFFF",a);
 }
 void Draw(Graphics g){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  int m=midX,r=rightX,cy=Y+34;double t=calm?0:now;
  if(!small){
   Glass(g,12,L);
   var st=g.Save();using(var p=Shape(13,Y+1,L-2,H-2,20))g.SetClip(p);
   g.DrawImage(harbour,new Rectangle(13,Y+1,86,68),new Rectangle(1025,0,255,202),GraphicsUnit.Pixel);
   using(var shade=new LinearGradientBrush(new Rectangle(49,Y,51,H),C("121D37",0),C("121D37"),0f))g.FillRectangle(shade,50,Y,49,H);
   g.Restore(st);
   Glow(g,77,Y+24,18,17,"FFAE4E",(int)(95+45*Math.Sin(t*2)));
   var d=demo?new DateTime(2026,12,25,21,07,0):DateTime.Now;
   TextAt(g,focus?(end-DateTime.Now).ToString(@"mm\:ss"):d.ToString("HH:mm"),134,cy-9,22,focus?hue:"F3F9FF",true,true);
   TextAt(g,focus?"FOCUS":d.ToString("ddd, d MMM",CultureInfo.InvariantCulture),134,cy+13,12,"C1D5ED",false,true);
  }
  Glass(g,m,mid);Glass(g,r,R);
  if(hover=="home")Box(g,m+10,Y+10,46,48,13,hue,33);
  int hx=m+33;Glow(g,hx,cy,29,29,hue,65);
  for(int i=0;i<4;i++)Box(g,hx-13+i%2*14,cy-14+i/2*14,12,12,1.4f,i<2?"A7F5FF":hue);
  Line(g,"C3DBFF",61,1,m+64,Y+15,m+64,Y+53);
  for(int i=0;i<shown.Count;i++){
   Slot s=shown[i];int cx=At(i);bool active=i==selected,hot=hover==s.key;
   if(active||hot){
    Box(g,cx-24,Y+6,48,55,14,active?hue:"FFFFFF",active?32:24);
    if(active){Glow(g,cx,Y+55,34,30,hue,72);Glow(g,cx,Y,33,8,hue,147);Line(g,hue,205,1.4f,cx-12,Y+1,cx+12,Y+1);}
   }
   int sz=hot?38:32;var icon=IconFor(s);
   if(icon!=null)g.DrawImage(icon,cx-sz/2,cy-sz/2-(hot?5:1),sz,sz);else Symbol(g,"\uE8A5",cx,cy,26,"FFFFFF");
   if(active){Box(g,cx-10,Y+57,20,3,1.5f,hue);Glow(g,cx,Y+58,15,6,hue,120);}
   else if(s.handles.Count>0)Box(g,cx-2,Y+56,4,4,2,"D0E6FF",193);
   if(s.handles.Count>1)Box(g,cx+(active?13:5),Y+56,4,4,2,"DAE6FF",189);
  }
  if(hover=="mail")Box(g,r+7,Y+8,52,52,14,"FFD991",29);
  if(hover=="calm")Box(g,r+65,Y+11,43,46,12,hue,26);
  if(hover=="more")Box(g,r+112,Y+11,43,46,12,hue,26);
  for(int i=0;i<4;i++){float xx=r+13+i*8+(float)Math.Sin(t*2+i)*4;Line(g,"72E3FF",175-i*28,1.5f,xx,Y+49+i*2,xx+14,Y+49+i*2);}
  Line(g,"C3DBFF",61,1,r+63,Y+15,r+63,Y+53);
  Symbol(g,calm?"\uE895":"\uE708",r+88,cy,21,calm?hue:"DAE9FF");
  Symbol(g,"\uE713",r+133,cy,22,"DAE9FF");
  if(!calm&&!plates)Dragon(g);
  double u=Math.Min(1,(now-boatAt)/2.6);if(calm)u=1;
  float bx=r+32,by=cy-3+(float)(Math.Sin(t*2.5)*1.6);
  if(u<1){
   bx=(float)(m+10+(r+22-m-10)*u);by=Y-20-(float)Math.Sin(u*31)*3;
   for(int j=0;j<12;j++){float xx=bx-16-j*5;Line(g,"FFE197",235-j*18,1.5f,xx,Y-3-j%3*2,xx+4,Y-3-j%3*2);}
  }
  if(!plates){Glow(g,bx,by,27,24,"FFB161",78);g.DrawImage(boat,bx-21,by-21,42,42);}
  if(unread>0){Box(g,r+43,Y+6,17,17,8.5f,"FFB760");TextAt(g,unread.ToString(),r+51.5f,Y+14,11,"251733",true,true);}
  if(!demo&&!menuOpen&&!string.IsNullOrEmpty(hover)){
   string label=hover=="home"?"Apps & windows":hover=="time"?"Focus timer":hover=="mail"?"Ferry inbox":hover=="calm"?(quiet?"Show companion":"Quiet mode"):hover=="more"?"Dock settings":"";
   int n=shown.FindIndex(s=>s.key==hover);
   if(n>=0)label=shown[n].name;
   if(label.Length>28)label=label.Substring(0,26)+"…";
   if(label!=""){int w=(int)g.MeasureString(label,SystemFonts.MenuFont).Width+38;float xx=Math.Max(10,Math.Min(width-w-10,PointToClient(Cursor.Position).X/scale-w/2));float yy=Y-(n==selected&&!calm?110:43);
    Box(g,xx,yy,w,30,10,"0A1327",247);TextAt(g,label,xx+w/2,yy+14,12,"FFFFFF",false,true);}
  }
 }
 void Dragon(Graphics g){
  double u=phase,age=now-flyAt;float ax=(float)X,ay=Y-1-(float)(Math.Sin(u*Math.PI)*41);
  string action=u<1?"fly":age<1.19?"land":now-petAt<.9?"celebrate":rest?"sleep":now%13<1?"blink":"idle";
  var clip=clips[action];int frame=(int)((action=="land"?age-.62:action=="celebrate"?now-petAt:now)*clip.fps)%8;
  Glow(g,ax,ay-17,59,46,hue,100);
  if(u<1){
   float dir=fromX>toX?1:-1;
   for(int i=0;i<16;i++){
    float xx=ax+dir*(i*4+17),yy=ay-24+(float)Math.Sin(now*24+i*2)*4;
    Line(g,hue,235-i*14,2,xx,yy,xx+dir*5,yy+(float)Math.Sin(i)*5);
   }
  }
  for(int i=0;i<5;i++){
   float f=(float)((now*.54+i*.21)%1);
   Star(g,ax+(i%2==0?1:-1)*(32+i*4),ay-6-54*f,1+i%3,hue,(int)(210*Math.Sin(f*Math.PI)));
  }
  var st=g.Save();g.TranslateTransform(ax,ay);
  if(u<1&&toX<fromX)g.ScaleTransform(-1,1);
  g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
  g.DrawImage(sheet,new Rectangle(-80,-133,160,160),clip.x+frame*160,clip.y,160,160,GraphicsUnit.Pixel);g.Restore(st);
 }


 string Hit(Point p){
  int x=(int)(p.X/scale),y=(int)(p.Y/scale);
  if(y<Y)return !calm&&Math.Abs(x-X)<54&&y>Y-92?"pet":"";
  if(y>Y+H)return "";
  if(!small&&x<midX)return "time";
  if(x<midX+67)return "home";
  if(x<rightX){int i=(x-At(0)+Step/2)/Step;return i>=0&&i<shown.Count?shown[i].key:"";}
  return x<rightX+63?"mail":x<rightX+110?"calm":"more";
 }
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(tucked){leftAt=now;lastPaint=-2;return;}string next=Hit(e.Location);if(next!=hover){hover=next;lastPaint=-2;Cursor=hover==""?Cursors.Default:Cursors.Hand;}}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover="";lastPaint=-2;}
 protected override void OnMouseUp(MouseEventArgs e){
  base.OnMouseUp(e);if(tucked){leftAt=now;lastPaint=-2;return;}var k=Hit(e.Location);var s=shown.FirstOrDefault(a=>a.key==k);lastPaint=-2;
  if(e.Button==MouseButtons.Right){if(s!=null)AppMenu(s);else Options();return;}
  if(s!=null){if(e.Button==MouseButtons.Middle)Launch(s);else SwitchTo(s);return;}
  switch(k){
   case "home": Apps();break;
   case "time": FocusMenu();break;
   case "calm": if(focus)FocusMenu();else quiet=!quiet;break;
   case "pet":rest=false;petAt=now;break;
   case "mail": Inbox();break;
   case "more":Options();break;
  }
 }
 void Launch(Slot s){
  try{if(s.path==null||!File.Exists(s.path))throw new IOException();Process.Start(new ProcessStartInfo(s.path){UseShellExecute=true});}
  catch{Deliver("Could not start "+s.name);}
 }
 void SwitchTo(Slot s){
  if(s.handles.Count==0){Launch(s);return;}
  IntPtr h=s.handles[0];
  if(current==s.key&&!Native.IsIconic(h)){
   if(s.handles.Count==1){Native.ShowWindowAsync(h,6);current="";lastScan=-3;return;}
   h=s.handles[1];
  }
  Raise(h);
 }
 void Raise(IntPtr h){
  if(Native.IsIconic(h))Native.ShowWindowAsync(h,9);
  if(!Native.SetForegroundWindow(h))Deliver("Windows kept focus  ·  Try Alt+Tab");
  lastScan=-3;
 }
 class Ink:ProfessionalColorTable{
  public override Color ToolStripDropDownBackground{get{return C("121D35");}}
  public override Color MenuItemSelected{get{return C("2D4364");}}
  public override Color MenuItemBorder{get{return C("3A5375");}}
  public override Color MenuBorder{get{return C("58718A");}}
 }
 ContextMenuStrip MenuFor(string title){
  var menu=new ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=false,BackColor=C("121D35"),ForeColor=Color.White,Renderer=new ToolStripProfessionalRenderer(new Ink()),Font=new Font("Segoe UI",10),Padding=new Padding(5)};
  var label=new ToolStripLabel(title){ForeColor=C(hue),Padding=new Padding(8,6,8,7)};
  menu.Items.Add(label);menu.Closed+=(a,b)=>{menuOpen=false;lastPaint=-3;BeginInvoke((Action)(()=>menu.Dispose()));};return menu;
 }
 void Add(ContextMenuStrip menu,string label,Action cb){
  var item=menu.Items.Add(label.Replace("&","&&"));item.ForeColor=Color.White;item.Padding=new Padding(8,5,8,5);
  item.Click+=(a,b)=>{lastPaint=-2;lastScan=-3;cb();};
 }
 void Popup(ContextMenuStrip menu){
  menuOpen=true;hover="";var pt=Cursor.Position;
  if(Visible){Activate();pt.Y=Math.Min(pt.Y,origin.Y+(int)(Y*scale)-5);}
  menu.Show(pt,ToolStripDropDownDirection.AboveRight);
 }
 void Apps(){
  var menu=MenuFor("BREAKWATER    /    Apps & windows");
  foreach(var s in all){var a=s;Add(menu,(a.handles.Count==0?"     ":"●   ")+a.name+(a.handles.Count>1?"   ·   "+a.handles.Count:""),()=>SwitchTo(a));}
  Add(menu,"＋   Pin an application…",Pick);Popup(menu);
 }
 void Pick(){
  using(var fd=new OpenFileDialog{Filter="Application (*.exe)|*.exe",Title="Pin a trusted application for this session"}){
   if(fd.ShowDialog()==DialogResult.OK)Pin(Path.GetFileNameWithoutExtension(fd.FileName),fd.FileName);
  }
 }
 void AppMenu(Slot a){
  var menu=MenuFor(a.name);int i=0;
  foreach(var win in a.handles){var h=win;Add(menu,"Show window "+(++i),()=>Raise(h));}
  if(a.path!=null){
   Add(menu,"Open new instance",()=>Launch(a));
   Add(menu,a.pin?"Unpin for this session":"Pin for this session",()=>{if(a.pin)pins.Remove(a);else Pin(a.name,a.path);});
  }
  Popup(menu);
 }
 void Inbox(){
  unread=0;var menu=MenuFor("PEBBLEWICK    /    Ferry inbox");
  if(mail.Count==0)menu.Items.Add(new ToolStripLabel("   No deliveries yet   "){ForeColor=Color.LightSteelBlue});
  foreach(string msg in mail)menu.Items.Add(new ToolStripLabel("   "+msg+"    "){ForeColor=Color.White,Padding=new Padding(3,5,3,5)});
  Add(menu,"Send a test ferry",()=>Deliver("A parcel from Pebblewick"));
  if(mail.Count>0)Add(menu,"Clear inbox",()=>mail.Clear());Popup(menu);
 }
 void FocusMenu(){
  var menu=MenuFor("LIGHTHOUSE    /    Focus");
  if(focus)Add(menu,"End focus early",()=>end=DateTime.MinValue);
  foreach(int d in new[]{1,15,25,50}){int mins=d;Add(menu,(focus?"Restart for ":"Focus for ")+mins+(d==1?" minute":" minutes"),()=>end=DateTime.Now.AddMinutes(mins));}
  Popup(menu);
 }
 void Skin(int index){var next=new Bitmap(Root+forms[index]+".png");sheet.Dispose();sheet=next;skin=index;petAt=now;}
 void Options(){
  var menu=MenuFor("BREAKWATER    /    Dock");
  Add(menu,hidden?"Show dock":"Hide to tray",()=>{hidden=!hidden;});
  Add(menu,autoHide?"Keep dock visible":"Auto-hide at the edge",()=>{autoHide=!autoHide;leftAt=now;});
  Add(menu,quiet?"Turn off quiet mode":"Quiet mode",()=>quiet=!quiet);
  Add(menu,"Focus timer…",()=>BeginInvoke((Action)FocusMenu));
  Add(menu,"Ferry inbox…",()=>BeginInvoke((Action)Inbox));
  Add(menu,"Companion   ·   "+forms[skin]+"    ›    "+forms[(skin+1)%3],()=>Skin((skin+1)%3));
  Add(menu,rest?"Wake companion":"Sleep on the pier",()=>rest=!rest);
  Add(menu,"Scale   ·   "+Math.Round(zoom*100)+"%    ›",()=>zoom=zoom==1?1.2f:zoom>1?.85f:1);
  if(Screen.AllScreens.Length>1)Add(menu,"Move to next display",()=>monitor=(monitor+1)%Screen.AllScreens.Length);
  Add(menu,"Pin an application…",Pick);
  Add(menu,"Quit Breakwater",()=>Close());Popup(menu);
 }
 // Render the same drawing code off-screen, with a fixed clock and sample running states.
 public void Proof(string dir){
  Directory.CreateDirectory(dir);now=2;unread=1;
  Action<string> save=name=>{
   using(var bmp=new Bitmap(width,Y+H+14,PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(bmp))Draw(g);
    bmp.Save(Path.Combine(dir,name+".png"),ImageFormat.Png);
   }
  };
  save("dock");quiet=true;save("quiet");quiet=false;plates=true;unread=0;
  for(int j=0;j<3;j++){
   Skin(j);now+=3;petAt=-30;
   for(int i=0;i<shown.Count;i++){
    current=shown[i].key;LayoutBar();now+=2;save("s"+j+"-"+i);
   }
  }
  plates=false;Skin(0);current=shown[1].key;LayoutBar();now+=3;unread=0;
  double start=now;
  for(int i=0;i<112;i++){
   now=start+i/16.0;
   if(i==11||i==84){current=shown[Math.Min(i==11?5:3,shown.Count-1)].key;LayoutBar();}
   if(i==35)boatAt=now;if(i==77)unread=1;
   save("f"+i);
  }
  File.WriteAllText(Path.Combine(dir,"meta.json"),new JavaScriptSerializer().Serialize(new {width=width,m=midX,r=rightX,items=shown.Select(a=>a.name).ToArray()}));
 }
 [STAThread] static void Main(string[] args){
  Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
  Native.SetProcessDpiAwarenessContext((IntPtr)(-4));Application.EnableVisualStyles();
  bool demo=args.Length>0&&args[0]=="--preview";
  using(var mutex=new System.Threading.Mutex(false,@"Local\Breakwater.Harbour.Dock.1")){
   if(!demo){try{if(!mutex.WaitOne(0))return;}catch(System.Threading.AbandonedMutexException){}}
   try{using(var form=new Dock(demo)){
    if(demo){form.Proof(args[1]);return;}
    if(args.Length>0&&args[0]=="--smoke"){
     int step=0;var test=new Timer{Interval=450};test.Tick+=(a,b)=>{
      try{
       Native.Box rect;Native.GetWindowRect(form.Handle,out rect);
       if(step==0){
        if(!form.Visible||rect.R-rect.L!=(int)Math.Ceiling(form.width*form.scale)||rect.B!=form.display.WorkingArea.Bottom)throw new Exception("Placement mismatch");
        for(int i=0;i<form.shown.Count;i++)if(form.Hit(new Point((int)(form.At(i)*form.scale),(int)((Y+33)*form.scale)))!=form.shown[i].key)throw new Exception("Hit mismatch");
        form.Deliver("Test");form.quiet=true;form.lastPaint=-2;
       }else if(step==1){
        if(!form.calm||form.unread!=1)throw new Exception("Quiet delivery");
        form.quiet=false;form.Skin(1);form.end=DateTime.Now.AddMilliseconds(-100);form.lastPaint=-2;
       }else if(step==2){
        if(form.unread!=2||form.skin!=1)throw new Exception("Timer or skin");
        form.hidden=true;
       }else if(step==3){
        if(form.Visible)throw new Exception("Hide");form.hidden=false;form.Tick();
       }else if(step==4){
        if(!form.Visible||rect.R-rect.L!=(int)Math.Ceiling(form.width*form.scale))throw new Exception("Restore");
        File.WriteAllText("smoke.log","PASS · placement, "+form.shown.Count+" app hit targets, quiet delivery, timer, skin, hide and restore · "+(rect.R-rect.L)+"x"+(rect.B-rect.T)+" at "+form.scale);
        test.Stop();form.Close();
       }step++;
      }catch(Exception ex){test.Stop();File.WriteAllText("smoke.log",ex.Message);Environment.ExitCode=2;form.Close();}
     };test.Start();
    }
    Application.Run(form);
   }}catch(Exception ex){if(args.Length>0){File.WriteAllText("error.log",ex.ToString());Environment.ExitCode=1;}else MessageBox.Show(ex.Message,"Breakwater");}
  }
 }
}





