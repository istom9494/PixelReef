using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
class Tank:Form{
 static string dir=AppDomain.CurrentDomain.BaseDirectory, save=dir+"fed.txt";
 static string[] art={"     ###","    #aaab##","## ##wwaaaa##","#a#bbwwaawaaa#","#aabbwwaaakaa#","#abbawwbaaaaab#","#a#bbwwbbwwwb#","## ####www###","      #bb#","       ##"};
 static Color C(int c){return Color.FromArgb(c>>16,(c>>8)&255,c&255);}
 static Bitmap Sprite(int a,int b){Bitmap img=new Bitmap(16,10);for(int y=0;y<10;y++)for(int x=0;x<art[y].Length;x++){char c=art[y][x];if(c!=' ')img.SetPixel(x,y,C(c=='a'?a:c=='b'?b:c=='w'?0xfff8df:0x201936));}return img;}
 // App icon: the clownfish on a rounded teal tile, one frame per common size so the tray, title bar and taskbar stay crisp.
 static byte[] MakeIcon(){
  int[] sizes={16,20,24,32,40,48,64,128,256};var frames=new List<byte[]>();
  foreach(int size in sizes){
   using(var bmp=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
    using(var g=Graphics.FromImage(bmp)){
     g.SmoothingMode=SmoothingMode.AntiAlias;var tile=new Rectangle(0,0,size-1,size-1);int d=Math.Max(2,size/5)*2;var path=new GraphicsPath();
     path.AddArc(tile.X,tile.Y,d,d,180,90);path.AddArc(tile.Right-d,tile.Y,d,d,270,90);path.AddArc(tile.Right-d,tile.Bottom-d,d,d,0,90);path.AddArc(tile.X,tile.Bottom-d,d,d,90,90);path.CloseFigure();
     using(var brush=new LinearGradientBrush(new Point(0,0),new Point(0,size),C(0x1b96b1),C(0x0e6c88)))g.FillPath(brush,path);path.Dispose();
     g.SmoothingMode=SmoothingMode.None;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
     int scale=Math.Max(1,size/16);using(var fish=Sprite(0xff9932,0xde4734))g.DrawImage(fish,new Rectangle((size-16*scale)/2,(size-10*scale)/2,16*scale,10*scale));
    }
    if(size==256){using(var ms=new MemoryStream()){bmp.Save(ms,System.Drawing.Imaging.ImageFormat.Png);frames.Add(ms.ToArray());}}else frames.Add(Dib(bmp));
   }
  }
  using(var ms=new MemoryStream()){
   using(var w=new BinaryWriter(ms)){
    w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)frames.Count);int offset=6+16*frames.Count;
    for(int i=0;i<frames.Count;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(frames[i].Length);w.Write(offset);offset+=frames[i].Length;}
    foreach(var f in frames)w.Write(f);
   }
   return ms.ToArray();
  }
 }
 // An icon frame as a 32-bit DIB with an AND mask, the layout .ico uses for sizes under 256.
 static byte[] Dib(Bitmap bmp){
  int w=bmp.Width,h=bmp.Height,maskRow=(w+31)/32*4;var pixels=new byte[w*h*4];
  var data=bmp.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  try{System.Runtime.InteropServices.Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{bmp.UnlockBits(data);}
  using(var ms=new MemoryStream()){
   using(var o=new BinaryWriter(ms)){
    o.Write(40);o.Write(w);o.Write(h*2);o.Write((ushort)1);o.Write((ushort)32);o.Write(0);o.Write(w*h*4+maskRow*h);o.Write(0);o.Write(0);o.Write(0);o.Write(0);
    for(int y=h-1;y>=0;y--)o.Write(pixels,y*w*4,w*4);
    for(int y=h-1;y>=0;y--){var row=new byte[maskRow];for(int x=0;x<w;x++)if(pixels[(y*w+x)*4+3]==0)row[x/8]|=(byte)(0x80>>(x%8));o.Write(row);}
   }
   return ms.ToArray();
  }
 }
 Bitmap[] sprites={Sprite(0xff9932,0xde4734),Sprite(0xff8ec3,0xd34578),Sprite(0x75ebff,0x5062ec),Sprite(0xffe962,0xf38734)};
 Bitmap scene=new Bitmap(164,104),frame=new Bitmap(164,104);Graphics g;Random rng=new Random(88);Timer clock=new Timer();long fed;double t;Point drag;bool moving,hidden;Point mouse;
  // Stable identity comes from the saved creation number, not the display order.
 sealed class Look {
  public readonly double scale,tempo;
  readonly int warm,bright,dx,dy;
  readonly Point[] marks;
  readonly Dictionary<Bitmap,Bitmap> frames=new Dictionary<Bitmap,Bitmap>();
  public Veil veil;
  public Look(int id,int kind){
   var random=new Random(unchecked(id*1103515245+kind*7919));
   scale=kind==9?1:.95+random.NextDouble()*.10;tempo=.88+.24*((id*.618033988749895+kind*.137)%1);
   warm=random.Next(-10,11);bright=random.Next(-7,8);dx=random.Next(-2,3);dy=random.Next(-1,2);
   marks=new Point[random.Next(2,6)];for(int j=0;j<marks.Length;j++)marks[j]=new Point(random.Next(19,33),random.Next(18,23));
  }
  static int Clamp(int c){return Math.Min(255,Math.Max(0,c));}
  public Bitmap Apply(Bitmap src,int kind){
   Bitmap img;if(frames.TryGetValue(src,out img))return img;
   img=new Bitmap(src.Width,src.Height);int unit=src.Width==104?2:1;
   for(int y=0;y<src.Height;y++)for(int x=0;x<src.Width;x++){
    var col=src.GetPixel(x,y);if(col.A==0)continue;
    int u=x/unit,v=y/unit;
    if(src.Width>=52&&kind!=9&&u>=17&&u<=31&&v>=16&&v<=24&&col.R+col.G+col.B>135){
     int sx=x+dx*unit,sy=y+dy*unit;var other=src.GetPixel(sx,sy);
     if(other.A==255&&other.R+other.G+other.B>135&&v<23&&(kind==0||kind==1||kind==5||kind==8||kind==10||kind==15))col=other;
     foreach(var spot in marks)if(u==spot.X&&v==spot.Y){col=Light(col,kind==1||kind==5||kind==10||kind==13?24:12);break;}
    }
    if(col.R+col.G+col.B>150)col=Color.FromArgb(col.A,Clamp(col.R+bright+warm),Clamp(col.G+bright),Clamp(col.B+bright-warm));
    img.SetPixel(x,y,col);
   }
   frames.Add(src,img);return img;
  }
  public void TintTiny(Bitmap img){for(int y=0;y<img.Height;y++)for(int x=0;x<img.Width;x++){var c=img.GetPixel(x,y);if(c.A!=0&&c.R+c.G+c.B>150)img.SetPixel(x,y,Color.FromArgb(Clamp(c.R+bright+warm),Clamp(c.G+bright),Clamp(c.B+bright-warm)));}} public readonly Bitmap[] mini=new Bitmap[28];
  public void Release(){foreach(var img in frames.Values)img.Dispose();frames.Clear();foreach(var img in mini)if(img!=null)img.Dispose();if(veil!=null)veil.Release();}
 }
 class Dot{public Look look;public string nickname="";public int kind,number;public long since,died;public bool lost;public double until,rest,power,pitch;public double x,y,u,v,vx,vy;public int side=1;public double beat;public bool entering,splashed;public double entryVy,entryVx;public Dot(int a,int b){x=a;y=b;}}
 // A starved fish floats in the tank until netted out; only then is it buried here. The entry owns a fresh Look seeded by the fish's number.
 sealed class Ghost{public readonly int kind,number;public readonly long since,died;public readonly string nickname;public readonly Look look;
  public Ghost(int kind,long since,int number,long died,string nickname){this.kind=kind;this.since=since;this.number=number;this.died=died;this.nickname=nickname;look=new Look(number,kind);}}
 // Netting plays out in the tank before the fish leave: a baited hook for one live fish, a net for a corpse or a
 // batch, and a surface sweep for several corpses. One plays at a time; the rest wait in line. Clock is in step units.
 sealed class Scoop{
  public const int Hook=0,Net=1,Sweep=2;
  readonly Tank t;public readonly int mode;public readonly List<Dot> targets,caught=new List<Dot>();
  public double x,y,sx,sy,w,h,baseX,clock,hold;int step;bool dipped,nibbled,splashed,lure;double ripple=-1;readonly List<double[]> spray=new List<double[]>();
  public Scoop(Tank tank,int kind,List<Dot> list){t=tank;mode=kind;targets=list;}
  public bool Done{get{return step==3;}}
  static double Ease(double k){k=Math.Max(0,Math.Min(1,k));return k*k*(3-2*k);}
  void Next(int s){step=s;clock=0;}
  void Spit(double px,double py,int count,double speed){for(int k=0;k<count;k++){double angle=-Math.PI/2+(t.routes.NextDouble()-.5)*2.2,v=speed*(.6+t.routes.NextDouble()*.8);spray.Add(new double[]{px,py,Math.Cos(angle)*v,Math.Sin(angle)*v,14+t.routes.NextDouble()*8});}}
  public bool Begin(){
   targets.RemoveAll(p=>!t.fish.Contains(p));if(targets.Count==0)return false;
   if(mode==Hook){Dot p=targets[0];x=Math.Max(20,Math.Min(144,p.x+(p.x<82?45:-45)));sy=Math.Max(22,Math.Min(70,p.y));}
   else if(mode==Net){double cx=0,cy=0;foreach(var p in targets){cx+=p.x;cy+=p.y;}cx/=targets.Count;cy/=targets.Count;x=Math.Max(24,Math.Min(140,cx));sy=targets.Count==1?Math.Max(11,targets[0].y-1):Math.Max(30,Math.Min(70,cy));w=Math.Min(12,targets.Count*2.0);h=Math.Min(6,targets.Count);}
   else{double rx=-999,lx=999;foreach(var p in targets){rx=Math.Max(rx,p.x);lx=Math.Min(lx,p.x);}x=rx+2;sx=lx-6;sy=12;w=Math.Min(12,targets.Count*1.5);h=Math.Min(6,targets.Count);}
   if(targets.Exists(p=>p.kind==9))t.goldMeal=null;lure=mode==Net&&!targets[0].lost;step=0;clock=0;y=-14;baseX=x;return true;
  }
  public void Tick(double dt){
   clock+=dt;if(ripple>=0){ripple+=dt;if(ripple>20)ripple=-1;}
   for(int k=spray.Count-1;k>=0;k--){var s=spray[k];s[0]+=s[2]*dt;s[1]+=s[3]*dt;s[3]+=.06*dt;s[4]-=dt;if(s[4]<=0)spray.RemoveAt(k);}
   if(mode==Hook){
    if(step==0){y=-10+(sy+10)*Ease(clock/40);if(!dipped&&y>=7){dipped=true;ripple=0;}if(clock>=40)Next(1);}
    else if(step==1){
     // The hook hangs still while the fish comes over; it hesitates a beat before the bite.
     y=sy;x=baseX;
     Dot p=targets[0];double dx=x-p.x,dy=y+1-p.y;if(!nibbled&&dx*dx+dy*dy<144){nibbled=true;hold=clock+14;}
     if((dx*dx+dy*dy<25&&clock>=hold)||clock>=130){caught.Add(p);Spit(x,y,3,.35);Next(2);}
    }
    else if(step==2){
     // Hoisted straight up; it leaves the surface in a spray.
     double k=Math.Min(1,clock/60);y=sy-(sy+16)*k*k;x=baseX;
     if(!splashed&&y<7){splashed=true;Spit(x,7,9,.7);ripple=0;}
     if(clock>=60)Next(3);
    }
   }else if(mode==Net){
    if(step==0){y=-14+(sy+14)*Ease(clock/40);if(!dipped&&y>=7){dipped=true;ripple=0;}if(clock>=40)Next(1);}
    else if(step==1){
     if(targets[0].lost){caught.AddRange(targets);Next(2);return;}
     bool all=true;foreach(var p in targets){double dx=x-p.x,dy=sy-1-p.y;if(dx*dx+dy*dy>64)all=false;}
     if(all||clock>=150){caught.AddRange(targets);Next(2);}
    }
    else if(step==2){double k=Math.Min(1,clock/45);y=sy-(sy+20)*k*k;if(!splashed&&y<7){splashed=true;Spit(x,7,6,.5);ripple=0;}if(clock>=45)Next(3);}
   }else{
    if(step==0){y=-14+(sy+14)*Ease(clock/30);if(!dipped&&y>=7){dipped=true;ripple=0;}if(clock>=30)Next(1);}
    else if(step==1){x-=.5*dt;foreach(var p in targets)if(!caught.Contains(p)&&x<=p.x+5)caught.Add(p);if(x<=sx)Next(2);}
    else if(step==2){double k=Math.Min(1,clock/40);y=sy-(sy+20)*k*k;if(!splashed&&y<7){splashed=true;Spit(x,7,6,.5);ripple=0;}if(clock>=40)Next(3);}
   }
  }
  // True when the scoop owns this fish this frame, so the normal swim logic must skip it.
  public bool Drive(Dot p,double dt){
   if(!targets.Contains(p))return false;
   if(caught.Contains(p)){Place(p,dt);return true;}
   if(p.lost)return true; // a corpse waits where it floats until the net reaches it
   if(step<1)return false;
   if(mode==Hook){
    if(step==1&&nibbled&&clock<hold){double blend=1-Math.Exp(-dt*.5);p.vx-=p.vx*blend;p.vy-=p.vy*blend;p.x+=p.vx*dt;p.y+=p.vy*dt;p.beat+=dt*p.look.tempo*.08;return true;}
    t.Pull(p,x,y+1,dt);return true;
   }
   if(mode==Net)t.Pull(p,x,sy-1,dt);else return false;return true;
  }
  void Place(Dot p,double dt){
   p.vx=p.vy=0;
   if(mode==Hook){
    int reach=p.kind==9?24:7;double k=Math.Min(1,clock/60);bool fight=k<.6;
    p.x=x-p.side*reach;p.y=y+(p.kind==9?4:1);
    if(p.kind==9){t.facing=p.side;t.turnAge=80;t.tailTime+=dt*p.look.tempo*(fight?.3:.08);}else p.beat+=dt*p.look.tempo*(fight?.45:.1);
    return;
   }
   int i=caught.IndexOf(p);p.x=x+(i%3-1)*(4+w/3);p.y=y+2+(i/3)*2.5;
  }
  public void Draw(){
   if(mode==Hook){
    int hx=(int)Math.Round(x),hy=(int)Math.Round(y);if(hy>11)t.B(hx,7,1,hy-11,0xeef6ff);
    t.B(hx,hy-4,1,4,0xc8d0dc);t.B(hx,hy,1,1,0xc8d0dc);t.B(hx+1,hy+1,1,1,0xc8d0dc);t.B(hx+2,hy+1,1,1,0xc8d0dc);t.B(hx+3,hy,1,1,0xc8d0dc);t.B(hx+3,hy-1,1,1,0xc8d0dc);
    if(step<2){t.B(hx-1,hy-1,3,2,0xf89940);t.B(hx-1,hy-1,1,1,0xffefa8);}
   }else{
    int nx=(int)Math.Round(x),ny=(int)Math.Round(y),hw=8+(int)Math.Round(w),depth=9+(int)Math.Round(h)+(mode==Sweep?4:0);
    if(ny>12)t.B(nx,7,1,ny-12,0x8a5a3c);
    t.B(nx-hw,ny-5,hw*2+1,1,0xe4f2f6);
    t.B(nx-hw,ny-4,1,depth,0xbfe6ee);t.B(nx+hw,ny-4,1,depth,0xbfe6ee);t.B(nx-hw+1,ny-4+depth,hw*2-1,1,0xbfe6ee);
    // Live fish are lured into the net with a few pellets, gone once the catch is made.
    if(lure&&step<2){foreach(int[] pellet in new[]{new[]{nx-5,ny-1},new[]{nx+2,ny+1},new[]{nx-1,ny+3}}){t.B(pellet[0],pellet[1],2,3,0x903e2c);t.B(pellet[0],pellet[1],2,2,0xffab33);t.B(pellet[0],pellet[1],1,1,0xffef9a);}}
    for(int k=3;k<hw;k+=4){t.B(nx-k,ny-3,1,depth-1,0xa9d8e2);t.B(nx+k,ny-3,1,depth-1,0xa9d8e2);}
    t.B(nx-hw+1,ny-1,hw*2-1,1,0xa9d8e2);t.B(nx-hw+2,ny+2,hw*2-3,1,0xa9d8e2);
   }
   if(ripple>=0){int cx=(int)Math.Round(x),r=(int)Math.Round(ripple*.9);if(r>1){t.B(cx-r-2,7,2,1,0xdff6ff);t.B(cx+r,7,2,1,0xdff6ff);}}
   foreach(var s in spray)t.B((int)Math.Round(s[0]),(int)Math.Round(s[1]),1,1,0xffffff);
  }
 }
  const int CapacityUnits=20; // One unit is half a slot.
 static int Units(int kind){return kind==2||kind==5||kind==7||kind==11?1:2;}
 static string Cost(int kind){return Units(kind)==1?"0.5\u683c":"1\u683c";}
 int UsedUnits(){int used=0;foreach(var p in fish)used+=Units(p.kind);return used;}
 readonly List<Dot> fish=new List<Dot>();
 readonly List<Ghost> ghosts=new List<Ghost>();
 Scoop scoop;readonly List<Scoop> queue=new List<Scoop>();
 string stockPath=Path.Combine(dir,"stock-v1.txt"),gravePath=Path.Combine(dir,"grave-v1.txt");
 int nextId=1;
 bool Schooling(int kind){return kind==2||kind==7||kind==11||kind==13||kind==15;}
 Dot CreateFish(int kind,long since,int id){
  int n=fish.Count;return new Dot(24+38*(n%4)+routes.Next(-4,5),kind==13?77:18+14*(n/4)+routes.Next(-5,6)){kind=kind,since=since,number=id,look=new Look(id,kind),side=id%2==0?1:-1,beat=id*.73};
 }
 void InsertGrouped(Dot member){int last=fish.FindLastIndex(p=>p.kind==member.kind);fish.Insert(last<0?fish.Count:last+1,member);} void LoadStock(){
  if(!File.Exists(stockPath)){for(int j=0;j<10;j++)fish.Add(CreateFish(j,fed,nextId++));StoreStock();}
  else{var lines=File.ReadAllLines(stockPath);nextId=int.Parse(lines[0]);for(int j=1;j<lines.Length;j++){
   var row=lines[j].Split(new[]{','},5);int kind=int.Parse(row[0]);if(kind<0||kind>=N||!CanAdd(kind))throw new InvalidDataException(stockPath);
   var p=CreateFish(kind,long.Parse(row[1]),int.Parse(row[2]));p.lost=row[3]!="0";if(p.lost&&row[3]!="1")p.died=long.Parse(row[3]);if(row.Length==5)p.nickname=row[4];InsertGrouped(p);
  }}
  // Corpses saved before death times were recorded get their estimated hour.
  long now=DateTime.UtcNow.Ticks;foreach(var p in fish)if(p.lost&&p.died==0)p.died=DeathTime(p,now);
  Expire();for(int j=0;j<fish.Count;j++)if(fish[j].lost){fish[j].y=13+11*(j/8);fish[j].x=12+20*(j%8);}
 }
 void StoreStock(){
  // Lost column: 0 alive, 1 dead with no recorded hour, otherwise the death ticks.
  var rows=new List<string>{nextId.ToString()};foreach(var p in fish)rows.Add(p.kind+","+p.since+","+p.number+","+(p.lost?(p.died>0?p.died.ToString():"1"):"0")+","+p.nickname);
  string tmp=stockPath+".tmp";File.WriteAllLines(tmp,rows);if(File.Exists(stockPath))File.Replace(tmp,stockPath,null);else File.Move(tmp,stockPath);
 }
 // A fish starves 96 hours after the later of its arrival and the last meal; that instant is its death time.
 long DeathTime(Dot p,long now){return Math.Min(now,Math.Max(fed,p.since)+Hunger(p.kind));}
 bool Bury(Dot p){if(ghosts.Exists(q=>q.number==p.number))return false;ghosts.Add(new Ghost(p.kind,p.since,p.number,p.died,p.nickname));return true;}
 void LoadGrave(){
  if(!File.Exists(gravePath))return;
  try{foreach(var line in File.ReadAllLines(gravePath)){var row=line.Split(new[]{','},5);int kind,number;long since,died;
   if(row.Length<4||!int.TryParse(row[0],out kind)||kind<0||kind>=N||!long.TryParse(row[1],out since)||!int.TryParse(row[2],out number)||!long.TryParse(row[3],out died))continue;
   ghosts.Add(new Ghost(kind,since,number,died,row.Length==5?row[4]:""));}}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void StoreGrave(){
  var rows=new List<string>();foreach(var q in ghosts)rows.Add(q.kind+","+q.since+","+q.number+","+q.died+","+q.nickname);
  string tmp=gravePath+".tmp";File.WriteAllLines(tmp,rows);if(File.Exists(gravePath))File.Replace(tmp,gravePath,null);else File.Move(tmp,gravePath);
 }
 void Expire(){long now=DateTime.UtcNow.Ticks;bool changed=false;foreach(var p in fish)if(!p.lost&&now-Math.Max(fed,p.since)>=Hunger(p.kind)){p.lost=true;p.died=DeathTime(p,now);changed=true;if(p.kind==9)goldMeal=null;}if(changed){StoreStock();if(dead)food.Clear();}}
 bool CanAdd(int kind){return UsedUnits()+Units(kind)<=CapacityUnits&&(kind!=9||!fish.Exists(p=>p.kind==9));}
  int Room(int kind){return CanAdd(kind)?(kind==9?1:(CapacityUnits-UsedUnits())/Units(kind)):0;}
 bool AddMany(int kind,string[] nick){
  if(nick.Length<1||nick.Length>Room(kind))return false;
  foreach(var text in nick)if(text.Length>8)return false;
  Expire();int slot=0;foreach(var text in nick){var p=CreateFish(kind,DateTime.UtcNow.Ticks,nextId++);p.nickname=text.Trim();
   // New fish drop in from above the rim one after another and splash as they cross the surface.
   p.x=kind==9?routes.Next(35,130):routes.Next(16,149);p.y=-10-10*slot++;p.v=routes.Next(20,71);p.entering=true;p.splashed=false;p.entryVy=0;p.entryVx=(routes.NextDouble()-.5)*.5;
   InsertGrouped(p);}
  if(kind==9){turnAge=80;goldLeg=0;goldDepthTime=0;}StoreStock();if(wall!=null&&air==null)UpdateAir();Invalidate();return true;
 }
 // Entry animation: a short fall, a splash at the surface, then a glide down to depth; drops and rings fade on their own.
 readonly List<double[]> drops=new List<double[]>();readonly List<double[]> rings=new List<double[]>();
 void Splash(double x,int size){
  rings.Add(new[]{x,0.0});int n=12*size+6;
  for(int k=0;k<n;k++){double a=-Math.PI/2+(rng.NextDouble()-.5)*1.8,v=(.8+rng.NextDouble()*.6)*size;drops.Add(new[]{x+(rng.NextDouble()-.5)*(4.0+size*2),7.0,Math.Cos(a)*v,Math.Sin(a)*v,16+rng.NextDouble()*10});}
 }
 void UpdateSplashes(double dt){
  for(int k=rings.Count-1;k>=0;k--){rings[k][1]+=dt;if(rings[k][1]>20)rings.RemoveAt(k);}
  for(int k=drops.Count-1;k>=0;k--){var s=drops[k];s[0]+=s[2]*dt;s[1]+=s[3]*dt;s[3]+=.08*dt;s[4]-=dt;if(s[4]<=0||s[1]>8)drops.RemoveAt(k);}
 }
 void DrawSplashes(){
  // A white flash where the fish broke the surface, then two dashes running outward along the water line.
  foreach(var r in rings){int cx=(int)Math.Round(r[0]),rad=(int)Math.Round(r[1]*1.1);if(r[1]<3)B(cx-4,6,9,2,0xffffff);else if(rad>1){B(cx-rad-2,6,2,2,0xffffff);B(cx+rad,6,2,2,0xffffff);}}
  foreach(var s in drops)B((int)Math.Round(s[0]),(int)Math.Round(s[1]),1,1,(int)Math.Round(s[4])%3==0?0xdff6ff:0xffffff);
 }
 void Enter(Dot p,double dt){
  p.entryVy+=dt*(p.y<7?.08:(.45-p.entryVy)*.12);
  p.y+=p.entryVy*dt;p.x=Math.Max(11,Math.Min(153,p.x+p.entryVx*dt));
  if(!p.splashed&&p.y>=7){p.splashed=true;Splash(p.x,p.kind==9?2:1);}
  if(p.y>=7&&p.y>=p.v){p.entering=false;p.vx=p.entryVx;p.vy=0;p.u=0;p.until=0;p.y=Math.Max(13,p.y);if(p.kind==9){facing=p.side;turnAge=80;goldDepthTime=0;}}
 }
 void RemoveMany(List<Dot> selected){
  if(selected.Count==0)return;bool buried=false;foreach(var p in selected){if(p.lost)buried|=Bury(p);p.look.Release();}fish.RemoveAll(p=>selected.Contains(p));if(!fish.Exists(p=>p.kind==9))goldMeal=null;
  if(fish.Count==0){food.Clear();HideArrow(false);}StoreStock();if(buried)StoreGrave();Invalidate();
 }
 bool Scooping(Dot p){return scoop!=null&&scoop.targets.Contains(p)||queue.Exists(s=>s.targets.Contains(p));}
 // Hidden tank (no clock running) skips the show; otherwise the fish leave only when their scoop finishes.
 void Schedule(List<Dot> selected){
  if(selected.Count==0)return;if(!Visible&&wall==null){RemoveMany(selected);return;}
  var alive=selected.FindAll(p=>!p.lost);var dead=selected.FindAll(p=>p.lost);
  if(selected.Count==1)queue.Add(new Scoop(this,alive.Count==1?Scoop.Hook:Scoop.Net,selected));
  else{if(alive.Count>0)queue.Add(new Scoop(this,Scoop.Net,alive));if(dead.Count>0)queue.Add(new Scoop(this,Scoop.Sweep,dead));}
  Pump();
 }
 void Pump(){while(scoop==null&&queue.Count>0){var next=queue[0];queue.RemoveAt(0);if(next.Begin())scoop=next;}}
 void Advance(double dt){
  if(scoop==null)return;scoop.Tick(dt);if(!scoop.Done)return;var taken=scoop.targets;scoop=null;RemoveMany(taken);Pump();
 }
 // Swim toward a point the way a fish chases food, without eating it; used by scoops.
 void Pull(Dot p,double tx,double ty,double dt){
  double dx=tx-p.x,dy=ty-p.y,speed=p.look.tempo*1.6/Math.Max(1,Math.Sqrt(dx*dx+dy*dy)),blend=1-Math.Exp(-dt*.55);
  p.beat+=dt*p.look.tempo*(.17+.05*pace[p.kind]+.12*Math.Min(1,Math.Sqrt(p.vx*p.vx+p.vy*p.vy)));p.vx+=(dx*speed-p.vx)*blend;p.vy+=(dy*speed-p.vy)*blend;
  if(Math.Abs(p.vx)>.09)p.side=Math.Sign(p.vx);if(p.kind==9){facing=p.side;turnAge=80;tailTime+=dt*p.look.tempo*.1;}
  p.x=Math.Max(11,Math.Min(153,p.x+p.vx*dt));p.y=Math.Max(13,Math.Min(88,p.y+p.vy*dt));
 }
 // ---- dialogs, Windows 11 style ----------------------------------------------------------------------------
 // Dialogs are sized in logical pixels too; the chrome, cards and buttons match the settings window.
 Form DialogWindow(string title,int w,int h){
  Ui.EnsureScale(this);
  return new Form{Text=title,Icon=Icon,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(Ui.px(w),Ui.px(h)),ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.None,BackColor=Ui.C(0xf3,0xf3,0xf3),ForeColor=Ui.C(0x1a,0x1a,0x1a),Font=Ui.Font(14,FontStyle.Regular),KeyPreview=true};
 }
 // [取消] [okText] at the bottom right. Escape is always 取消; Enter confirms only where enterOk.
 Button DialogButtons(Form d,string okText,bool enterOk){
  var row=new Panel{Height=Ui.px(32),Width=Ui.px(300),BackColor=d.BackColor};
  var ok=Cmd(okText,true,Color.Black);ok.DialogResult=DialogResult.OK;var cancel=Cmd("取消",false,Ui.C(0x1a,0x1a,0x1a));cancel.DialogResult=DialogResult.Cancel;
  row.Controls.Add(ok);row.Controls.Add(cancel);d.Controls.Add(row);d.CancelButton=cancel;if(enterOk)d.AcceptButton=ok;
  // Placed by hand: a FlowLayoutPanel would not shrink below its default height.
  Action place=delegate{int w=ok.Width+Ui.px(12)+cancel.Width;row.Width=w;cancel.Top=ok.Top=0;cancel.Left=0;ok.Left=w-ok.Width;row.Left=d.ClientSize.Width-w-Ui.px(24);row.Top=d.ClientSize.Height-Ui.px(20)-row.Height;};
  ok.Resize+=delegate{place();};cancel.Resize+=delegate{place();};d.ClientSizeChanged+=delegate{place();};place();return ok;
 }
 // Text input: a borderless box inside a hairline frame that turns accent when focused.
 Panel Field(int width,out TextBox box){
  var p=new Panel{Width=Ui.px(width),Height=Ui.px(36),BackColor=Color.White};
  box=new TextBox{BorderStyle=BorderStyle.None,Font=Ui.Font(14,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),BackColor=Color.White,MaxLength=8,AutoSize=false};
  int th=TextRenderer.MeasureText("Ag",box.Font).Height;box.Bounds=new Rectangle(Ui.px(10),(p.Height-th)/2,p.Width-Ui.px(20),th);
  var edit=box;box.GotFocus+=delegate{p.Invalidate();};box.LostFocus+=delegate{p.Invalidate();};
  p.Paint+=(s,e)=>{using(var pen=new Pen(edit.Focused?Ui.C(0x21,0x65,0x78):Ui.C(0xd5,0xd5,0xd5)))e.Graphics.DrawPath(pen,Ui.Rounded(new Rectangle(0,0,p.Width-1,p.Height-1),Ui.px(6)));};
  p.Resize+=delegate{using(var path=Ui.Rounded(new Rectangle(0,0,p.Width,p.Height),Ui.px(6)))p.Region=new Region(path);};
  p.Controls.Add(box);return p;
 }
 // A card at a fixed spot (dialogs do not resize). x, y, w in pixels.
 Card PlaceCard(Form d,int x,int y,int w,params Control[] rows){var c=CardOf(rows);c.Bounds=new Rectangle(x,y,w,c.Height);d.Controls.Add(c);return c;}
 // A card whose rows may outnumber the space: the host scrolls. All in pixels.
 Panel ScrollingCard(Form d,int x,int y,int w,int h,out Card card){
  var host=new Panel{Location=new Point(x,y),Width=w,Height=h,AutoScroll=true,BackColor=d.BackColor};d.Controls.Add(host);
  card=new Card();var sheet=card;host.Controls.Add(card);
  // The card is narrowed by the scrollbar width whenever the rows overflow, so no horizontal scrollbar ever appears.
  Action fit=delegate{sheet.Width=Math.Max(50,host.Width-(sheet.Height>host.Height?SystemInformation.VerticalScrollBarWidth:0));};
  sheet.Resize+=delegate{fit();};host.Resize+=delegate{fit();};d.Shown+=delegate{fit();sheet.Relayout();};fit();return host;
 }
 int AddDialog(string[] names){
  int initial=-1;for(int i=0;i<N;i++)if(initial<0&&CanAdd(i))initial=i;if(initial<0)return -1;
  using(var d=DialogWindow("放入鱼缸",560,560)){
   var ok=DialogButtons(d,"放入鱼缸 (1)",true);
   var choose=new DropList();var items=new string[N];for(int i=0;i<N;i++)items[i]=names[i]+"      "+Cost(i)+(Schooling(i)?"      群游":"");choose.Items=items;
   var qty=new Stepper{Minimum=1,Maximum=20};var max=Cmd("最大",false,Ui.C(0x1a,0x1a,0x1a));max.MinimumSize=new Size(Ui.px(64),Ui.px(32));
   var qtyBox=new Panel{Width=Ui.px(230),Height=Ui.px(36),BackColor=Color.White};qty.Location=new Point(0,Ui.px(2));max.Location=new Point(Ui.px(130),Ui.px(2));qtyBox.Controls.Add(qty);qtyBox.Controls.Add(max);
   var roomRow=Row("","最多可放入",null);var roomText=(Label)roomRow.Controls[0];
   var c1=PlaceCard(d,Ui.px(24),Ui.px(20),Ui.px(512),Row("品种","",choose),Row("数量","",qtyBox),roomRow);
   d.Controls.Add(new Label{Text="备注名（选填，默认按品种编号，每条最多 8 个字）",Font=Ui.Font(12,FontStyle.Regular),ForeColor=Ui.C(0x62,0x62,0x62),AutoSize=true,BackColor=d.BackColor,Location=new Point(Ui.px(24),c1.Bottom+Ui.px(14))});
   Card nick;ScrollingCard(d,Ui.px(24),c1.Bottom+Ui.px(44),Ui.px(512),d.ClientSize.Height-Ui.px(76)-(c1.Bottom+Ui.px(44)),out nick);
   var inputs=new TextBox[CapacityUnits];var labels=new Label[CapacityUnits];var rows=new Panel[CapacityUnits];
   for(int i=0;i<CapacityUnits;i++){
    var row=new Panel{Height=Ui.px(44),Width=Ui.px(512),BackColor=Color.White};TextBox box;var field=Field(240,out box);inputs[i]=box;rows[i]=row;
    field.Anchor=AnchorStyles.Top|AnchorStyles.Right;field.Location=new Point(row.Width-field.Width,Ui.px(4));
    labels[i]=new Label{Font=Ui.Font(13,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(Ui.px(16),Ui.px(4),row.Width-field.Width-Ui.px(32),Ui.px(36)),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
    row.Controls.Add(labels[i]);row.Controls.Add(field);nick.Controls.Add(row);
   }
   nick.Relayout();
   Action refresh=delegate{
    int k=choose.SelectedIndex;if(k<0)return;int room=Room(k),n=room==0?0:qty.Value;int start=fish.FindAll(p=>p.kind==k).Count;
    qty.Maximum=Math.Max(1,room);qty.Enabled=max.Enabled=room>0;
    for(int i=0;i<CapacityUnits;i++){labels[i].Text=names[k]+" #"+(start+i+1);rows[i].Visible=i<n;}
    nick.Relayout();ok.Text="放入鱼缸 ("+n+")";ok.Enabled=room>0;
    roomText.Text=room==0?(k==9&&fish.Exists(p=>p.kind==9)?"龙鱼限 1 条":"剩余容量不足"):"最多可放入 "+room+" 条，本次占用 "+(n*Units(k)/2.0).ToString("0.#")+" 格";
   };
   choose.SelectedIndexChanged+=delegate{foreach(var field in inputs)field.Clear();qty.Value=1;refresh();};qty.ValueChanged+=delegate{refresh();};max.Click+=delegate{qty.Value=qty.Maximum;};
   choose.SelectedIndex=initial;d.Shown+=delegate{choose.Focus();};
   if(d.ShowDialog(prefs)!=DialogResult.OK)return -1;
   var given=new string[qty.Value];for(int i=0;i<given.Length;i++)given[i]=inputs[i].Text;
   return AddMany(choose.SelectedIndex,given)?choose.SelectedIndex:-1;
  }
 }
 void NetDialog(string[] names){
  Expire();using(var d=DialogWindow("批量捞出",560,520)){
   var ok=DialogButtons(d,"确认捞出 (0)",false);
   var members=fish.FindAll(p=>!Scooping(p));var kinds=new List<int>();var counts=new int[N];var kindNames=new List<string>();
   foreach(var p in members)if(!kinds.Contains(p.kind)){kinds.Add(p.kind);kindNames.Add(names[p.kind]);}
   var choose=new DropList{Width=Ui.px(180)};choose.Items=kindNames.ToArray();
   var bar=new FlowLayoutPanel{Location=new Point(Ui.px(24),Ui.px(20)),AutoSize=true,WrapContents=false,BackColor=d.BackColor,Padding=new Padding(0),Margin=new Padding(0)};
   var same=Cmd("选中同种",false,Ui.C(0x1a,0x1a,0x1a));var dead=Cmd("已死亡",false,Ui.C(0x1a,0x1a,0x1a));var all=Cmd("全选",false,Ui.C(0x1a,0x1a,0x1a));
   bar.Controls.Add(choose);bar.Controls.Add(same);bar.Controls.Add(dead);bar.Controls.Add(all);d.Controls.Add(bar);
   Card card;ScrollingCard(d,Ui.px(24),Ui.px(72),Ui.px(512),d.ClientSize.Height-Ui.px(72)-Ui.px(76),out card);
   var checks=new CheckRow[members.Count];
   for(int i=0;i<members.Count;i++){var p=members[i];checks[i]=new CheckRow{Text=names[p.kind]+" #"+(++counts[p.kind])+"      "+p.nickname+(p.lost?"      已死亡":""),Danger=p.lost};card.Controls.Add(checks[i]);}
   card.Relayout();
   Action refresh=delegate{int n=0;foreach(var c in checks)if(c.Checked)n++;ok.Enabled=n>0;ok.Text="确认捞出 ("+n+")";all.Text=n==members.Count&&n>0?"取消全选":"全选";};
   foreach(var c in checks)c.CheckedChanged+=delegate{refresh();};
   Action<Predicate<Dot>> mark=match=>{for(int i=0;i<members.Count;i++)checks[i].Checked=match(members[i]);};
   same.Click+=delegate{int k=choose.SelectedIndex;if(k>=0&&k<kinds.Count)mark(p=>p.kind==kinds[k]);};dead.Click+=delegate{mark(p=>p.lost);};
   all.Click+=delegate{bool check=false;foreach(var c in checks)check|=c.Checked==false;mark(p=>check);};
   if(kindNames.Count>0)choose.SelectedIndex=0;refresh();
   bool confirmed=false;ok.Click+=delegate{confirmed=true;};
   if(d.ShowDialog(prefs)!=DialogResult.OK||!confirmed)return;
   var selected=new List<Dot>();for(int i=0;i<members.Count;i++)if(checks[i].Checked)selected.Add(members[i]);Schedule(selected);
  }
 }
 // One fish, one confirmation; Enter and Escape both land on 取消.
 bool ConfirmScoop(Dot p,string[] names){
  string label=p.nickname.Length>0?"「"+p.nickname+"」":names[p.kind];
  using(var d=DialogWindow("捞出",460,240)){
   DialogButtons(d,"确认",false);
   var text=new Label{Text="确定要把"+label+"捞出鱼缸吗？\n"+(p.lost?"它已经死了，捞出后会安葬到鱼冢。":"活着捞出的小鱼不会进入鱼冢。"),Font=Ui.Font(14,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),Bounds=new Rectangle(Ui.px(16),Ui.px(16),Ui.px(380),Ui.px(70))};
   var row=new Panel{Height=Ui.px(86),Width=Ui.px(412),BackColor=Color.White};row.Controls.Add(text);
   PlaceCard(d,Ui.px(24),Ui.px(20),Ui.px(412),row);
   return d.ShowDialog(prefs)==DialogResult.OK;
  }
 }
 bool NameForm(int kind,Dot current,string[] names){
  if(current==null&&!CanAdd(kind))return false;
  int serial=1;foreach(var q in fish){if(q==current)break;if(q.kind==kind)serial++;}
  string fallback=names[kind]+" #"+serial;
  using(var d=DialogWindow(current==null?"放入鱼缸":"编辑鱼名",460,396)){
   var ok=DialogButtons(d,current==null?"放入鱼缸":"保存",true);
   var top=new Panel{Height=Ui.px(144),Width=Ui.px(412),BackColor=Color.White};
   var face=new Panel{Width=Ui.px(412),Height=Ui.px(110),BackColor=Color.White};face.Paint+=(s,e)=>PaintPortrait(e,face,kind,Ui.px(150),current==null?null:current.look,false);
   top.Controls.Add(face);top.Controls.Add(new Label{Text=fallback,Font=Ui.Font(14,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),TextAlign=ContentAlignment.MiddleCenter,Bounds=new Rectangle(0,Ui.px(110),Ui.px(412),Ui.px(32))});
   var edit=new Panel{Height=Ui.px(60),Width=Ui.px(412),BackColor=Color.White};
   edit.Controls.Add(new Label{Text="备注名",Font=Ui.Font(14,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(Ui.px(16),0,Ui.px(100),Ui.px(60))});
   TextBox input;var field=Field(260,out input);field.Location=new Point(Ui.px(412)-Ui.px(16)-field.Width,Ui.px(12));edit.Controls.Add(field);
   PlaceCard(d,Ui.px(24),Ui.px(20),Ui.px(412),top,edit,Row("","留空使用默认名称："+fallback,null));
   input.Text=current==null?"":current.nickname;
   Action check=delegate{ok.Enabled=input.Text.Length<=8;};input.TextChanged+=delegate{check();};check();
   d.Shown+=delegate{input.Focus();input.SelectAll();};
   if(d.ShowDialog(prefs)!=DialogResult.OK)return false;
   string value=input.Text.Replace("\r","").Replace("\n","").Trim();
   if(current==null)return AddMany(kind,new[]{value});
   current.nickname=value;StoreStock();return true;
  }
 }

 void FloatUp(Dot p,int slot,double dt){p.y=Math.Max(13+11*(slot/8),p.y-.45*dt);p.x+=(12+20*(slot%8)-p.x)*.04*dt;}
 void Shoal(Dot p,ref double vx,ref double vy){
  if(!Schooling(p.kind))return;int rank=0;Dot leader=null;
  foreach(var q in fish){if(q==p)break;if(q.kind==p.kind&&!q.lost){if(leader==null)leader=q;rank++;}}
  if(leader==null)return;
  // Followers trail in a loose band, not fixed slots: each weaves above and below the leader's depth on its own clock.
  int row=(rank+1)/2;double tempo=p.look.tempo;
  double tx=Math.Max(12,Math.Min(152,leader.x-leader.side*(9+row*6)+4*Math.Sin(t*.022*tempo+p.number*2.1)));
  double ty=Math.Max(15,Math.Min(82,leader.y+(7+row*1.3)*Math.Sin(t*.028*tempo+p.number*2.4)+3*Math.Sin(t*.047*tempo+p.number*.9)));
  double rhythm=1+(tempo-1)*.8+.065*Math.Sin(t*.066*tempo+p.number);vx=leader.vx*rhythm+(tx-p.x)*.047*tempo;vy=leader.vy*rhythm+(ty-p.y)*.055*tempo;
  foreach(var q in fish){if(q==p||q.lost||q.kind!=p.kind)continue;double x=p.x-q.x,y=p.y-q.y;if(x*x+y*y<64){vx+=x*.08;vy+=y*.08;}}
  double cap=Math.Max(1,Math.Sqrt(vx*vx+vy*vy)/(.75*pace[p.kind]*p.look.tempo));vx/=cap;vy/=cap;
 }
 List<Dot> food=new List<Dot>();
 // Days each kind survives without food: small schoolers burn fast, goldfish and arowana hold out for over a week.
 static readonly int[] survival={5,7,3,5,8,3,6,3,3,7,5,4,4,5,5,4};
 static long Hunger(int kind){return (long)survival[kind]*TimeSpan.TicksPerDay;}
 static string Span{get{int lo=99,hi=0;foreach(int d in survival){lo=Math.Min(lo,d);hi=Math.Max(hi,d);}return lo==hi?lo+" 天":lo+"～"+hi+" 天";}}
 bool Dead(long now,int kind){return now-fed>=Hunger(kind);}
 bool dead{get{return !fish.Exists(p=>!p.lost);}}
  readonly object saveLock=new object();long queuedMeal;bool writing;
 void SaveMeal(){
  while(true){long stamp;lock(saveLock){stamp=queuedMeal;}
   try{File.WriteAllText(save,stamp.ToString());}
   catch(IOException){System.Diagnostics.Trace.WriteLine("Meal save failed");}
   catch(UnauthorizedAccessException){System.Diagnostics.Trace.WriteLine("Meal save denied");}
   lock(saveLock){if(queuedMeal==stamp){writing=false;return;}}
  }
 }
 void Feed(){fed=DateTime.UtcNow.Ticks;lock(saveLock){queuedMeal=fed;if(writing)return;writing=true;new System.Threading.Thread(SaveMeal).Start();}}
 void Drop(int x){Expire();if(dead||!(wall==null?localFood:deskFood))return;Feed();for(int i=0;i<9;i++)food.Add(new Dot(Math.Max(11,Math.Min(153,x+rng.Next(-10,11))),rng.Next(1,8)));if(food.Count>90)food.RemoveRange(0,9);if(fish.Exists(q=>q.kind==9&&!q.lost)){goldMeal=food[food.Count-1];goldMeal.x=Math.Max(11,Math.Min(153,x));}}
  // Dragon: 216 pixels from tail edge to barbels. Offset the scale rows.
 readonly Bitmap[] gold=new Bitmap[10];
 Bitmap Arowana(int phase){
 if(gold[phase]!=null)return gold[phase];var img=new Bitmap(216,56);
 using(var ctx=Graphics.FromImage(img)){
 Action<int,int[]> fill=(color,q)=>{var pts=new Point[q.Length/2];for(int k=0;k<pts.Length;k++)pts[k]=new Point(q[2*k],q[2*k+1]);using(var brush=new SolidBrush(C(color)))ctx.FillPolygon(brush,pts);};
 Action<int,int,int,int,int> line=(x1,y1,x2,y2,color)=>{using(var pen=new Pen(C(color)))ctx.DrawLine(pen,x1,y1,x2,y2);};
 int pale=0xffefbd,umber=0x766451,ink=0x40343a;
 for(int x=0;x<43;x++){
 int h=(int)Math.Round(x<15?21*Math.Sqrt(1-Math.Pow((15-x)/15.0,2)):21-14*Math.Pow((x-15)/28.0,1.45));
 for(int y=-h;y<=h;y++){int ray=(int)Math.Round(Math.Atan2(y,44-x)*74);img.SetPixel(x,27+y,Light(C(y< -9?0x998b87:y<0?0xc9a78b:0xd79672),Math.Abs(y)==h?24:ray%6==0?-28:ray%6==1?17:0));}}
 fill(0x776f74,new[]{39,21,30,8,29,3,36,1,52,1,66,4,80,12,72,16});
 for(int i=0;i<18;i++){int x=30+i*2;line(x,2+Math.Max(0,i-10)/2,x+10,19,0xbab2a6);}
 fill(0x98725e,new[]{36,32,24,43,27,48,41,53,67,55,88,49,100,42});
 for(int i=0;i<25;i++){int x=26+2*i;line(x,Math.Min(54,46+i)-Math.Max(0,i-20)/2,x+14,33+i/3,i%2==0?0xe9bd93:0xcd9978);}
 int[] tones={0x867276,0xb09287,0xc7a575,0xd2b67d,0xdac78d,0xe6d7ab};
 for(int x=30;x<=174;x++){
 double u=(x-30)/144.0;int top=(int)Math.Round(8+12*Math.Exp(-u*12)+6*u*u),bottom=(int)Math.Round(46-13*Math.Exp(-u*10)-6*u*u);
 for(int y=top;y<=bottom;y++){
 double v=(y-top)/(double)(bottom-top);int row=Math.Min(5,(int)(v*6));double col=(x-50)/(x<50?6.0:10.0)+row%2*.5;
 double dx=col-Math.Floor(col)-.5,arc=v*6-row+1.45*dx*dx;
 int tint=row==1&&x>70&&x<146?0xb39a9e:tones[row];int shade=arc>.93&&arc<1.11?32:arc>=1.11?-12:Math.Abs(dx)>.42?22:arc<.25?-9:3;
 img.SetPixel(x,y,Light(C(tint),y==top?-20:y==bottom?17:shade));}}
 int fin=phase==9?0:(int)Math.Round(2*Math.Sin((phase-1)*Math.PI/4));
 fill(0xbca987,new[]{112,43,90,47+fin,94,50+fin,90,53+fin,106,50+fin,117,43});line(92,49+fin,111,44,pale);line(96,52+fin,114,44,pale);
 fill(0x756253,new[]{162,12,178,13,191,17,200,19,205,17,204,22,198,28,184,36,164,41,157,37});
 fill(0xc3a36e,new[]{162,14,177,14,191,18,201,20,196,25,177,35,159,39,157,26});
 fill(0xe6cf91,new[]{160,24,169,16,178,17,173,28,183,34,162,39});fill(0xf0e2b8,new[]{160,38,185,31,199,25,193,31,178,37,164,41});
 line(165,14,179,15,0x9c805c);line(174,18,170,30,pale);line(170,30,176,35,0xab905f);
 fill(0x655042,new[]{181,30,198,23,204,17,204,21,196,27});fill(0xf2dea4,new[]{181,32,198,25,205,18,203,23,196,28});
 line(190,17,200,20,0x66554a);line(199,20,200,20,ink);
 if(phase==9){line(185,19,191,25,ink);line(191,19,185,25,ink);}else{
 for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){int r=x*x+y*y;if(r<=17)img.SetPixel(188+x,22+y,C(r>13?umber:r>8?0xe8d298:ink));}line(186,20,187,20,0xfff6dc);}
 fill(0x867263,new[]{160,35,145,31,116,25+fin,128,30+fin,150,36,160,37});line(119,26+fin,158,36,pale);line(128,27+fin,155,34,0x574845);
 if(phase==0||phase==9){line(203,18,215,16,pale);line(203,19,214,19,0xcab17d);line(162,16,157,29,umber);line(157,29,160,36,umber);}
 }return gold[phase]=img;
}
 double turnAge=80,tailTime,headingY;int facing=1;
 static double GoldAngle(double age,double u){
  double k=Math.Min(1,Math.Max(0,(age-u*18)/30));
  return Math.PI*k*k*(3-2*k);
 }
  Dot goldMeal;
  readonly Random routes=new Random(Guid.NewGuid().GetHashCode());
 
 double goldDepth=36,goldDepthTime,goldLeg,goldSpeed=.22;
 void NextRoute(Dot p,int i){
  int dir=p.x<30?1:p.x>134?-1:routes.Next(100)<34?-p.side:p.side;
  double room=dir>0?153-p.x:p.x-11;
  p.u=p.x+dir*Math.Min(room,15+routes.NextDouble()*Math.Min(94,room));
  double rise=routes.Next(4)==0?27:10;
  p.v=Math.Max(16,Math.Min(79,p.y+(routes.NextDouble()*2-1)*rise));
  if(i==13)p.v=routes.Next(64,82);
  p.until=t+routes.Next(90,340);
 }
 int goldBites;
 void Cruise(Dot p,double dt){
  p.x=Math.Max(30,Math.Min(134,p.x));
  if(goldMeal!=null&&!food.Contains(goldMeal))goldMeal=null;
  if(turnAge<48){turnAge+=dt;if(turnAge>=48){facing=-facing;turnAge=80;}}
  bool hunting=goldMeal!=null;
  double lip=p.x+facing*24;
  // For food directly over the body, swim out far enough to bring the mouth around.
  if(turnAge>=48){
   double behind=hunting?(p.x-goldMeal.x)*facing:0;
   bool edge=facing>0?p.x>=132:p.x<=32; if(!hunting){if(goldLeg<=0)goldLeg=routes.Next(40,110);goldLeg-=Math.Abs(p.vx)*dt;if(goldLeg<=0)edge=true;}
   if(hunting?(behind>=21||edge&&behind>0):edge){turnAge=0;goldLeg=0;}
  }
  bool turning=turnAge<48;
  double head=turning?Math.Cos(GoldAngle(turnAge,0)):1;
  double tail=turning?Math.Cos(GoldAngle(turnAge,1)):1;
  double thrust=head>0?head:Math.Min(0,tail);
  if(!hunting&&(t>=goldDepthTime||Math.Abs(p.y-goldDepth)<1)){goldDepth=routes.Next(19,80);goldDepthTime=t+routes.Next(145,380);goldSpeed=.17+routes.NextDouble()*.11;}double target=goldDepth;
  double speed=goldSpeed+.025*Math.Cos(t*.039);
  if(hunting){
   double ahead=(goldMeal.x-lip)*facing;
   target=Math.Max(15,Math.Min(84,goldMeal.y+5));
   speed=turning?.46:ahead< -4?.62:Math.Min(.92,Math.Max(0,ahead*.12));
   if(!turning&&Math.Abs(ahead)<4&&Math.Abs(goldMeal.y-p.y+4)<4){
    food.Remove(goldMeal);goldMeal=null;goldBites++;
   }
  }
  p.vx=speed*thrust*facing*p.look.tempo;
  double limit=hunting?.83:.32;
  p.vy+=(Math.Max(-limit,Math.Min(limit,(target-p.y)*(hunting?.14:.043)))-p.vy)*(1-Math.Exp(-(hunting?.26:.08)*dt));
  p.y=Math.Max(15,Math.Min(84,p.y+p.vy*dt));p.x=Math.Max(30,Math.Min(134,p.x+p.vx*dt));
  headingY+=(Math.Max(-.08,Math.Min(.08,p.vy*.26))-headingY)*.09*dt;
  tailTime+=dt*p.look.tempo*(turning?.145:hunting?.17:.096);p.side=head<0?-facing:facing;
 }
 void DrawGold(Graphics ctx,Size size,Dot p,bool gone){
  int phase=gone?9:1+(int)(tailTime*1.45)%8;
  var tex=p.look.Apply(Arowana(phase),9);double scale=size.Width/648.0;bool lifted=(scoop!=null&&scoop.caught.Contains(p))||p.entering;
  int cx=(int)Math.Round((lifted?p.x:Math.Max(31,Math.Min(133,p.x)))*size.Width/164.0);
  int cy=(int)Math.Round((lifted?p.y:Math.Max(15,p.y))*size.Height/104.0);
  double[] along=new double[217],lift=new double[217];
  double angle=0;
  for(int j=215;j>=0;j--){
   double u=(215-j)/215.0;
   angle=gone||turnAge>=48?0:GoldAngle(turnAge,u);
   double sway=gone?0:(.025+.39*u*u*u)*Math.Sin(tailTime-4*u);
   along[j]=along[j+1]-(gone?p.side:facing)*Math.Cos(angle+sway);
   lift[j]=gone?0:(j-108)*headingY+2*u*u*Math.Sin(tailTime-4*u)+Math.Sin(angle)*(u-.45)*24;
  }
  var state=ctx.Save();ctx.InterpolationMode=InterpolationMode.NearestNeighbor;ctx.PixelOffsetMode=PixelOffsetMode.Half;
  ctx.TranslateTransform(cx,cy);if(gone)ctx.ScaleTransform(1,-1);
  int h=Math.Max(1,(int)Math.Round(56*scale));
  for(int j=0;j<216;j+=4){
   int x=(int)Math.Round((along[j]-along[108])*scale),end=(int)Math.Round((along[j+4]-along[108])*scale);
   if(x==end)continue;
   int y=(int)Math.Round(lift[j]*scale)-h/2;
   if(x>end)ctx.ScaleTransform(-1,1);
   ctx.DrawImage(tex,new Rectangle(x>end?-x:x,y,Math.Abs(end-x),h),j,0,4,56,GraphicsUnit.Pixel);
   if(x>end)ctx.ScaleTransform(-1,1);
  }
    if(!gone){
   double yaw=turnAge<48?GoldAngle(turnAge,0):0;
   double front=Math.Sin(yaw),side=Math.Cos(yaw)*facing,breath=.5-.5*Math.Cos(t*.116);
   int dir=side<0?-1:1;
   for(int j=0;j<13;j++){
    int pos=42+9*j;double luster=Math.Cos(t*.016+pos*.034);
    if(luster<.48||front>.45)continue;
    int xp=(int)Math.Round((along[pos]-along[108])*scale);
    using(var glint=new SolidBrush(Color.FromArgb((int)((luster-.48)*96),255,243,170)))ctx.FillRectangle(glint,xp,(int)Math.Round((lift[pos]-7+j%3)*scale),Math.Max(1,(int)(scale*4)),Math.Max(1,(int)scale));
   }
   var local=ctx.Save();ctx.ScaleTransform((float)scale,(float)scale);
   int hinge=(int)Math.Round(along[160]-along[108]),top=(int)Math.Round(lift[160]);
   int jaw=(int)Math.Round(along[204]-along[108]),jy=(int)Math.Round(lift[204])-10;
   Action<int,int,int,int,int> block=(xx,yy,ww,hh,color)=>{using(var brush=new SolidBrush(C(color)))ctx.FillRectangle(brush,xx,yy,ww,hh);};
   if(front<.86){for(int n=-10;n<=10;n++){
    int xg=hinge+dir*(int)Math.Round((-2+n*n*.042-2.1*breath*(1-n*n*.009))*Math.Abs(side));
    block(xg,top+n-2,1+(int)(breath*1.6),1,0x887257);block(xg+dir*2,top+n-2,1,1,0xffeabe);
   }}
   if(front>.58){
    int mid=(int)Math.Round(along[182]-along[108]);int baseY=(int)Math.Round(lift[182])-4;
    int half=(int)Math.Round(16*front);int chin=(int)Math.Round(mid+side*13);
    for(int row=-12;row<=12;row++){
     int width=Math.Max(1,half-(int)(Math.Max(0,-row-6)*1.4)-Math.Max(0,row-4));
     int center=mid+(int)Math.Round(side*row*.22);
     int tone=row< -9?0x73665a:row< -6?0x98856b:row<0?0xbea477:row<7?0xdac28c:0xede0bb;
     block(center-width,baseY+row,2*width+1,1,tone);
     foreach(int flank in new[]{-1,1}){
      int gx=center+flank*(width+(int)Math.Round(breath*Math.Max(0,1-Math.Abs(row)*.13)*2));
      block(gx,baseY+row,1,1,0x815129);if(width>5)block(gx-flank*2,baseY+row,1,1,0xffda76);
     }
    }
    foreach(int flank in new[]{-1,1}){
     if(flank*side>.48)continue;
     int ex=mid+flank*(half-2)+(int)(side*3);
     block(ex-2,baseY-6,5,1,0x5d3f26);block(ex-1,baseY-5,4,3,0xe3ce9d);block(ex,baseY-5,2,3,0x251e1d);
    }
    int lip=Math.Max(3,(int)(front*10));
    for(int n=-lip;n<=lip;n++){
     int y=baseY-2+Math.Abs(n)*3/lip;block(chin+n,y-2,1,2,0xddc490);block(chin+n,y,1,1,0x613e24);block(chin+n,y+1,1,2,0xeee2be);
    }
    jaw=chin;jy=baseY-3;
   }
   foreach(int flank in new[]{-1,1}){
    using(var pen=new Pen(C(flank==1?0xffefc2:0xb69c74))){
     int lastX=jaw+flank*(int)(front*5),lastY=jy+flank;
     for(int n=1;n<=12;n++){
      double u=n/12.0;int ax=jaw+(int)Math.Round(side*n+flank*front*(5+10*u));
      int ay=jy+flank+(int)Math.Round(u*(flank*2.4-2-front*4)+u*u*1.9*Math.Sin(t*.077+flank-u*1.5));
      ctx.DrawLine(pen,lastX,lastY,ax,ay);lastX=ax;lastY=ay;
     }
    }
   }
   ctx.Restore(local);
  }
  ctx.Restore(state);
 }
 void Step(double dt=1){t+=dt;UpdateSplashes(dt);Expire();Advance(dt);bool gone=dead;foreach(var f in food)f.y+=dt*(.2+.03*((int)f.x%5));food.RemoveAll(f=>f.y>88);if(wall!=null&&!gone){Drift(dt);return;}
 for(int slot=0;slot<fish.Count;slot++){Dot p=fish[slot];int i=p.kind;if(scoop!=null&&scoop.Drive(p,dt))continue;if(p.entering){Enter(p,dt);continue;}if(p.lost){FloatUp(p,slot,dt);continue;}if(i==9){Cruise(p,dt);continue;} if(p.u==0||t>=p.until||Math.Abs(p.u-p.x)+Math.Abs(p.v-p.y)<4)NextRoute(p,i); double dx=p.u-p.x,dy=p.v-p.y,best=99999;Dot meal=null;
 foreach(var f in food){if(f==goldMeal)continue;double a=f.x-p.x,b=f.y-p.y,d=a*a+b*b;if(d<best){best=d;dx=a;dy=b;meal=f;}}
 double speed=p.look.tempo*(meal==null ? .43*pace[i] : 1.6)/Math.Max(1,Math.Sqrt(dx*dx+dy*dy));double blend=1-Math.Exp(-dt*(meal==null ? .18 : .55));
p.beat+=dt*p.look.tempo*(.17+.05*pace[i]+.12*Math.Min(1,Math.Sqrt(p.vx*p.vx+p.vy*p.vy)));double vx=dx*speed,vy=dy*speed;if(meal==null)Shoal(p,ref vx,ref vy);p.vx+=(vx-p.vx)*blend;p.vy+=(vy-p.vy)*blend;
if(Math.Abs(p.vx)>.09)p.side=Math.Sign(p.vx);
p.x=Math.Max(11,Math.Min(153,p.x+p.vx*dt));p.y=Math.Max(13,Math.Min(88,p.y+p.vy*dt));if(best<49)food.Remove(meal);
 }if(gone&&hidden)HideArrow(false);if(glass==0)Invalidate();}
 void B(int x,int y,int w,int h,int c){using(var brush=new SolidBrush(C(c)))g.FillRectangle(brush,x,y,w,h);}
 void Rock(int x,int y,int w,int h){for(int j=0;j<h;j++){int d=(int)(w*(.35+.65*j/h)+2*Math.Sin(j*.31))/2*2;B(x-d-1,y+j,2*d+3,2,0x173454);B(x-d,y+j,d,1,0x537d98);B(x,y+j,d+1,1,0x335174);B(x-d,y+j,3,1,0x83aabd);if(j<4)B(x-d,y+j,d*2,1,j<2?0x9bdc72:0x47ad77);if(j%11==6)B(x-3,y+j,d/2+3,2,0x27395a);}}
 void Plant(int x,int h){for(int j=0;j<h;j++){int p=x+(int)(j*.1*Math.Sin(j*.17+x+t*.04));B(p,90-j,2,2,0x166560);if(j%6==0)for(int k=0;k<6;k++){int a=p+(j%12==0?k:-k);B(a,90-j-k,3,4,0x146459);B(a,89-j-k,2,3,j%12==0?0x3bc581:0x83df74);B(a,89-j-k,1,1,0xc5f288);}}}
 Bitmap reef=new Bitmap(164,104);void Scenery(){Build(scene,false);Build(reef,true);Backing();}void Build(Bitmap img,bool clear){using(g=Graphics.FromImage(img)){
 if(clear)g.Clear(Color.Transparent);else{using(var sea=new LinearGradientBrush(new Point(0,0),new Point(0,100),C(0x51e4de),C(0x123369)))g.FillRectangle(sea,0,0,164,104);
 using(var light=new SolidBrush(Color.FromArgb(25,215,255,240)))foreach(int x in new[]{34,43,96,119,153})for(int y=6;y<80;y++)g.FillRectangle(light,x-y/3,y,x%2==0?5:14,1);
 }if(!clear){for(int x=0;x<164;x++){int y=70+(int)(7*Math.Sin(x*.08)+3*Math.Cos(x*.21));B(x,y,1,32,0x15557c);}return;}
 Sand();if(decor)DrawRocks(landscape);
 }}
 // The sand of the reef layer: warm, or cool under the amethyst landscape. Shared by the small tank and the wallpaper.
 void Sand(){
  bool cool=landscape==2;
  for(int x=0;x<164;x++){int s=86+(int)(2*Math.Sin(x*.12));B(x,s,1,20,cool?0x5a5270:0xb77965);B(x,s,1,7,cool?0x93879b:0xf4bc7c);B(x,s,1,2,cool?0xe0d1da:0xffe4a6);}
  for(int i=0;i<143;i++)B(rng.Next(164),rng.Next(89,98),rng.Next(1,4),1,i%2==0?(cool?0xb7acc2:0xffdc95):(cool?0x695970:0x985f63));
 }
 // Small-tank scenery pieces, shared with the wallpaper (which draws them at 4x).
 void Bubbles(){for(int i=0;i<16;i++){int y=86-((int)(t/2)+i*21)%77,x=springs[landscape][i%3]+(int)(Math.Sin(i+y*.14)*3)+i%5;B(x,y,2,1,0xc6ffff);if(i%3==0){B(x-1,y+1,1,2,0x96e8ee);B(x+2,y+1,1,2,0x96e8ee);B(x,y+3,2,1,0x96e8ee);}}}
 void Surface(){for(int x=4;x<160;x+=3)B(x,7+(int)Math.Round(Math.Sin(x*.25+t*.09)),3,1,0xc7fff7);}
 void FoodBits(){foreach(var f in food){int x=(int)f.x,y=(int)f.y;B(x,y,2,3,0x903e2c);B(x,y,2,2,0xffab33);B(x,y,1,1,0xffef9a);}}
 readonly Bitmap[] scaledFish=new Bitmap[N*4*7];
  // At the smallest scale use hand-drawn silhouettes with a one-pixel eye.
 static readonly string[][] tiny={
  new[]{"     ###","    #haa##","#  #awwawh#","ah#bawaawaa#"," aabawaawak#","ab#bawaawaa#","#  #bwwwww#","    ######"},
  new[]{"         ##","##     ##ah##"," ah# ##wwaaww#","  aa#waawwwwaw#","   awwaawaaawk#","  aa#swwwaaaww#"," ab# #sswwwww#","##    ###a###","         #"},
  new[]{"#      ###","ah#  ##haah##"," aahhaaaaaaak#","  hhhhhhhhhhh#"," ab##bbbwwww#","#    #######"},
  new[]{"     #","     ah","    #ab#","   #habah","# #ahabab#"," ahhaababk#","# #ababaw#","   #swww#","    #ab#","     #a","      #"}
 };
 Bitmap FishImage(int i,int w,int h,bool left,bool upsideDown,double beat,Look look){
  if(i>=4||w>=21){
 int ww=(int)Math.Round(w*(i<4?1.10:1.06)*sizes[i]*look.scale),hh=(int)Math.Round(ww*44.0/52);
 int bend=upsideDown?0:(int)Math.Round(2*Math.Sin(beat));
 int slot=(left?1:0)+(upsideDown?2:0)+4*(bend+3);
 var result=look.mini[slot];if(result!=null&&result.Width==ww)return result;
 if(result!=null)result.Dispose();result=new Bitmap(ww,hh);var source=look.Apply(Pose(i,0,Math.Sign(bend),upsideDown),i);
 for(int xx=0;xx<ww;xx++)for(int yy=0;yy<hh;yy++){
  int ax=(2*xx+1)*52/(2*ww),ay=(2*yy+1)*44/(2*hh);if(ax<16)ay-=bend*(16-ax)/8;
  if(ay>=0&&ay<44)result.SetPixel(xx,yy,source.GetPixel(ax,ay));}
 if(left)result.RotateFlip(RotateFlipType.RotateNoneFlipX);if(upsideDown)result.RotateFlip(RotateFlipType.RotateNoneFlipY);return look.mini[slot]=result;
}
var rows=w<21?tiny[i]:pets[i];
  var palette=hues[i];int cols=0;foreach(var line in rows)cols=Math.Max(cols,line.Length);
  double scale=w<21?w/12.0*look.scale:w/16.0*.72;
  int width=(int)Math.Round(cols*scale),height=(int)Math.Round(rows.Length*scale);
  int amp=Math.Max(1,(int)Math.Round(w/17.0));
  int swing=upsideDown?0:(int)Math.Round(amp*Math.Sin(beat+i*1.7));
  int key=(left?1:0)+(upsideDown?2:0)+4*(swing+3);
  var img=look.mini[key];if(img!=null&&img.Width==width&&img.Height==height+2*amp)return img;
  if(img!=null)img.Dispose();img=new Bitmap(width,height+2*amp);
  int eyeX=-1,eyeY=-1;
  for(int y=0;y<height;y++){
   string row=rows[(2*y+1)*rows.Length/(2*height)];
   for(int x=0;x<width;x++){
    int sx=(2*x+1)*cols/(2*width);if(sx>=row.Length||row[sx]==' ')continue;
    char ch=row[sx];int index="#abhws".IndexOf(ch);
    int dy=(int)Math.Round(swing*Math.Max(0,1-sx/(cols*.26)));
    img.SetPixel(x,y+amp+dy,C(index<0?(w<21?0x20192f:palette[1]):palette[index]));
    if(ch=='k'&&eyeX<0){eyeX=x;eyeY=y+amp;}
   }
  }
  if(eyeX>=0){using(var pen=Graphics.FromImage(img)){
   int r=Math.Max(1,(int)Math.Round(scale));
   if(upsideDown){using(var bg=new SolidBrush(C(palette[4])))pen.FillRectangle(bg,eyeX-1,eyeY-1,2*r+1,2*r+1);pen.DrawLine(Pens.Black,eyeX-1,eyeY-1,eyeX+r,eyeY+r);pen.DrawLine(Pens.Black,eyeX+r,eyeY-1,eyeX-1,eyeY+r);}
   else if(w>=21){Eye(pen,i,eyeX,eyeY,false);}
  }}
  if(left)img.RotateFlip(RotateFlipType.RotateNoneFlipX);if(upsideDown)img.RotateFlip(RotateFlipType.RotateNoneFlipY);
  look.TintTiny(img);look.mini[key]=img;return img;
 }
protected override void Dispose(bool disposing){
  if(disposing&&fish!=null)foreach(var member in fish)member.look.Release();if(disposing&&ghosts!=null)foreach(var q in ghosts)q.look.Release();if(disposing&&reefBrushes!=null)foreach(var brush in reefBrushes.Values)brush.Dispose();if(disposing&&backing!=null)backing.Dispose();if(disposing&&rimLayer!=null)rimLayer.Dispose();if(disposing&&gold!=null)foreach(var pic in gold)if(pic!=null)pic.Dispose();if(disposing&&veils!=null)foreach(var veil in veils)if(veil!=null)veil.Release();if(disposing&&detailed!=null)foreach(var detail in detailed)if(detail!=null)detail.Dispose();if(disposing&&poses!=null)foreach(var pose in poses)if(pose!=null)pose.Dispose();if(disposing&&thumbs!=null)foreach(var tile in thumbs)if(tile!=null)tile.Dispose();if(disposing&&garden!=null){garden.Dispose();lagoon.Dispose();garden=null;}if(disposing && scaledFish!=null)foreach(var image in scaledFish)if(image!=null)image.Dispose();
  base.Dispose(disposing);
 }
 protected override void OnPaint(PaintEventArgs e){if(glass>0&&wall==null&&Visible)return;DrawTank(e,ClientSize,false);} Bitmap garden,lagoon;
 
 // Clownfish, koi, neon tetra, angelfish (wallpaper only).
  const int N=16;
 static readonly double[] pace={1.12,.86,1.54,.62,.76,1.25,.82,1.62,.66,.92,.85,1.48,1.27,.73,.79,1.17};
 static readonly double[] sizes={1,1,1,1,1.07,.77,1.13,.68,1.28,1.72,1.38,.81,1,.84,1.12,.94};
 
 static readonly int[,] patterns={
 {14,11,10,0xff8a17,0xc03913,0xffdc62},{13,5,12,0x48d4ca,0x243477,0xff8360},
 {14,7,15,0x2166ce,0x432289,0xf04468},{16,4,5,0x156ea8,0xd12b4b,0x4bfff3},
 {16,16,6,0x16acae,0xb53547,0xff9d41},{18,6,6,0xe2ae55,0x874234,0xffeda3},
 {16,11,8,0xfa6076,0x892d67,0x88e6d2},{17,5,6,0xe7d279,0x234270,0xc0eaf3},
 {14,6,7,0xff5837,0x972137,0xffb541},{15,7,6,0xd9b682,0x473549,0xffefd1},
 {14,13,8,0xff652a,0xc52735,0xffbe5c},{14,10,8,0xffb146,0x282438,0xff6a32}};
  static readonly string[] gaze={
  ".iii./ihppp/ipppp/.ppp.","..iii/.pphp/pppp./.ii..",".ipp/ppp.","..ii/.php/.ppp/..p.",
  ".iiii./ihpppi/ippppi/.pppp.",".ip/php/.p.","...ii/.ippp/pppp./ii...","ipp/.pp",
  ".iiii/ipppp/ipppi/.iii.","iiiiii/.pphpp/..ppp.","..iiii/ippppi/.pppp./..ii..",".ipp/ppp/..i",
  "..ii/.ppp/ppi.",".iii/ippp/.pp.","..iii/.hppp/ippp./.ii..","..i./.ppp/ipp./.p.."};
 static readonly int[] iris={0xb8602f,0x995858,0x357393,0x995e25,0xb15521,0x276575,0x395497,0x207e91,0xb13938,0x925e29,0xb03252,0x416077,0xa03d32,0x705546,0xb64522,0x94512a};
 static void Eye(Graphics pen,int id,int cx,int cy,bool high){
  string[] rows=gaze[id].Split('/');int step=high?1:2;
  int width=(rows[0].Length+step-1)/step,height=(rows.Length+step-1)/step;
  using(var dark=new SolidBrush(C(0x222136)))using(var tint=new SolidBrush(C(iris[id])))using(var gleam=new SolidBrush(C(0xd7ded6))){
   for(int y=0;y<height;y++)for(int x=0;x<width;x++){
    int v=Math.Min(rows.Length-1,y*step+step/2),u=Math.Min(rows[v].Length-1,x*step+step/2);char ch=rows[v][u];
    if(!high&&x==width/2&&y==height/2)ch='p';if(ch=='.')continue;
    pen.FillRectangle(ch=='i'?tint:ch=='h'&&high?gleam:dark,cx+x-width/2,cy+y-height/2,1,1);
   }
  }
 }
 Bitmap Breed(int i,int stroke,bool gone){
  var img=new Bitmap(52,44);int n=i-4,r=patterns[n,0],a=patterns[n,3],b=patterns[n,4],c=patterns[n,5],ink=0x242039;
  using(var pen=Graphics.FromImage(img)){
   Action<int,int,int,int,int> box=(xx,yy,ww,hh,colr)=>{using(var brush=new SolidBrush(C(colr)))pen.FillRectangle(brush,xx,yy,ww,hh);};
     if(i==14){
   // Stepped side profile: narrow caudal peduncle, high shoulder and short beak.
   int[] back={20,20,19,19,18,17,16,15,14,14,13,12,12,11,11,11,11,11,11,12,12,13,13,14,15,16,18,19,20,21,21};
   int[] belly={25,25,25,26,26,27,28,28,29,29,30,30,31,31,31,31,31,31,31,31,30,30,30,29,29,28,27,26,25,24,23};
   for(int x=3;x<=15;x++){
    int spread=3+(15-x)*5/12;
    for(int y=-spread;y<=spread;y++)if(x>4||Math.Abs(y)<spread-1)box(x,22+y,1,1,Math.Abs(y)==spread||x==3?0x76213a:(y+10)%3==0?0xff9351:0xe84028);
   }
   for(int j=0;j<back.Length;j++){
    int x=14+j,top=back[j],bottom=belly[j];
    if(j>=5&&j<22){int crown=7+Math.Abs(j-12)/2;box(x,crown,1,top-crown,j%3==0?0xff8550:0xd82e2d);box(x,crown,1,1,0x91223b);}
    if(j>=5&&j<15)box(x,bottom,1,(15-j)/2+1,0xca2d30);
    for(int y=top;y<=bottom;y++)box(x,y,1,1,y==top||y==bottom?0x802134:y<top+3?0xff8543:y>=bottom-3?0xff9960:y>23?0xee4229:0xff5729);
   }
   box(43,21,3,2,0xff7943);box(42,23,3,1,0x7f2134);box(42,24,2,1,0xff9958);
   Eye(pen,i,36,19,false); if(gone){box(35,18,3,3,0xffce71);for(int j=0;j<3;j++){box(35+j,18+j,1,1,ink);box(37-j,18+j,1,1,ink);}}
   for(int j=0;j<7;j++){box(32+Math.Abs(j-3)/2,20+j,1,1,0xc63528);box(30-j,23+j*(stroke+1)/4,1,4-j/2,0xce3026);box(30-j,23+j*(stroke+1)/4,1,1,0xffac58);}
   return img;
  }
    Action<int,int[]> paint=(color,xy)=>{var pts=new Point[xy.Length/2];for(int k=0;k<pts.Length;k++)pts[k]=new Point(xy[2*k],xy[2*k+1]);using(var brush=new SolidBrush(C(color)))pen.FillPolygon(brush,pts);};
  switch(i){
  case 4:
   paint(b,new[]{18,21,11,12,2,9,6,16,4,19,11,22,4,28,1,35,10,32,18,25});paint(c,new[]{16,22,6,13,12,21,6,30});paint(b,new[]{19,16,17,5,28,10,31,16});paint(b,new[]{22,26,17,36,30,28});paint(a,new[]{14,20,24,12,34,11,39,13,42,16,43,19,43,24,41,27,38,29,32,31,25,30,14,24});paint(0xffe6ac,new[]{19,26,30,28,40,25,33,31,25,30});paint(c,new[]{20,18,26,13,35,13,38,16,29,15});break;
  case 5:
   paint(b,new[]{19,21,9,10,3,8,1,14,3,20,1,27,4,35,11,32,19,24});paint(c,new[]{17,22,5,11,3,14,6,21,3,28,5,33});paint(0x4771df,new[]{16,22,5,14,7,22,5,30});foreach(int y in new[]{15,21,27})box(6,y,3,2,ink);paint(b,new[]{19,19,14,12,22,13,30,18});paint(a,new[]{15,20,23,19,31,16,36,16,40,17,42,18,42,21,40,23,36,25,34,26,27,26,21,24,15,24});box(21,20,6,4,c);box(23,20,3,3,ink);break;
  case 6:
   paint(b,new[]{18,18,13,8,6,4,2,7,4,12,1,17,3,22,1,27,5,35,9,39,15,33,19,24});paint(c,new[]{16,21,4,8,8,17,2,17,10,22,3,27,7,34,14,31});paint(b,new[]{14,18,7,10,16,11,19,6,29,10,35,17});paint(0xa42d76,new[]{15,24,11,38,18,35,22,39,31,31,35,24});paint(c,new[]{31,24,24,40,30,35,35,25});paint(a,new[]{13,19,22,16,30,14,36,14,40,16,43,17,43,21,41,23,38,25,35,26,27,27,19,24,13,24});paint(0x6ddcf1,new[]{16,20,29,15,39,17,27,18});break;
  case 7:
   paint(0x518da5,new[]{16,22,4,16,8,22,4,28});paint(a,new[]{21,19,25,13,30,19});paint(b,new[]{21,24,19,29,28,25});paint(a,new[]{12,21,21,19,30,17,38,18,42,19,45,20,45,22,43,24,39,25,32,26,24,25,12,23});paint(0xe93642,new[]{12,22,32,22,30,26,14,24});paint(c,new[]{12,21,31,19,40,19,37,21,13,23});break;
  case 9:
   paint(b,new[]{13,21,6,14,1,15,2,27,6,29,14,25});paint(c,new[]{12,22,3,17,5,22,3,26});paint(b,new[]{10,19,12,13,23,12,29,16});paint(b,new[]{10,25,11,31,26,30,34,25});paint(a,new[]{9,19,18,16,36,14,42,16,48,15,47,20,42,24,34,26,21,27,9,25});for(int x=14;x<36;x+=4){box(x,20,2,1,c);box(x+2,23,2,1,c);}box(44,18,5,1,ink);box(47,14,4,1,c);box(49,12,2,2,b);break;
  case 10:
   paint(b,new[]{15,19,4,13,1,17,3,29,8,30,16,24});paint(b,new[]{12,17,10,8,22,12,30,10,36,15});paint(b,new[]{14,24,10,36,25,30,33,28});paint(a,new[]{12,19,21,14,28,12,31,7,36,5,41,7,43,12,42,16,45,18,46,20,46,24,44,26,40,29,37,30,29,32,20,29,12,25});paint(0xffabb0,new[]{30,12,34,7,40,8,41,10,36,9});for(int x=15;x<34;x+=5){box(x,20+x%3,4,3,ink);box(x-1,16+x%2,2,2,c);box(x,26,2,1,c);}break;
  case 11:
   paint(b,new[]{14,22,3,15,6,22,2,28});paint(b,new[]{17,19,21,14,27,18});paint(b,new[]{16,24,21,30,31,25});paint(a,new[]{11,21,22,18,35,17,41,18,45,20,46,21,46,23,43,24,35,26,24,26,11,23});paint(b,new[]{12,21,26,18,39,18,36,20,12,22});box(12,22,25,1,b);box(20,24,17,1,b);break;
  case 12:
   paint(b,new[]{17,20,6,14,8,22,2,37,19,24});paint(c,new[]{15,22,9,18,10,23,4,34});paint(b,new[]{19,17,21,9,31,14,32,18});paint(a,new[]{14,20,23,16,35,15,39,16,42,18,44,19,44,22,42,24,39,26,32,28,25,27,14,24});paint(c,new[]{15,21,25,17,36,17,32,19});paint(b,new[]{25,26,21,31,32,27});break;
  case 13:
   paint(b,new[]{16,21,5,15,8,22,4,28,17,24});paint(b,new[]{20,17,26,6,31,14});paint(a,new[]{13,21,20,17,27,13,34,13,39,16,43,20,45,23,45,26,43,27,21,27,13,24});paint(c,new[]{15,24,35,23,44,26,22,27});paint(b,new[]{13,21,21,19,34,20,32,23,14,23});paint(b,new[]{32,14,36,15,40,24,36,23});box(43,27,6,1,ink);box(44,28,3,1,b);box(46,29,3,1,b);break;
  case 15:
   paint(c,new[]{17,22,5,13,8,22,4,30});paint(b,new[]{20,14,24,5,30,11,34,14});box(24,6,3,2,c);paint(c,new[]{22,28,18,34,29,30});paint(a,new[]{13,20,21,14,29,11,35,13,39,15,42,18,44,20,44,23,42,25,37,28,31,31,24,30,14,24});paint(b,new[]{14,20,17,18,18,26,15,24});paint(b,new[]{21,14,25,13,26,30,22,28});paint(b,new[]{29,11,33,13,34,29,30,31});paint(b,new[]{36,14,39,17,40,25,37,26});break;
  case 8:
   paint(b,new[]{15,21,5,14,4,28,15,24});paint(c,new[]{13,22,6,18,7,25});
   for(int x=-16;x<=16;x++){int top,bot;
   {
   // Tail to snout: narrow peduncle, high shoulder, sloping forehead.
   int[] dorsal={20,20,19,18,17,16,15,14,13,12,11,11,10,10,10,9,9,9,9,9,9,10,10,11,11,12,13,14,15,16,18,19,20};
   int[] ventral={24,24,25,26,27,28,29,29,30,30,31,31,32,32,32,33,33,33,33,33,33,32,32,32,31,31,30,29,28,27,26,25,24};
   int j=x+r;top=dorsal[j];bot=ventral[j];
   if(j>=4&&j<=23){
    int sail=Math.Min(8,Math.Min(2*(j-3),24-j));
    int lower=Math.Max(1,sail-2);
    box(29+x,top-sail,1,sail,j%3==0?0x168793:0x285475);
    box(29+x,top-sail,1,1,0xff8655);
    box(29+x,bot+1,1,lower,j%3==0?0x188798:0x254968);
    box(29+x,bot+lower,1,1,0xff9158);
   }
  }
    
   for(int y=top;y<=bot;y++){int col=(x+(int)(2*Math.Sin(y*.52))+30)%5<2?b:(y+x+30)%8==0?c:a;box(29+x,y,1,1,y==top||y==bot?ink:col);}}
   box(45,21,2,2,0xffac68);box(44,23,2,1,ink);for(int k=0;k<7;k++)box(34-k,31+k,1,2,0xffaa68);break;
  }
 switch(i){case 4:box(41,22,2,1,0xad4721);break;case 5:box(40,19,2,1,0x245462);break;case 6:box(40,19,3,1,0x242252);break;case 10:box(43,23,3,1,0x8e334f);break;case 12:box(42,21,2,1,0xa03228);break;case 13:box(42,25,3,1,b);break;case 15:box(42,22,2,1,0x943721);break;} int ex=29+r-6,ey=20-(i==9?2:0);
   Eye(pen,i,ex+1,ey+1,false); if(gone){box(ex,ey,3,3,0xffffff);for(int j=0;j<3;j++){box(ex+j,ey+j,1,1,ink);box(ex+j,ey+2-j,1,1,ink);}}
   for(int j=0;j<6;j++){int y=23+j*(stroke+1)/3;box(30-j,y,1,3,b);box(30-j,y,1,1,c);}
  }return img;
 }
 void Drift(double dt){
  for(int slot=0;slot<fish.Count;slot++){Dot p=fish[slot];int i=p.kind;if(scoop!=null&&scoop.Drive(p,dt))continue;if(p.entering){Enter(p,dt);continue;}if(p.lost){FloatUp(p,slot,dt);continue;}if(i==9){Cruise(p,dt);continue;}Dot bite=null;double dist=double.MaxValue;
   foreach(var f in food){if(f==goldMeal)continue;double a=f.x-p.x,b=f.y-p.y,d=a*a+b*b;if(d<dist){dist=d;bite=f;}}
   bool chase=bite!=null;
   if(chase)p.rest=0;
   else if(p.rest>0){p.rest-=dt;if(p.rest<=0)p.u=0;}
   else if(p.u==0||t>=p.until)NextRoute(p,i); else if(Math.Abs(p.u-p.x)+Math.Abs(p.v-p.y)<4)p.rest=rng.Next(15,53)/p.look.tempo;
   double dx=(chase?bite.x:p.u)-p.x,dy=(chase?Math.Max(11,bite.y):p.v)-p.y;
   double len=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
   double effort=chase?1.3:p.rest>0?.16:.68+.21*Math.Sin(t*.063*p.look.tempo+p.number);
   p.power+=(effort-p.power)*(1-Math.Exp(-.19*dt));
   p.beat+=dt*p.look.tempo*(.094+.217*p.power)*(.74+.26*pace[i]);
   double kick=1+.21*Math.Cos(2*(p.beat+1.74*i-3.45));
   double speed=p.look.tempo*(chase?Math.Min(.81+.39*pace[i],len*.22):p.rest>0?0:.30*pace[i]*(.90+.15*Math.Sin(t*(.045+.015*pace[i])*p.look.tempo+p.number)))*kick;
double vx=dx*speed/len,vy=dy*speed/len;if(!chase)Shoal(p,ref vx,ref vy);
   if(!chase){vy+=.009*Math.Sin(t*.032+i);foreach(var q in fish){if(q==p||q.lost||q.kind==i&&Schooling(i))continue;double a=p.x-q.x,b=p.y-q.y;if(a*a+b*b<105){vx+=a*.022;vy+=b*.012;}}}
   double turn=1-Math.Exp(-dt*p.look.tempo*(chase?.31:.1));p.vx+=(vx-p.vx)*turn;p.vy+=(vy-p.vy)*turn;
   p.pitch+=(Math.Max(-.12,Math.Min(.12,.38*p.vy/(.50+Math.Abs(p.vx))))-p.pitch)*(1-Math.Exp(-.16*dt));
   if(Math.Abs(p.vx)>.055)p.side=Math.Sign(p.vx);
   p.x=Math.Max(8,Math.Min(156,p.x+p.vx*dt));p.y=Math.Max(11,Math.Min(84,p.y+p.vy*dt));
   if(chase&&bite.y>=8&&dist<25)food.Remove(bite);
  }
 }
 void Poly(int color,params int[] xy){var p=new Point[xy.Length/2];for(int j=0;j<p.Length;j++)p[j]=new Point(xy[j*2],xy[j*2+1]);using(var brush=new SolidBrush(C(color)))g.FillPolygon(brush,p);}
 void Bluff(int x,int y,int w,int h,Random r){
  var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(w/80f,h/80f);
  Poly(0x182d46,-41,0,-37,-27,-29,-35,-28,-57,-15,-76,5,-81,21,-73,24,-57,32,-49,42,-8,39,0);
  Poly(0x395971,-38,-3,-33,-25,-23,-36,-24,-56,-13,-74,5,-78,18,-70,28,-45,38,-5);
  Poly(0x62899a,-35,-8,-22,-42,-23,-56,-11,-73,3,-76,-5,-48,-1,-31,-16,-27);
  Poly(0x263e59,1,-4,10,-41,5,-73,18,-68,21,-53,28,-42,38,-5);
  Poly(0x88aab0,-21,-50,-12,-71,3,-76,-6,-67,-12,-51);
  Poly(0x1c344c,-32,-19,-13,-29,8,-31,18,-36,7,-27,-11,-25);
  for(int j=0;j<22;j++){int a=r.Next(-18,19),b=r.Next(-58,-6);B(a,b,r.Next(1,6),r.Next(1,3),a<0?0x81a2a6:0x243c57);}
  for(int j=-16;j<=16;j++){int top=-80+Math.Abs(j-3)/3+r.Next(3);B(j,top,1,r.Next(4,10),0x267160);B(j,top,1,r.Next(2,5),0x69b766);if(j%3==0)B(j,top,2,1,0xc5df81);}
  g.Restore(st);
 }
  // Native 640x400 scenery. Sand and props are composed once per selection.
 void SetPiece(int id){
  var r=new Random(1087+id);int[] bases=null;
  Action<int,int,int,int,int> oval=(cx,cy,rx,ry,color)=>{for(int j=-ry;j<=ry;j++){int h=(int)(rx*Math.Sqrt(1-j*j/(double)(ry*ry)));B(cx-h,cy+j,2*h+1,1,color);}};
  Action<int,int,int,int,int,int> branch=(x,y,X,Y,width,color)=>{int n=Math.Max(Math.Abs(X-x),Math.Abs(Y-y));for(int j=0;j<=n;j++){double f=j/(double)n;int px=x+(int)((X-x)*f),py=y+(int)((Y-y)*f),k=Math.Max(1,(int)(width*(1-.79*f)));B(px-k,py-k,k*2+1,k*2+1,color);B(px-k,py-k,k+1,2,Light(C(color),33).ToArgb()&0xffffff);}};
  switch(id){
  case 1:
   bases=new[]{54,122,184,465,555};Bluff(106,371,145,192,r);Bluff(176,368,86,129,r);Bluff(539,371,116,141,r);Bluff(465,372,89,75,r);
   for(int j=0;j<20;j++){int x=114+j;B(x,233+r.Next(8),1,119,j%5==0?0xc5fdfa:j%3==0?0x69d6e3:0x338da8);}for(int j=0;j<24;j++)oval(123+r.Next(-24,25),348+r.Next(-6,4),r.Next(2,7),2,0xc2f8ee);break;
  case 2:
   bases=new[]{54,123,187,462,543};for(int j=0;j<23;j++){int x=bases[j%5]+r.Next(-27,27),y=366,h=r.Next(43,146),k=r.Next(9,23),m=x+r.Next(-31,32);if(j>14)h/=2;
   Poly(0x352c61,x-k,y,m-k,y-h+26,m,y-h,m+k,y-h+20,x+k,y);Poly(0x7844b2,x-k+2,y,m-k+2,y-h+26,m,y-h+3,x,y);Poly(0xba8fee,m,y-h+3,m+k-2,y-h+21,x+1,y);Poly(0xe3d2ff,m,y-h+3,m-k+2,y-h+26,m,y-h+32,m+k-2,y-h+21);branch(m-k+3,y-h+28,x-k+4,y-12,1,0xc8bbff);}break;
  case 3:
   bases=new[]{88,194,460,553};foreach(int x in new[]{85,460}){int y=x==85?298:321;for(int j=0;j<2;j++)for(int k=368;k>y;k-=11){int u=x+j*97+r.Next(-2,3);B(u-17,k-11,34,12,0x563b44);B(u-16,k-10,29,9,0xba7353);B(u-15,k-10,18,2,0xfbb586);B(u+5,k-10,6,9,0x8a5245);}
   for(int j=0;j<19;j++){double z=j*Math.PI/18;int u=x+48+(int)(48*Math.Cos(z)),v=y-(int)(48*Math.Sin(z));B(u-12,v-13,25,26,0x563640);B(u-11,v-12,22,22,0xb36348);B(u-10,v-12,17,4,0xf4a776);B(u-10,v-14,r.Next(7,20),4,0x739352);}}break;
  case 4:
   bases=new[]{42,119,166,214,282,506};branch(92,358,268,264,25,0x563942);branch(236,283,405,220,12,0x784732);branch(194,307,160,194,13,0x694137);branch(166,221,98,201,6,0x855738);branch(159,195,179,156,4,0x80503a);branch(322,253,358,183,6,0x80503a);branch(320,251,400,266,5,0x774536);
   branch(130,328,42,319,12,0x593431);branch(42,319,28,361,8,0x583537);branch(163,316,215,326,11,0x633d31);branch(215,326,238,364,8,0x633d31);branch(238,282,281,320,8,0x644033);branch(281,320,302,363,6,0x61392c);foreach(int x in new[]{22,64,198,248,302})branch(130,330,x,368,15,0x633d31);for(int j=0;j<69;j++){int u=r.Next(102,287);oval(u,392-u/2-r.Next(8,18),r.Next(3,10),r.Next(2,5),j%2==0?0x428353:0x76ad58);}foreach(int u in new[]{42,214,282})Bluff(u,359,32,38,r);Bluff(512,373,98,65,r);break;
  case 5:
   bases=new[]{65,134,220,424,516,589};foreach(int x in bases){int col=x%3==0?0xa14486:x%2==0?0xd15250:0xe99032;for(int j=0;j<9;j++){int u=x+r.Next(-34,34),v=330-r.Next(14,75);branch(x,364,u,v,7,col);for(int k=-1;k<=1;k++){int xx=u+k*r.Next(5,19),yy=v-r.Next(13,44);branch(u,v,xx,yy,4,col);oval(xx,yy,3,4,0xffcf99);}}}break;
  case 6:
   bases=new[]{86,156,230,308,489};branch(178,344,195,169,5,0x604237);branch(116,209,253,222,4,0x925633);Poly(0xe2bd87,125,211,184,217,174,294,154,271,147,280,138,256,111,260);Poly(0xffdfa6,200,222,248,226,278,289,235,275,222,286,194,269);
   Poly(0x422d39,49,278,331,311,271,370,105,371);for(int j=0;j<7;j++){int x=57+j*9,y=282+j*11;Poly(j%2==0?0xa15b3e:0x774334,x,y,323-j*9,y+30,315-j*9,y+39,x+7,y+9);}for(int j=0;j<6;j++){oval(115+j*29,311+j*3,9,9,0xe8b353);oval(115+j*29,311+j*3,6,6,0x263248);}B(445,322,73,39,0x753e2a);B(442,324,79,5,0xfbd06c);foreach(int x in new[]{454,480,500})B(x,322,5,39,0xc18a3c);for(int j=0;j<33;j++)oval(r.Next(446,520),r.Next(312,323),4,2,0xffdc70);break;
  case 7:
   bases=new[]{62,153,243,427,552};foreach(int x in bases){int y=r.Next(203,311);branch(x,362,x-12,y,4,0x39765b);oval(x-12,y,46,10,0x24674a);oval(x-15,y-4,40,7,0x79b45a);for(int j=-4;j<=4;j++){int u=x-12+j*8,v=y-47+Math.Abs(j)*7;Poly(0xca497d,x-24,y-6,u,v,u+8,v+9,x-5,y-5);branch(x-12,y-7,u,v+2,4,0xff9eb4);}oval(x-12,y-9,10,4,0xffdb67);}break;
  case 8:
   bases=new[]{71,146,211,437,520,583};foreach(int x in bases){int y=r.Next(231,313),k=r.Next(24,46);Poly(0x6960a2,x-11,365,x-4,y,x+5,y,x+14,366);branch(x-4,355,x,y,3,0x94dbec);oval(x,y,k,13,0x42dadf);for(int j=0;j<k;j++){int h=(int)Math.Sqrt(k*k-j*j);B(x-h,y-j,2*h,1,j<5?0x97fffa:j<17?0x347ebb:0x47529b);}for(int j=0;j<16;j++)oval(x+r.Next(-k/2,k/2),y-r.Next(6,k*3/4),2,1,0xa3fbff);}break;
  case 9:
   bases=new[]{83,203,453,547};foreach(int x in new[]{83,453}){int y=x==83?196:249,k=x==83?120:94;foreach(int u in new[]{x,x+k}){B(u-10,y,20,365-y,0x762e34);B(u-8,y,10,365-y,0xd65332);B(u-8,y,2,365-y,0xffb05c);B(u-14,329,28,34,0x34414d);}B(x-21,y+29,k+42,10,0xd05b32);B(x-32,y,64+k,14,0xa5402a);for(int j=-43;j<=k+43;j++){int h=Math.Max(0,Math.Abs(j-k/2)-k/2)/3;B(x+j,y-8-h,1,11,0x26233d);B(x+j,y-9-h,1,2,0x807489);}foreach(int u in new[]{x+22,x+k-22}){B(u,y+37,2,18,0x583831);oval(u,y+61,9,14,0xd1472f);oval(u,y+61,5,12,0xffbd48);B(u-5,y+74,11,3,0x422839);}}break;
  }
  // Root every cluster below the sand crest, breaking up the contact line.
  anchors=bases;foreach(int x in bases){for(int j=0;j<6;j++){int u=x+r.Next(-34,35),k=r.Next(9,27);Bluff(u,365,k,r.Next(17,38),r);}}
 }
 
 // The sand follows the actual contact points of the scene.
 void Ground(int id){
  var r=new Random(900+id);int[] crest=new int[640];
  for(int x=0;x<640;x++){
   double ridge=0;foreach(int center in anchors){double dist=(x-center)/45.0;ridge=Math.Max(ridge,Math.Exp(-dist*dist));}
   int y=crest[x]=350+(int)(5*Math.Sin(.025*x)+2*Math.Cos(.069*x)-ridge*(id==4||id==5||id==7||id==8?0:8))+r.Next(3);
   bool cool=id==2||id==8;
   B(x,y,1,70,cool?0x463f57:0x74505a);B(x,y,1,35+r.Next(7),cool?0x695970:0xa87362);
   B(x,y,1,19+r.Next(6),cool?0x93879b:0xd29871);B(x,y,1,8+r.Next(4),cool?0xb7acc2:0xedb981);
   B(x,y,1,2,cool?0xe0d1da:0xffdeaa);
   if(ridge>.32){B(x,y,1,3+r.Next(4),cool?0x686076:0xa97859);if(r.Next(4)==0)B(x,y-1,2,2,cool?0xaa9db9:0xe3b476);}
  }
  for(int j=0;j<930;j++){int x=r.Next(640),y=r.Next(crest[x]+3,400);B(x,y,r.Next(1,4),1,j%3==0?0xf3c38e:0x855d5a);}
  foreach(int center in anchors)for(int j=0;j<28;j++){
   int x=Math.Max(6,Math.Min(633,center+r.Next(-46,47))),y=crest[x]+r.Next(2,22),k=r.Next(2,9);
   B(x-k,y,k*2+4,2,0x795854);B(x-k,y-k/2,k*2,k/2+1,0x425362);B(x-k+1,y-k/2-1,k,2,0x92a4a0);
   if(j%5==0){int h=r.Next(7,18);if(!plants)continue;Poly(0x196254,x-3,y,x-9,y-h,x,y-4,x+5,y-h-3,x+3,y);B(x-1,y-7,1,6,0x8eca67);}
  }
 }
 int[] anchors;readonly Bitmap[] thumbs=new Bitmap[10];
 // Landscapes with their own small drawings go into the wallpaper at an exact 4x scale; the sand then covers their feet.
 void Bed(int id){
  if(id==4||id==5||id==7||id==8){
   g.ScaleTransform(4,4);Sand();NewArt(id);return;
  }
  SetPiece(id);Ground(id);
 }
 void GalleryBed(int id){
  if(thumbs[id]!=null){g.DrawImageUnscaled(thumbs[id],0,0);return;}var saved=g;
  using(var img=new Bitmap(640,400)){
   try{using(g=Graphics.FromImage(img)){g.Clear(Color.Transparent);Bed(id);}}finally{g=saved;}
   thumbs[id]=new Bitmap(164,104);using(var small=Graphics.FromImage(thumbs[id])){small.InterpolationMode=InterpolationMode.NearestNeighbor;small.PixelOffsetMode=PixelOffsetMode.Half;small.DrawImage(img,new Rectangle(0,0,164,104));}g.DrawImageUnscaled(thumbs[id],0,0);
  }
 }
 void Coast(){
  var r=new Random(378);garden=new Bitmap(640,400);lagoon=new Bitmap(640,400);
  using(g=Graphics.FromImage(garden)){
   g.Clear(Color.Magenta);
   // Landscapes with their own 164x104 drawings: the wallpaper is the small tank's reef layer at 4x (sand included).
   if(!decor){if(landscape==4||landscape==5||landscape==7||landscape==8){g.ScaleTransform(4,4);Sand();return;}anchors=new int[0];Ground(0);return;}
   if(landscape!=0){Bed(landscape);return;}
   Bluff(93,360,105,116,r);Bluff(157,360,84,88,r);Bluff(521,360,89,64,r);Bluff(583,360,80,91,r);
   for(int j=0;j<59;j++){int hw=15+(int)(19*Math.Sqrt(1-Math.Pow(j/59.0,2)));B(129-hw,355-j,hw*2,1,0x132439);B(133-hw,355-j,hw*2-7,1,0x0b1d30);}
   Bluff(114,302,75,46,r);Bluff(83,364,56,82,r);Bluff(169,364,49,68,r);Bluff(198,362,61,35,r);Bluff(472,360,58,38,r);
   for(int x=0;x<640;x++){int y=351+(int)(6*Math.Sin(.025*x)+3*Math.Cos(.046*x))+r.Next(3);B(x,y,1,65,0x725464);B(x,y,1,32+r.Next(7),0xa76e62);B(x,y,1,17+r.Next(8),0xd7996e);B(x,y,1,7+r.Next(5),0xedbd80);B(x,y,1,2,0xffe5ab);}
   for(int j=0;j<900;j++){int x=r.Next(640),y=r.Next(361,400);B(x,y,r.Next(1,5),1,j%3==0?0xf2be88:0x945d59);}
   for(int j=0;j<45;j++){int x=r.Next(640),y=r.Next(357,390),k=r.Next(3,10);B(x-k,y,2*k,2,0x714f57);B(x-k+1,y-k/2,2*k-2,k/2+1,0x526579);B(x-k+2,y-k/2-1,k,2,0x9daab1);}
  }
 }
 void Reed(int x,int y,int height,int seed){
  for(int n=-3;n<=3;n++){
   int h=height*(13-Math.Abs(n)*2)/13;double sway=Math.Sin(t*.041+seed+n*.39);
   for(int j=0;j<h;j++){
    double u=j/(double)h;int a=x+n*2+(int)(u*(n*8+sway*9+5*Math.Sin(u*6+seed+t*.027)));
    int w=1+(int)((3+seed%3)*Math.Sin(Math.PI*u));
    Leaf(a-w,y-j,w*2+1,1,n%2==0?0x14595a:0x246e60);Leaf(a-w+1,y-j,w,1,n%2==0?0x24a078:0x65bb69);Leaf(a-w,y-j,1,1,0xb9e678);
   }
  }
 }
 // Individual pixel silhouettes. The last few tail columns flex with each beat.
static readonly string[][] pets={
 new[]{
 "          ####",
 "        ##hhha##",
 "       #haaaaabb###",
 " ##   #aawwhaawwhha#",
 " #h# #aawwwaawwhaaaa#",
 " #aa#baawwaaaawwaaaa#",
 "  #aaaawwaaaaawwawkaa#",
 "  #hbaawwaaaaawwakkaa#",
 " #aa#bbwwbbbbaawwaaa#",
 " #b# #bbwwwwwwwwwww#",
 " ##   ##bswwwwwww##",
 "        ##bb#####",
 "          ##"},
 new[]{
 "             ##",
 "           ##ah#",
 "          #ahaa#",
 "  ##     #whaaaa##",
 " #hh##  #wwwwaaahh#",
 " #aaah##wwwwwwaawww#",
 "  #baah#waawwwwwwwww#",
 "   #baaawaawwaaawwwww#",
 "  #aaah#wwwwwaaawwkww#",
 " #ahbb#swwwwwwwwwkkww#",
 " #ab## #swwwwwwwwaaw#",
 "  ##    #sswwwwwwww#",
 "         ##sswwww##",
 "           #a####",
 "          #b#",
 "          ##"},
 new[]{
 "           ####",
 " ##       #haaa####",
 " #h##   ##ahhhhhhhh##",
 " #aah###aaaabbbbaaaah##",
 "  #baaaaaaaaaaaaaaaawka#",
 "   #hhhhhhhhhhhhhhhhkka#",
 "  #aabbbbaaaaawwwwwwwww#",
 " #ab#  ##bbbbsswwwwww##",
 " ##      ##bb#######",
 "           ##"},
 new[]{
 "          ##",
 "          #h#",
 "          #ha#",
 "         #haa#",
 "        #hbaa##",
 " #     #ahbaahh##",
 " #h#  #aahbaaaabh#",
 " #ah##aahhbaaaabaa#",
 "  #aaahhaabaaabawka#",
 " #ah##aaaaabaaabkka#",
 " #b#  #bbbaabaawwa#",
 " #     #sswwwwwww#",
 "        #sswwww##",
 "         #sb###",
 "          #b#",
 "          #a#",
 "          #a#",
 "           #"}
};
static readonly int[][] hues={
 new[]{0x532637,0xff892e,0xd84326,0xffd471,0xfff7df,0xffc18f},
 new[]{0x542c49,0xff695b,0xd83854,0xffb493,0xfff9e9,0xeac0d0},
 new[]{0x182952,0x3288da,0x584099,0x64f4ee,0xd9fcff,0x6fc9ed},
 new[]{0x493348,0xffbd37,0x995035,0xffed8b,0xfff4ba,0xf68c40}};
 readonly Bitmap[,,,] poses=new Bitmap[N,7,3,2];
 Bitmap Pose(int i,int bend,int stroke,bool asleep){
  int z=asleep?1:0;var cached=poses[i,bend+3,stroke+1,z];if(cached!=null)return cached;
  if(i>=4)return poses[i,bend+3,stroke+1,z]=Breed(i,stroke,asleep);var rows=pets[i];var palette=hues[i];var img=new Bitmap(52,44);
  using(var pen=Graphics.FromImage(img)){
   Action<int,int,int,int,int> block=(x,y,w,h,c)=>{using(var brush=new SolidBrush(C(c)))pen.FillRectangle(brush,x,y,w,h);};
   int eyeX=0,eyeY=0;
   for(int y=0;y<rows.Length;y++)for(int x=0;x<rows[y].Length;x++){
    char ch=rows[y][x];if(ch==' ')continue;
    int shift=(int)Math.Round(bend*Math.Max(0,6-x)/5.0);
    int px=2*x,py=22-rows.Length+2*y+shift;
    if(ch=='k'&&eyeX==0){eyeX=px;eyeY=py;}
    int idx="#abhws".IndexOf(ch);block(px,py,2,2,idx<0?palette[1]:palette[idx]);
   }
   Eye(pen,i,eyeX+1,eyeY+1,false); if(asleep){block(eyeX-1,eyeY,6,4,palette[4]);for(int j=0;j<4;j++){block(eyeX+j,eyeY+j,1,1,palette[0]);block(eyeX+3-j,eyeY+j,1,1,palette[0]);}}
   else{block(eyeX-4,eyeY+5,4,1,i==2?0x79ecff:0xff8360);}
   int fx=eyeX-10,fy=eyeY+4;for(int u=0;u<7;u++){int v=fy+(int)Math.Round(u*(1+stroke)*.35);block(fx-u,v,1,4-u/3,palette[2]);block(fx-u,v,1,1,palette[3]);}
  }
  poses[i,bend+3,stroke+1,z]=img;return img;
 }
  // A travelling wave is anchored behind the eye. Draw at display resolution
 // so a slow glide can advance one physical pixel instead of four.
 
  readonly Bitmap[,,] detailed=new Bitmap[N,3,2];
 static Color Light(Color col,int amount){
  int k=Math.Abs(amount),target=amount<0?0:255;
  return Color.FromArgb((col.R*(100-k)+target*k)/100,(col.G*(100-k)+target*k)/100,(col.B*(100-k)+target*k)/100);
 }
 Bitmap DetailPose(int i,int stroke,bool gone){
  int state=gone?1:0;var ready=detailed[i,stroke+1,state];if(ready!=null)return ready;
  var src=Pose(i,0,stroke,gone);var img=new Bitmap(104,88);
  int eyeX=i<4?0:2*(29+patterns[i-4,0]-6)+2,eyeY=i<4?0:(i==9?38:42);
  if(i<4){var lines=pets[i];for(int y=0;y<lines.Length;y++){int col=lines[y].IndexOf((char)107);if(col>=0){eyeX=col*4+3;eyeY=(22-lines.Length+2*y)*2+3;break;}}} int radius=i<4?new[]{15,16,11,15}[i]:patterns[i-4,1]*2;
  for(int y=0;y<88;y++)for(int x=0;x<104;x++){
   int u=x/2,v=y/2;var col=src.GetPixel(u,v);if(col.A==0)continue;
   if(col.R+col.G+col.B<134){img.SetPixel(x,y,col);continue;}
   int delta=0;
   if(x<28){
    double ray=Math.Atan2(y-44,31-x);int stripe=(int)Math.Floor(24+ray*(i==6?10:7));
    delta=stripe%3==0?19:stripe%3==1?-13:0;
    if(i==5&&x<17&&(x-11)*(x-11)+(y%12-6)*(y%12-6)<7)col=C(0xffce58);
   }else if(x<eyeX-6&&Math.Abs(y-44)<radius){
    int step=i==9?8:i==8?5:6;int row=(y+2)/4;int q=(x+((row&1)*step/2))%step;
    int arc=(y+2)%4+(q==0||q==step-1?1:0);
    delta=(44-y)*11/radius;
    if(arc==3)delta-=i==9?25:10;
    if(arc==1&&q>0&&q<step/2)delta+=i==9?34:16;
    if(y>44+radius/2)delta+=12;
    if(i==10&&((x*17+y*13)%59==0))col=C(0xc2fff1);
   }else if(Math.Abs(y-44)>=radius){delta=(x+y/3)%5==0?25:-6;}
   if(v>0&&y%2==0&&src.GetPixel(u,v-1).A==0)delta=32;
   img.SetPixel(x,y,Light(col,delta));
  }
  if(i==14){eyeX=73;eyeY=39;}if(!gone&&eyeX>0){using(var pen=Graphics.FromImage(img)){
   Eye(pen,i,eyeX,eyeY,true); for(int k=0;k<7;k++){int xx=eyeX-10+Math.Abs(3-k)/2,yy=eyeY+2+k;var col=img.GetPixel(xx,yy);if(col.A>0)img.SetPixel(xx,yy,Light(col,-26));}
  }}
  detailed[i,stroke+1,state]=img;return img;
 }
  // Wallpaper only. Warp the fin tips in the detailed sprite, leaving the body anchored.
 sealed class Veil {
  readonly Bitmap output=new Bitmap(104,88,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  readonly int[][] original=new int[3][];
  readonly int[] pixels=new int[104*88];
  readonly int[] shift=new int[88];
  readonly int species;
  readonly double strength,rate;
  public Veil(int id){species=id;strength=id==6?5.8:id==4?4.6:id==5?3.6:3.1;rate=id==6?.069:id==5?.092:id==4?.061:.054;}
  public void Release(){output.Dispose();}
  public Bitmap Flow(Bitmap src,int stroke,double time,double beat,double drive){
   var rect=new Rectangle(0,0,104,88);var format=System.Drawing.Imaging.PixelFormat.Format32bppArgb;
   int slot=stroke+1;int[] data=original[slot];
   if(data==null){data=original[slot]=new int[pixels.Length];var raw=src.LockBits(rect,System.Drawing.Imaging.ImageLockMode.ReadOnly,format);try{System.Runtime.InteropServices.Marshal.Copy(raw.Scan0,data,0,data.Length);}finally{src.UnlockBits(raw);}}
   int root=species==3?23:species==5?37:species==6?36:33;
   double phase=time*rate+species*1.31,amp=strength*(.85+.24*drive);
   for(int y=0;y<88;y++){
    double r=Math.Max(0,Math.Abs(y-44)-(species==3?13:16))/28.0;
    shift[y]=(int)Math.Round(r*r*amp*1.6*(Math.Sin(phase-3.5*r+(y<44?1.4:0))-.55));
   }
   Array.Copy(data,pixels,data.Length);
   for(int x=0;x<74;x++){
    double u=Math.Max(0,1.0-x/(double)root);
    double lag=phase-3.7*u;
    double wave=amp*u*(.86*Math.Sin(lag)+.24*Math.Sin(beat-3*u));
    double spread=amp*u*(.68*Math.Cos(lag+.4));
    for(int y=0;y<88;y++){
     int xx=x;
     if((species==6||species==3||species==4)&&x>=root-8){int taper=Math.Max(0,Math.Min(8,Math.Min(x-root+8,73-x)));xx-=shift[y]*taper/8;}
     int yy=y;
     if(x<root){double edge=(y-44)/32.0;yy-=(int)Math.Round(wave+edge*spread+edge*edge*amp*u*.33*Math.Sin(lag+edge*3));}
     pixels[y*104+x]=yy<0||yy>=88||xx<0?0:data[yy*104+xx];
    }
   }
   var bits=output.LockBits(rect,System.Drawing.Imaging.ImageLockMode.WriteOnly,format);try{System.Runtime.InteropServices.Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);}finally{output.UnlockBits(bits);}return output;
  }
 }
 readonly Veil[] veils=new Veil[N];
 void SwimFrame(Graphics dest,Size size,int i,Dot p,bool gone){if(i==9){DrawGold(dest,size,p,gone);return;}
  double phase=p.beat+1.74*i;
  int stroke=gone?0:(int)Math.Round(Math.Cos(phase-.7));
  Bitmap shape=p.look.Apply(DetailPose(i,stroke,gone),i);if(!gone&&i>=3&&i<=6){if(p.look.veil==null)p.look.veil=new Veil(i);shape=p.look.veil.Flow(shape,stroke,t,p.beat,p.power);}
  double scale=p.look.scale*sizes[i]*Math.Min(size.Width/640.0,size.Height/400.0);
  int cx=(int)Math.Round(p.x*size.Width/164.0),cy=(int)Math.Round(p.y*size.Height/104.0);
  int mid=i==2?27:24;
  double drive=gone?0:p.power,lean=gone?0:p.pitch;
  var state=dest.Save();dest.TranslateTransform(cx,cy);dest.ScaleTransform(p.side,gone?-1:1);
  int height=(int)Math.Round(44*scale);
  // Side view: the tail foreshortens as it swings into depth. Anchor the head.
  int first=0,left=0,lastY=0;
  for(int x=0;x<=52;x++){
   double u=Math.Max(0,(36.0-x)/36.0);
   double angle=phase-2.5*u;
   double fold=Math.Sin(angle);
   double reach=drive*u*u*(.6+4.4*fold*fold);
   int edge=(int)Math.Round((x-mid+reach)*scale);
   int y=(int)Math.Round(scale*(drive*.85*u*u*fold+(x-mid)*lean))-height/2;
   if(x==0){left=edge;lastY=y;continue;}
   if(x==52||y!=lastY||x%4==0){
    if(edge>left)dest.DrawImage(shape,new Rectangle(left,lastY,edge-left,height),first*2,0,(x-first)*2,88,GraphicsUnit.Pixel);
    first=x;left=edge;lastY=y;
   }
  }
dest.Restore(state);
 }
 [System.Runtime.InteropServices.DllImport("gdi32.dll")]static extern int StretchDIBits(IntPtr dc,int x,int y,int width,int height,int sx,int sy,int sw,int sh,IntPtr pixels,[System.Runtime.InteropServices.In]int[] header,int usage,int op);
 readonly int[] dibHeader={40,640,-400,0x200001,0,0,0,0,0,0};
 void BlitLagoon(Graphics screen,Size size){
  var frameData=lagoon.LockBits(new Rectangle(0,0,640,400),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  int lines=0;
  try{IntPtr dc=screen.GetHdc();try{lines=StretchDIBits(dc,0,0,size.Width,size.Height,0,0,640,400,frameData.Scan0,dibHeader,0,0xcc0020);}finally{screen.ReleaseHdc(dc);}}
  finally{lagoon.UnlockBits(frameData);}
  if(lines==0||lines== -1)screen.DrawImage(lagoon,new Rectangle(Point.Empty,size));
 }
 readonly Dictionary<int,SolidBrush> reefBrushes=new Dictionary<int,SolidBrush>();
 void Leaf(int x,int y,int width,int height,int color){SolidBrush brush;if(!reefBrushes.TryGetValue(color,out brush)){brush=new SolidBrush(C(color));reefBrushes.Add(color,brush);}g.FillRectangle(brush,x,y,width,height);}
 void Lagoon(Graphics screen,Size size){
  if(garden==null)Coast();
  using(g=Graphics.FromImage(lagoon)){
   g.DrawImageUnscaled(garden,0,0);
   // The same plants, bubbles, surface and food as the small tank, at 4x.
   var scale=g.Save();g.ScaleTransform(4,4);if(plants)Flora(landscape,false);if(bubbles)Bubbles();Surface();FoodBits();g.Restore(scale);
  }
  screen.InterpolationMode=InterpolationMode.NearestNeighbor;screen.PixelOffsetMode=PixelOffsetMode.Half;BlitLagoon(screen,size);foreach(var swimmer in fish)SwimFrame(screen,size,swimmer.kind,swimmer,swimmer.lost);
  if(scoop!=null||drops.Count>0||rings.Count>0){var state=screen.Save();g=screen;screen.SmoothingMode=SmoothingMode.None;screen.ScaleTransform(size.Width/164f,size.Height/104f);if(scoop!=null)scoop.Draw();DrawSplashes();screen.Restore(state);}
 }
void DrawTank(PaintEventArgs e,Size canvas,bool wide){if(wide){Lagoon(e.Graphics,canvas);return;}bool gone=dead;using(g=Graphics.FromImage(frame)){g.Clear(Color.Transparent);g.DrawImageUnscaled(backing,0,0);if(plants)Flora(landscape,false);
 if(bubbles)Bubbles();Surface();FoodBits();
 if(!wide)DrawRim(rim);} Graphics screen=e.Graphics;var original=screen.Save();screen.ScaleTransform(canvas.Width/492f,canvas.Height/312f);
screen.InterpolationMode=InterpolationMode.NearestNeighbor;screen.PixelOffsetMode=PixelOffsetMode.Half;
screen.DrawImage(frame,new Rectangle(0,0,492,312));
bool entry=drops.Count>0||rings.Count>0;
foreach(var p in fish){int i=p.kind;gone=p.lost;if(p.entering)entry=true;var state=screen.Save();if(i==9){screen.ResetTransform();DrawGold(screen,canvas,p,gone);screen.Restore(state);continue;}
 double bob=gone||p.entering?0:1.35*Math.Sin(i+t*.1);
 // Snap the sprite origin and dimensions once in device pixels.
 screen.ResetTransform();
 int cx=(int)Math.Round(p.x*canvas.Width/164.0);
 int cy=(int)Math.Round((p.y+bob)*canvas.Height/104.0);
 int fw=(int)Math.Round(16.0*Math.Min(canvas.Width/164.0,canvas.Height/104.0));
 int fh=(int)Math.Round(10.0*Math.Min(canvas.Width/164.0,canvas.Height/104.0));
 var mini=FishImage(i,fw,fh,p.side<0,gone,p.beat,p.look);int margin=(int)Math.Ceiling(canvas.Width*5.0/164);cx=Math.Max(margin+mini.Width/2,Math.Min(cx,canvas.Width-margin-(mini.Width+1)/2));if(!p.entering&&(scoop==null||!scoop.caught.Contains(p)))cy=Math.Max((int)Math.Round(canvas.Height*6.0/104)+mini.Height/2,cy);screen.DrawImageUnscaled(mini,cx-mini.Width/2,cy-mini.Height/2);screen.Restore(state);
}
// Frame in front of the fish, except while netting or while fish drop in: those fish have to pass over the top bar.
if(scoop==null&&!entry)screen.DrawImage(RimLayer(),new Rectangle(0,0,492,312));
if(wide){screen.Restore(original);return;}var overlay=screen.Save();g=screen;g.ScaleTransform(3,3);
if(hidden){int x=mouse.X/3-5,y=mouse.Y/3-7;B(x,y,11,13,0x422747);B(x+1,y+2,9,10,0xff8a32);B(x+1,y+4,9,6,0xffeda9);B(x+1,y,9,2,0xff5252);B(x+4,y+5,4,3,0xbe4832);B(x+2,y+5,2,3,0xbe4832);B(x+6,y+5,1,1,0xffffff);B(x+2,y+14,2,2,0xffae45);B(x+6,y+16,2,2,0xffae45);}
 if(scoop!=null)scoop.Draw();DrawSplashes();
 screen.Restore(overlay);screen.Restore(original);}
 void HideArrow(bool b){if(b==hidden)return;if(b)Cursor.Hide();else Cursor.Show();hidden=b;}
  readonly NotifyIcon tray=new NotifyIcon();
  class WallView:Form{
  Tank tank;public IntPtr parent;public int frames;
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr FindWindow(string c,string n);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr FindWindowEx(IntPtr p,IntPtr a,string c,string n);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,int m,IntPtr a,IntPtr b,int flags,int time,out IntPtr r);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SetParent(IntPtr h,IntPtr p);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr h);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int i);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr h,ref Point p);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int b,int flags);
  public bool Valid{get{return IsHandleCreated&&GetParent(Handle)==parent;}}
  public void Display(bool show){SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,show?87:151);}
  public bool Attach(Tank t){
   tank=t;ShowInTaskbar=false;DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;
   IntPtr z=IntPtr.Zero,pm=FindWindow("Progman",null),r,after=z;
   if(pm==z)return false;
   for(int i=0;i<2;i++)SendMessageTimeout(pm,0x52c,new IntPtr(13),new IntPtr(i),2,800,out r);
   var icons=FindWindowEx(pm,z,"SHELLDLL_DefView",null);
   if(icons!=z&&(GetWindowLong(pm,-20)&0x200000)!=0){parent=pm;after=icons;}
   else for(var top=GetWindow(pm,0);top!=z;top=GetWindow(top,2))if(FindWindowEx(top,z,"SHELLDLL_DefView",null)!=z){parent=FindWindowEx(z,top,"WorkerW",null);break;}
   var b=Screen.PrimaryScreen.Bounds;Point p=b.Location;
   if(parent==z||!ScreenToClient(parent,ref p))return false;
   ClientSize=b.Size;var h=Handle;SetWindowLong(h,-16,(GetWindowLong(h,-16)&0x7fffffff)|0x40000000);SetParent(h,parent);
   if(!Valid)return false;
   SetWindowLong(h,-20,GetWindowLong(h,-20)|0x8080020);
   return SetLayeredWindowAttributes(h,0xff00ff,255,1)&&SetWindowPos(h,after,p.X,p.Y,b.Width,b.Height,0x70)&&(after==z||GetWindow(h,3)==icons);
  }
  protected override void OnPaint(PaintEventArgs e){DrawTank(e,ClientSize,false);}void DrawTank(PaintEventArgs e,Size canvas,bool wide){frames++;tank.DrawTank(e,ClientSize,true);}
 }
 WallView wall;bool shown;ToolStripMenuItem option;
  sealed class Air:Form{
  Tank t;IntPtr list;long next;bool pending,inList;
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr FindWindowEx(IntPtr p,IntPtr a,string c,string n);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int i);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SetParent(IntPtr h,IntPtr p);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr h);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr h,ref Point p);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int b,int flags);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);

  public Air(Tank owner){t=owner;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;BackColor=Color.Black;Cursor=Cursors.Default;}
  // The desktop icon list, while it is showing: Explorer hides it when "show desktop icons" is off.
  IntPtr IconList(){IntPtr z=IntPtr.Zero;for(var h=GetWindow(t.wall.parent,0);h!=z;h=GetWindow(h,2)){var v=FindWindowEx(h,z,"SHELLDLL_DefView",null);if(v==z)continue;var l=FindWindowEx(v,z,"SysListView32",null);if(l!=z&&IsWindowVisible(l))return l;}return z;}
  // Inside the icon list the strip is a sibling of the icons; without icons it lives on the wallpaper's own desktop layer.
  public bool Start(){
   list=IconList();inList=list!=IntPtr.Zero;IntPtr parent=inList?list:t.wall.parent;
   var rect=Screen.PrimaryScreen.Bounds;Point pos=rect.Location;if(parent==IntPtr.Zero||!ScreenToClient(parent,ref pos))return false;
   ClientSize=new Size(rect.Width,(rect.Height*8+103)/104);var hwnd=Handle;
   SetWindowLong(hwnd,-16,(GetWindowLong(hwnd,-16)&0x7fffffff)|0x40000000);SetParent(hwnd,parent);if(GetParent(hwnd)!=parent)return false;
   SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x8080000);
   if(!SetLayeredWindowAttributes(hwnd,0,1,2))return false;
   return SetWindowPos(hwnd,inList?IntPtr.Zero:t.wall.Handle,pos.X,pos.Y,Width,Height,0x30);
  }
  public void UpdateArea(){
   if(!IsHandleCreated)return;
   if((IconList()!=IntPtr.Zero)!=inList){if(!Start()){if(next!=0)SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,151);next=0;return;}UpdateArea();return;}
   if(!t.shown||t.dead){if(next!=0)SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,151);next=0;return;}
   long now=DateTime.UtcNow.Ticks;if(now<next)return;next=now+TimeSpan.TicksPerSecond;
   if(!inList){Region=null;SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,87);return;}
      if(pending)return;
   pending=true;IntPtr desktopList=list;
   System.Threading.ThreadPool.QueueUserWorkItem(delegate{
    List<Rectangle> boxes=new List<Rectangle>();
    try{
     var root=System.Windows.Automation.AutomationElement.FromHandle(desktopList);
     var icons=root.FindAll(System.Windows.Automation.TreeScope.Children,new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.ListItem));
     foreach(System.Windows.Automation.AutomationElement item in icons){var r=item.Current.BoundingRectangle;if(!r.IsEmpty)boxes.Add(new Rectangle((int)r.Left-4,(int)r.Top-4,(int)r.Width+8,(int)r.Height+8));}
    }catch{boxes=null;}
    try{BeginInvoke(new Action(delegate{
     pending=false;if(IsDisposed||!IsHandleCreated||!t.shown||t.dead)return;
     if(boxes==null){SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,151);return;}
     var mask=new Region(ClientRectangle);Point origin=PointToScreen(Point.Empty);
     foreach(Rectangle r in boxes)mask.Exclude(new Rectangle(r.X-origin.X,r.Y-origin.Y,r.Width,r.Height));
     Region=mask;SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,83);
    }));}catch(InvalidOperationException){}
   });
  }bool Above(Point p){int x=Math.Max(4,(p.X*164/Width-4)/3*3+4);return ClientRectangle.Contains(p)&&p.Y*104<(7+(int)Math.Round(Math.Sin(x*.25+t.t*.09)))*t.wall.Height;}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left&&t.shown&&!t.dead&&Above(e.Location)&&(Region==null||Region.IsVisible(e.Location))){t.Drop(e.X*164/Width);for(int i=Math.Max(0,t.food.Count-9);i<t.food.Count;i++)t.food[i].y=e.Y*104.0/t.wall.Height+t.rng.NextDouble();}}
  protected override void WndProc(ref Message m){if(m.Msg==33){m.Result=new IntPtr(3);return;}if(m.Msg==132&&t!=null&&t.wall!=null&&!Above(PointToClient(new Point((short)(m.LParam.ToInt64()&65535),(short)((m.LParam.ToInt64()>>16)&65535))))){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
 }
 Air air;
 void EndAir(){if(air!=null){air.Dispose();air=null;}}
 void SwitchWall(){EndAir();
  if(wall!=null){var previous=wall;wall=null;previous.Dispose();option.Checked=false;clock.Interval=15;Show();clock.Start();return;}
  var v=new WallView();if(!v.Attach(this)){v.Dispose();tray.ShowBalloonTip(3000,"PixelReef","Desktop layer unavailable",ToolTipIcon.Info);return;}
  wall=v;foreach(var swimmer in fish)swimmer.u=0;option.Checked=shown=true;UpdateAir();HideArrow(false);moving=false;Hide();clock.Interval=15;clock.Start();
 }
 void QuitAll(){if(prefs!=null) prefs.Close();Close();Application.ExitThread();} void ToggleTank(){if(wall!=null){shown=!shown;wall.Display(shown);if(air!=null)air.UpdateArea();clock.Enabled=shown;return;}
  if(Visible){
   moving=false;HideArrow(false);clock.Stop();Hide();
   WindowState=FormWindowState.Normal;
  }else{
   WindowState=FormWindowState.Normal;Show();if(!through)Activate();clock.Start();Invalidate();
  }
 }
 int percent=100; bool through;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int i);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int i,int v);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(IntPtr h,int key,byte alpha,int flags);
  bool bubbles=true,plants=true,decor=true;
 int glass;
 readonly Bitmap backing=new Bitmap(164,104);
 // The rim on its own transparent layer, drawn over the fish so a nose that reaches the border or a corner
 // lantern goes behind the frame instead of through it. Rebuilt when the rim changes.
 Bitmap rimLayer;int rimLayerId=-1;
 Bitmap RimLayer(){if(rimLayerId!=rim){if(rimLayer!=null)rimLayer.Dispose();rimLayer=new Bitmap(164,104);using(g=Graphics.FromImage(rimLayer)){g.Clear(Color.Transparent);DrawRim(rim);}rimLayerId=rim;}return rimLayer;}
 string glassPath=Path.Combine(dir,"glass-options.txt");
 void LoadGlass(){
  try{if(!File.Exists(glassPath))return;var v=File.ReadAllText(glassPath).Split(',');int n;if(v.Length==4&&int.TryParse(v[3],out n)){bubbles=v[0]!="0";plants=v[1]!="0";decor=v[2]!="0";glass=Math.Max(0,Math.Min(100,n));}}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void SaveGlass(){try{File.WriteAllText(glassPath,(bubbles?"1,":"0,")+(plants?"1,":"0,")+(decor?"1,":"0,")+glass);}catch(Exception ex){MessageBox.Show(prefs,ex.Message);}}
 void Backing(){using(var bg=Graphics.FromImage(backing)){
  bg.Clear(Color.Transparent);
  var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=Math.Max(1f/255,1-glass/100f);
  using(var attr=new System.Drawing.Imaging.ImageAttributes()){attr.SetColorMatrix(matrix);bg.DrawImage(scene,new Rectangle(0,0,164,104),0,0,164,104,GraphicsUnit.Pixel,attr);}
  bg.DrawImageUnscaled(reef,0,0);
 }}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc,IntPtr pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 bool Present(){
  var size=ClientSize;if(size.Width<1||size.Height<1)return false;
  using(var layer=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
   using(var ctx=Graphics.FromImage(layer))DrawTank(new PaintEventArgs(ctx,ClientRectangle),size,false);
   IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bmp=layer.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,bmp);
   try{var pt=Point.Empty;int blend=0x01ff0000;return UpdateLayeredWindow(Handle,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref pt,0,ref blend,2);}
   finally{SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);}
  }
 }
 void Pass(){
  int style=GetWindowLong(Handle,-20)&~0x80020;
  if(glass>0||through)style|=0x80000;if(through)style|=0x20;
  SetWindowLong(Handle,-20,style);
  if(through&&glass==0)SetLayeredWindowAttributes(Handle,0,255,2);
  Invalidate();
 }
 void RefreshGlass(int n){
  bool change=(glass==0)!=(n==0);glass=n;Backing();
  if(change){SetWindowLong(Handle,-20,GetWindowLong(Handle,-20)&~0x80000);Pass();}
  Invalidate();
 }
 Point Logical(Point p){return new Point(p.X*492/ClientSize.Width,p.Y*312/ClientSize.Height);}
 void ResizeTank(int n){
  percent=Math.Max(25,Math.Min(100,n));
  int w=(492*percent+50)/100,h=(312*percent+50)/100;
  var area=Screen.FromControl(this).WorkingArea;
  Bounds=new Rectangle(Math.Max(area.Left,Math.Min(Right,area.Right)-w),Math.Max(area.Top,Math.Min(Bottom,area.Bottom)-h),w,h);Invalidate();
 }
  Form prefs;
 bool localFood=true,deskFood=true;
 string prefsFile=Path.Combine(dir,"reef-options.txt");
 void SavePrefs(){try{File.WriteAllText(prefsFile,(TopMost?"1":"0")+(localFood?"1":"0")+(deskFood?"1":"0"));}catch(IOException e){MessageBox.Show(e.Message);}}
 void UpdateAir(){EndAir();if(wall==null||!deskFood||dead)return;try{air=new Air(this);if(!air.Start())EndAir();}catch{EndAir();}}
  int landscape,rim;
 string lookFile=Path.Combine(dir,"reef-look.txt");
 void LoadLook(){try{if(File.Exists(lookFile)){var v=File.ReadAllText(lookFile);if(v.Length==2&&v[0]>='0'&&v[0]<='9'&&v[1]>='0'&&v[1]<='9'){landscape=v[0]-'0';rim=v[1]-'0';}}}catch(IOException){}catch(UnauthorizedAccessException){}}
 void Pick(bool rocks,int id){
  if(rocks){landscape=id;Scenery();if(garden!=null){garden.Dispose();lagoon.Dispose();garden=null;lagoon=null;}}else rim=id;
  Invalidate();if(wall!=null)wall.Invalidate();
  try{File.WriteAllText(lookFile,landscape.ToString()+rim.ToString());}catch(Exception e){MessageBox.Show(prefs,e.Message);}
 }
 void BorderArt(int id){
  int[] c=id==1?new[]{0x472637,0x995439,0xffc271,0xdf9657}:id==2?new[]{0x144b58,0x279a94,0xbfffe2,0x79f3d9}:new[]{0x392249,0x98568b,0xffc9d7,0xe99abe};
  int edge=id==2?2:5;B(0,0,edge,104,c[0]);B(164-edge,0,edge,104,c[0]);B(edge-1,3,1,98,c[3]);B(164-edge,3,1,98,c[3]);
  B(6,13,1,18,0xbafff7);B(6,34,1,4,0xbafff7);
  foreach(int y in new[]{0,97}){B(0,y,164,7,c[0]);B(2,y+1,160,3,c[1]);B(3,y+1,158,1,c[2]);
   if(id==1)for(int j=5;j<160;j+=14){B(j,y+3,7,1,0x6b382a);B(j+4,y+2,6,1,c[3]);}
   if(id==2)for(int j=10;j<145;j+=25){B(j,y+3,9,1,c[3]);B(j+10,y+2,3,1,0xffffff);}
   if(id==3)for(int j=12;j<151;j+=20){B(j,y+1,3,5,c[3]);B(j-1,y+2,5,3,c[2]);B(j+1,y+3,1,1,0xffcf57);}
  }
  if(id!=2)foreach(int x in new[]{0,157})foreach(int y in new[]{0,96}){B(x,y,7,8,c[1]);B(x+2,y+2,3,3,c[2]);B(x+3,y+3,1,1,c[0]);}
 }
  static readonly int[][] springs={new[]{46,84,133},new[]{26,59,143},new[]{41,78,122},new[]{55,99,129},new[]{19,70,118},new[]{32,86,140},new[]{63,101,137},new[]{22,76,124},new[]{35,93,114},new[]{51,81,144}};
 static readonly int[][] beds={new[]{13,43,21,29,71,19,112,21,141,48,151,32},new[]{10,22,39,16,97,32,149,24},new[]{19,32,69,14,91,17,149,42},new[]{14,44,30,21,82,17,146,37},new[]{12,31,28,19,93,14,134,38,151,49},new[]{11,17,65,13,115,20,150,15},new[]{16,52,30,29,95,22,124,15,152,41},new[]{15,31,53,18,72,28,110,14,148,33},new[]{11,51,23,43,53,25,125,29,146,53},new[]{10,24,46,12,89,21,137,16,153,30}};
 void Flora(int id,bool big){var bed=beds[id];for(int k=0;k<bed.Length;k+=2){int x=bed[k],h=bed[k+1];if(big)Reed(x*640/164,355,h*3,k+id);else Plant(x,h);}}
 void Twig(int x,int y,int xx,int yy,int w,int dark,int light){int n=Math.Max(1,Math.Max(Math.Abs(xx-x),Math.Abs(yy-y)));for(int j=0;j<=n;j++){int a=x+(xx-x)*j/n,b=y+(yy-y)*j/n,h=Math.Max(1,w-(w-1)*j/n);B(a-h,b-h,2*h+1,2*h+1,dark);B(a-h,b-h,h,1,light);}}
 void Fan(int x,int y,int len,int depth,int dx,int dark,int light){int a=x+dx,b=y-len;Twig(x,y,a,b,depth,dark,light);if(depth>1){Fan(a,b,len*2/3,depth-1,-len/2,dark,light);Fan(a,b,len*2/3,depth-1,len/2,dark,light);}else B(a-1,b-2,3,3,light);}
 // ---- small-tank landscapes (164x104), drawn pixel by pixel so they stay crisp -----------------------------
 // The other landscapes are downscaled from the 640x400 wallpaper art; these four have their own drawings, which the
 // wallpaper reuses at an exact 4x scale (see Bed).
 void Oval(int cx,int cy,int rx,int ry,int c){for(int j=-ry;j<=ry;j++){int h=(int)(rx*Math.Sqrt(1-j*j/(double)(ry*ry)));B(cx-h,cy+j,2*h+1,1,c);}}
 void Dome(int cx,int cy,int rx,int ry,int c){for(int j=-ry;j<=0;j++){int h=(int)(rx*Math.Sqrt(1-j*j/(double)(ry*ry)));B(cx-h,cy+j,2*h+1,1,c);}}
 void Line(int x,int y,int xx,int yy,int c){int n=Math.Max(1,Math.Max(Math.Abs(xx-x),Math.Abs(yy-y)));for(int j=0;j<=n;j++)B(x+(xx-x)*j/n,y+(yy-y)*j/n,1,1,c);}
 // Driftwood branch: a dark silhouette twig with the lit body on top.
 void Wood(int x,int y,int xx,int yy,int w){Twig(x,y,xx,yy,w+1,0x2e1a14,0x2e1a14);Twig(x,y,xx,yy,w,0x6e4530,0x9c6644);}
 // A tuft of leaves at a branch tip.
 void Tuft(int x,int y){B(x-2,y-2,5,4,0x2f6b35);B(x-1,y-3,3,3,0x3c7a36);B(x-1,y-3,2,1,0x9ad85a);B(x+1,y-1,1,1,0x9ad85a);}
 // A branching coral: a two-pixel trunk with a side branch, four two-pixel branches that fork into one-pixel twigs;
 // every twig ends in a light polyp.
 void Coral(int x,int y,int len,int dx,int dark,int light){
  int mx=x+dx,my=y-len;Line(x,y,mx,my,dark);Line(x+1,y-1,mx+1,my,dark);Line(x,y,mx,my,light);
  var tips=new List<int[]>();
  int[] bx={mx-len/2,mx-len/4,mx+len/4,mx+len/2},by={my-len/3,my-len*2/3,my-len*2/3,my-len/3};
  for(int k=0;k<4;k++){
   Line(mx,my,bx[k],by[k],dark);Line(mx+1,my,bx[k]+1,by[k],dark);B((mx+bx[k])/2,(my+by[k])/2,1,1,light);
   int l=bx[k]-len/4,r=bx[k]+len/4,t=by[k]-len/4;Line(bx[k],by[k],l,t,dark);Line(bx[k],by[k],r,t,dark);tips.Add(new[]{l,t});tips.Add(new[]{r,t});
  }
  int sx=x+dx/2+(dx<0?len/2:-len/2),sy=y-len/2;Line(x+dx/2,y-len/2,sx,sy,dark);Line(x+dx/2,y-len/2+1,sx,sy+1,dark);
  Line(sx,sy,sx-len/4,sy-len/4,dark);Line(sx,sy,sx+len/4,sy-len/3,dark);tips.Add(new[]{sx-len/4,sy-len/4});tips.Add(new[]{sx+len/4,sy-len/3});B(sx,sy,2,2,light);
  foreach(var p in tips)B(p[0],p[1],2,2,light);
 }
 // A lily pad: an ellipse with a wedge cut toward `notch`, a dark rim, a lighter top and a few veins.
 void LilyPad(int cx,int cy,int rx,int ry,double notch){
  var pts=new List<int>();
  for(int layer=0;layer<3;layer++){
   int r2=rx-layer*2,sy=ry-(layer==2?1:0),oy=cy-layer;pts.Clear();pts.Add(cx);pts.Add(oy);
   for(int k=0;k<=20;k++){double a=notch+.45+(Math.PI*2-.9)*k/20.0;pts.Add(cx+(int)Math.Round(Math.Cos(a)*r2));pts.Add(oy+(int)Math.Round(Math.Sin(a)*sy));}
   Poly(layer==0?0x2a6e46:layer==1?0x4fa85c:0x8fd36a,pts.ToArray());
  }
  for(int k=0;k<4;k++){double a=notch+.9+k*1.3;B(cx+(int)(Math.Cos(a)*rx*.55),cy-1+(int)(Math.Sin(a)*ry*.55),2,1,0xc9f09a);}
 }
 // A water lily: two rings of petals around a yellow heart.
 void Lotus(int cx,int cy,int r){
  for(int k=0;k<8;k++){double a=k*Math.PI/4+.2;Poly(0xc9437f,cx+(int)(Math.Cos(a-.35)*2),cy+1+(int)(Math.Sin(a-.35)),cx+(int)(Math.Cos(a)*r),cy+1+(int)(Math.Sin(a)*r*.55),cx+(int)(Math.Cos(a+.35)*2),cy+1+(int)(Math.Sin(a+.35)));}
  for(int k=0;k<8;k++){double a=k*Math.PI/4;Poly(0xe65996,cx+(int)(Math.Cos(a-.4)),cy+(int)(Math.Sin(a-.4)),cx+(int)(Math.Cos(a)*(r-3)),cy+(int)(Math.Sin(a)*(r-3)*.6),cx+(int)(Math.Cos(a+.4)),cy+(int)(Math.Sin(a+.4)));}
  for(int k=0;k<6;k++){double a=k*Math.PI/3+.5;Poly(0xff9fc0,cx,cy-1,cx+(int)(Math.Cos(a)*(r/2)),cy-1+(int)(Math.Sin(a)*(r/2)*.7),cx+(int)(Math.Cos(a+.5)*(r/2)),cy-1+(int)(Math.Sin(a+.5)*(r/2)*.7));}
  B(cx-1,cy-2,3,3,0xffdf61);B(cx,cy-1,1,1,0xe0a020);
 }
 void NewArt(int id){
  if(id==4){
   // 沉木森林: one old driftwood tree — tapered trunk in four tones with bark cracks and a knot, gnarled branches, a
   // broken stub, roots in the sand, moss, ferns and a few sprouts.
   Poly(0x2e1a14,49,90,71,90,87,47,78,41);Poly(0x4a2a1e,51,89,69,89,85,47,79,43);Poly(0x6e4530,57,88,69,89,85,47,80,44);Poly(0x9c6644,52,88,57,88,80,44,78,43);
   for(int i=0;i<9;i++)B(54+i*2+(i%2),85-i*4,2,1,0xc48c5e);
   foreach(int[] c in new[]{new[]{58,84},new[]{60,78},new[]{63,72},new[]{66,66},new[]{68,60},new[]{71,54},new[]{74,49},new[]{76,45}})B(c[0],c[1],4,1,0x2e1a14);
   foreach(int[] c in new[]{new[]{64,76},new[]{70,62},new[]{73,52},new[]{61,81}})B(c[0],c[1],1,3,0x2e1a14);
   Oval(67,68,2,3,0x2e1a14);B(65,66,1,2,0xc48c5e);B(67,66,1,1,0x6e4530);
   Oval(74,58,2,4,0x1e0f0a);B(72,55,1,3,0x9c6644);B(74,54,2,1,0x9c6644);
   foreach(int[] c in new[]{new[]{56,86},new[]{59,80},new[]{62,74},new[]{70,60},new[]{73,52},new[]{77,47}})B(c[0],c[1],3,1,0x2e1a14);
   Wood(82,46,104,30,2);Wood(80,50,62,32,2);Wood(104,30,116,22,1);Wood(104,30,100,18,1);Wood(104,30,112,34,1);Wood(62,32,50,22,1);Wood(62,32,70,16,1);Wood(62,32,44,28,1);Wood(72,74,90,68,2);B(90,67,2,2,0xd9b08a);B(91,68,1,1,0x8a5a3a);
   Wood(56,90,28,95,4);Wood(66,90,96,97,4);Wood(54,89,38,82,3);Wood(70,89,82,84,3);Wood(120,91,144,86,2);
   foreach(int[] m in new[]{new[]{50,86},new[]{54,82},new[]{58,88},new[]{62,91},new[]{86,90},new[]{90,93},new[]{44,92},new[]{36,94},new[]{60,86},new[]{66,88},new[]{76,88},new[]{118,89},new[]{130,88}}){B(m[0],m[1],3,2,0x3c7a36);B(m[0],m[1]-1,2,1,0x9ad85a);}
   Fan(26,89,9,3,-2,0x2f6b35,0x8fd35c);Fan(146,89,10,3,2,0x2f6b35,0x8fd35c);Fan(100,89,7,2,1,0x3a7a3c,0x9ad85a);
   Tuft(116,21);Tuft(50,21);Tuft(100,17);Tuft(70,15);
  }else if(id==5){
   // 珊瑚花园: a reef mound carrying slim branching corals, brain corals, tube corals, a table coral, an anemone, a starfish.
   Dome(84,88,46,10,0x345a78);Dome(84,88,42,7,0x44799a);Dome(84,88,38,3,0x5a8fae);
   Coral(30,89,17,-3,0xc23a5e,0xff9f7a);Coral(62,82,13,2,0xd97a2e,0xffc27a);Coral(122,89,16,3,0x8a4fb8,0xd9a8ff);Coral(150,89,9,-1,0xc23a6e,0xff9fb8);Coral(96,80,8,1,0xe9c23a,0xfff0a0);
   Dome(50,89,12,7,0xd9a24a);for(int j=0;j<3;j++)for(int k=0;k<5;k++)B(42+k*4+(j%2)*2,86-j*2,2,1,0xa8702a);B(44,83,5,1,0xf0c878);B(46,82,2,1,0xf0c878);
   Dome(140,89,9,6,0xc9603a);for(int j=0;j<2;j++)for(int k=0;k<4;k++)B(134+k*4+(j%2)*2,87-j*2,2,1,0x8f3f22);B(138,85,3,1,0xf0a080);
   foreach(int[] k in new[]{new[]{36,90},new[]{74,91},new[]{130,91},new[]{157,90}}){B(k[0],k[1],4,2,0x3a5a70);B(k[0]+1,k[1]-1,2,1,0x6a8aa0);}
   foreach(int[] t in new[]{new[]{104,8},new[]{107,11},new[]{110,9},new[]{113,6},new[]{101,5}}){B(t[0],89-t[1],2,t[1],0xd8d258);B(t[0],89-t[1],2,1,0x8a8a2a);B(t[0],90-t[1],1,2,0xf4f0a0);}
   B(80,84,2,5,0xd06a4a);B(72,83,18,2,0xe88a6a);B(74,82,14,1,0xffb89a);
   Dome(17,89,5,3,0x9b4fb0);foreach(int x in new[]{-4,-2,0,2,4}){int h=5+(x*x)%4;B(17+x,89-h,1,h,0xe6a0f0);B(17+x,88-h,1,1,0xffffff);}
   Poly(0xe8703a,84,90,85,88,87,88,86,90,87,92,84,91,81,92,82,90,81,88,83,88);B(84,89,1,1,0xffb070);B(83,90,1,1,0xffb070);B(85,90,1,1,0xffb070);
   foreach(int[] p in new[]{new[]{40,87},new[]{56,88},new[]{74,88},new[]{114,87},new[]{130,88},new[]{144,88},new[]{70,88},new[]{78,82},new[]{36,88}})B(p[0],p[1],1,1,0xffe08a);
  }else if(id==7){
   // 睡莲池塘: notched pads on stems, layered lotus flowers, a bud and leaves drifting at the surface.
   foreach(int[] s in new[]{new[]{40,60},new[]{96,48},new[]{134,66},new[]{24,76},new[]{152,54}})Twig(s[0],90,s[0]+(s[0]%3-1),s[1]+2,2,0x1f5e48,0x6fbf74);
   LilyPad(24,76,8,3,2.4);LilyPad(152,54,7,2,0.3);LilyPad(134,66,11,3,3.6);LilyPad(40,60,14,4,0.1);LilyPad(96,48,16,5,2.9);
   Lotus(40,57,8);Lotus(96,44,9);Lotus(134,63,6);
   Poly(0xc9437f,22,73,24,67,26,73);Poly(0xff9fc0,23,72,24,68,25,72);B(24,66,1,1,0xffdf61);
   foreach(int[] l in new[]{new[]{70,10},new[]{120,11},new[]{30,9},new[]{100,10},new[]{146,12}}){B(l[0],l[1],3,1,0x6fbf74);B(l[0],l[1]-1,1,1,0x9ad85a);}
   B(34,65,5,1,0xdff6ff);B(90,54,6,1,0xdff6ff);B(128,70,4,1,0xdff6ff);
  }else if(id==8){
   // 蓝光蘑菇: domed glowing caps with spots, tapered stems, halos of spores and a dark mossy floor.
   var r=new Random(8);
   foreach(int[] m in new[]{new[]{58,60,16,9},new[]{118,66,12,7},new[]{32,76,8,5},new[]{142,80,7,4},new[]{88,82,5,3}}){
    int x=m[0],y=m[1],rx=m[2],ry=m[3];
    for(int k=0;k<14+rx;k++){double a=r.NextDouble()*Math.PI*2,d=rx+2+r.Next(0,6);B(x+(int)(Math.Cos(a)*d),y-ry/2+(int)(Math.Sin(a)*d*.6),1,1,k%3==0?0xdff4ff:0x9fe8ff);}
    Twig(x,90,x,y+2,3,0x5a4a8a,0xb9a9e6);B(x-2,y+4,1,89-y-6,0xe0d6ff);
    Dome(x,y,rx,ry,0x2b4a94);Dome(x,y,rx-2,ry-1,0x3f6fc4);Dome(x,y,rx-5,Math.Max(1,ry-3),0x6fa8ee);B(x-rx/2,y-ry+1,3,1,0xc7e9ff);B(x-rx/2+3,y-ry,2,1,0xc7e9ff);B(x+1,y-ry+1,2,1,0xc7e9ff);
    foreach(int[] s in new[]{new[]{x-rx/3,y-ry/2},new[]{x+rx/4,y-ry/2-1},new[]{x-1,y-ry+2},new[]{x+rx/2,y-ry/3},new[]{x-rx/2,y-ry/3},new[]{x+rx/3,y-ry+3},new[]{x-rx/4,y-ry/4}})B(s[0],s[1],2,1,0xdff4ff);
    B(x-rx,y+1,2*rx+1,1,0x1e2f5e);B(x-rx+1,y+2,2*rx-1,1,0x7fe9ff);
    B(x-5,88,10,1,0x234a5a);B(x+6,89,4,1,0x234a5a);B(x-3,87,1,1,0x7fe9ff);B(x+4,88,1,1,0x7fe9ff);
   }
   foreach(int[] s in new[]{new[]{20,40},new[]{78,30},new[]{100,52},new[]{150,44},new[]{44,66},new[]{128,36}}){B(s[0],s[1],1,1,0xbff4ff);B(s[0]+6,s[1]+5,1,1,0x7fe9ff);}
  }else if(id==6){
   B(52,32,3,47,0x643c33);B(54,34,19,3,0xf58645);B(54,37,11,2,0xffbc68);Poly(0xebd9a0,50,41,50,65,28,65);Poly(0xfff3cb,57,42,80,64,57,64);Poly(0x47273a,17,66,90,70,75,89,31,88);Poly(0x935237,22,69,85,72,75,85,32,84);for(int j=0;j<5;j++){B(34+j*9,74,6,6,0xeeb650);B(35+j*9,75,4,4,0x26344c);}B(114,80,19,9,0x9d5031);B(113,80,21,2,0xffc44f);B(121,80,4,5,0xffe365);Twig(115,79,111,71,2,0x693320,0xffbd55);
  }else{
   foreach(int x in new[]{27,112}){B(x,48,6,41,0x9b3926);B(x+23,48,6,41,0x9b3926);B(x-4,55,37,4,0xeb7039);B(x-7,46,43,5,0xdc532d);B(x-10,43,49,4,0x242539);B(x-10,40,6,4,0x242539);B(x+33,40,6,4,0x242539);B(x+12,49,5,9,0xfbc05d);for(int j=0;j<2;j++){int p=x+8+12*j;B(p,59,1,6,0x6c3f3a);B(p-2,64,5,7,0xf86538);B(p-1,65,3,5,0xffdf71);}}
   Fan(76,89,13,3,1,0x9e3a63,0xffb3bd);
  }
 }

 void RockArt(int id){if(id>=4){NewArt(id);return;}
  if(id==1){foreach(int[] p in new[]{new[]{32,46,16},new[]{50,62,21},new[]{72,32,13},new[]{124,37,16},new[]{138,52,12}}){int x=p[0],h=p[1],w=p[2];
   Poly(0x184556,x-w,89,x-5,94-h,x,89-h,x+6,97-h,x+w,89);Poly(0x428682,x-w+2,88,x,91-h,x-2,78,x+4,88);
   for(int j=0;j<4;j++){int y=98-h+j*7;B(x-6-j,y,10+j,3,0x19544a);B(x-6-j,y,9+j,1,0x9edc75);B(x-3,y-2,5,2,0x5da955);}}
   B(55,48,3,40,0x55c3e7);B(55,50,1,34,0xd4ffff);B(52,86,11,2,0xbbfff9);
  }else if(id==2){foreach(int[] p in new[]{new[]{35,36,12},new[]{50,54,10},new[]{63,26,9},new[]{116,28,12},new[]{132,42,10}}){int x=p[0],h=p[1],w=p[2];
   Poly(0x37285c,x-w,89,x-w+2,99-h,x,89-h,x+w,100-h,x+w-3,89);Poly(0x8951bf,x-w+3,100-h,x,91-h,x+1,86,x-w+3,88);Poly(0xbe8dff,x,91-h,x+w-2,101-h,x+1,85);B(x-w+4,102-h,2,h/3,0xf6dcff);B(x,93-h,1,6,0xffffff);B(x-2,95-h,5,1,0xffffff);}
  }else foreach(int x in new[]{38,110}){int y=x==38?49:62;for(int j=0;j<2;j++){int a=x+j*24;B(a-2,y,14,90-y,0x713c40);for(int k=y;k<87;k+=6){B(a,k,10,5,0xc16a48);B(a,k,3,5,0xe99860);B(a,k,10,1,0xffc887);}B(a-4,85,18,5,0x944941);}
   B(x-5,y-5,44,8,0x743839);B(x-4,y-5,42,5,0xd0774a);B(x-3,y-6,38,2,0xffc270);for(int j=0;j<5;j++){B(x-2+j*8,y-8,6,3,0x9c5141);B(x-1+j*8,y-8,4,1,0xffb570);}B(x+9,y+3,4,5,0x743839);B(x+21,y+3,4,5,0x743839);B(x+13,y+3,8,2,0x743839);}
 }
 void DrawRocks(int id){if(id==4||id==5||id==7||id==8){NewArt(id);return;}if(id!=0){GalleryBed(id);return;}Rock(43,40,18,48);Rock(60,60,14,29);Rock(29,65,13,25);Rock(126,72,15,18);
 for(int i=0;i<13;i++){int d=(int)Math.Sqrt(144-i*i);B(46-d,87-i,d*2+1,2,0x284260);B(47-d*3/4,88-i,d*3/2+1,2,0x122744);}}
  // Keep the drag rails seven pixels deep.
 void CustomRim(int id){
  int[] palette={0x563e43,0x2c313e,0x14382f,0x201f4b,0x432331,0x344b69};
  int dark=palette[id-4];
  foreach(int side in new[]{0,1}){
   var st=g.Save();if(side==1){g.TranslateTransform(164,0);g.ScaleTransform(-1,1);}
   B(0,0,3,104,dark);B(3,6,1,92,0x8bd6dc);
   if(id==4){B(0,0,6,104,dark);B(1,5,4,94,0xf1ddbd);B(2,9,1,86,0xfff9ed);foreach(int y in new[]{7,85}){B(1,y,7,12,dark);B(1,y+1,6,10,0xdbad75);B(2,y+2,4,8,0xffebbe);}}
   if(id==5){B(1,2,4,100,0x526173);B(3,4,1,95,0x9aaeb3);foreach(int y in new[]{6,87}){B(0,y,9,10,dark);B(1,y+1,7,8,0xa95f32);B(2,y+2,5,6,0xf4b55d);B(3,y+4,3,1,dark);}}
   if(id==6){B(0,0,6,104,dark);B(1,2,4,100,0x88a348);B(2,4,1,95,0xe3df82);for(int y=10;y<99;y+=20){B(0,y,7,3,0x425f35);B(1,y,5,1,0xdace75);Poly(0x388455,4,y,11,y-5,15,y-4,9,y);Poly(0x9ed259,5,y,11,y-4,8,y);}}
   if(id==7){B(0,0,5,104,dark);B(2,4,1,96,0x846fe3);B(4,4,1,96,0x62f6ff);for(int y=8;y<96;y+=21){B(1,y,3,7,0x5134af);B(1,y+1,1,4,0xfa84fe);}}
   if(id==8){B(0,0,5,104,dark);B(1,1,3,102,0xad3130);B(1,3,1,96,0xff8551);foreach(int y in new[]{9,86}){B(0,y,6,5,dark);B(1,y+1,4,2,0xffcf76);}}
   if(id==9){B(1,5,2,93,0xc5f3ff);for(int j=0;j<3;j++){int y=7+j*4;B(3,y,11-j*3,4,0x7cacca);B(3,y,9-j*3,3,0xd6f7ff);}B(4,16,2,10,0xc4f6ff);B(6,22,1,5,0x83d5f2);}
   g.Restore(st);
  }
  foreach(int y in new[]{0,97}){
   B(0,y,164,7,dark);
   if(id==4){B(2,y+1,160,5,0xf9e5c5);B(4,y+1,156,1,0xffffff);B(5,y+5,154,1,0xbc885d);foreach(int x in new[]{8,75,141}){B(x,y+2,12,2,0xc69a60);B(x+5,y,3,6,0xffcc74);}}
   if(id==5){B(2,y+1,160,4,0x475363);B(4,y+1,156,1,0x95a1ad);for(int x=7;x<151;x+=16){B(x,y+2,3,3,0x262533);B(x,y+2,2,2,0xf3a95f);}B(56,y+5,52,1,0xff8a29);}
   if(id==6){B(1,y+1,162,4,0x819144);B(1,y+1,162,1,0xe1ce75);for(int x=9;x<154;x+=23){B(x,y,3,6,0x344b28);B(x+1,y+1,1,4,0xdfbb69);}}
   if(id==7){B(2,y+1,160,1,0x846ef2);B(6,y+5,152,1,0x56e7f6);for(int x=12;x<150;x+=27){B(x,y+3,12,1,0xb349e8);B(x+14,y+3,2,1,0xffbaff);}}
   if(id==8){B(2,y+1,160,4,0xbc3d30);B(1,y+1,162,1,0xffbf61);for(int x=8;x<150;x+=12){B(x,y+2,6,2,0x6e2430);B(x+2,y+2,2,2,0xf49044);}}
   if(id==9){B(1,y+1,162,5,0x90bddf);B(2,y+1,160,2,0xebffff);for(int x=6;x<149;x+=13){B(x,y+3,6,2,0xb2e8fe);B(x+4,y+2,4,1,0xffffff);}}
  }
  if(id==4){B(62,95,40,4,dark);B(64,96,36,3,0xe7c191);B(76,97,12,1,0xfff8db);}
  if(id==8)foreach(int x in new[]{13,144}){B(x+2,6,1,4,dark);B(x,10,5,7,0x812d34);B(x+1,10,3,6,0xff7339);B(x+2,11,1,4,0xffdf7a);B(x+2,17,1,3,0xffbf62);}
  if(id==9)foreach(int x in new[]{11,38,101,136}){B(x,6,4,4,0x92c9ea);B(x+1,9,2,5+x%5,0xb5eaff);B(x+1,7,1,5,0xffffff);}
 }
 void DrawRim(int id){if(id>=4){CustomRim(id);return;}if(id!=0){BorderArt(id);return;}B(0,0,4,104,0x17223e);B(160,0,4,104,0x17223e);B(3,3,1,98,0x71d8e4);B(160,3,1,98,0x71d8e4);B(6,13,1,18,0xbafff7);B(6,34,1,4,0xbafff7);
 foreach(int y in new[]{0,97}){B(0,y,164,7,0x171e39);B(2,y+1,160,3,0x425378);B(3,y+1,158,1,0x8398bd);B(76,y+2,12,1,0xcadaf5);}}
  const string loginPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
  void PaintPortrait(PaintEventArgs e,Control card,int id,int pictureHeight,Look look=null,bool gone=false){e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;if(id==9){int sw=Math.Min(card.Width-12,pictureHeight*17/10),sh=sw*56/216;e.Graphics.DrawImage(look==null?Arowana(gone?9:0):look.Apply(Arowana(gone?9:0),9),new Rectangle((card.Width-sw)/2,pictureHeight*27/100-sh/2,sw,sh));return;}float z=(float)(pictureHeight/154.0*Math.Min(1.10,sizes[id]));if(look!=null)z*=(float)look.scale;e.Graphics.DrawImage(look==null?Pose(id,0,0,gone):look.Apply(Pose(id,0,0,gone),id),new Rectangle((card.Width-(int)(104*z))/2,0,(int)(104*z),(int)(88*z)));}
 Panel Row(string title,string desc,Control right){
  bool note=title.Length==0;int h=Ui.px(desc.Length==0?46:note?40:64);var p=new Panel{Height=h,Width=Ui.px(400),BackColor=Color.White};
  Label t=null,d=null;
  if(!note){t=new Label{Text=title,Font=Ui.Font(14,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.Transparent,Width=Ui.px(200),Height=Ui.px(24)};p.Controls.Add(t);}
  if(desc.Length>0){d=new Label{Text=desc,Font=Ui.Font(12,FontStyle.Regular),ForeColor=Ui.C(0x62,0x62,0x62),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.Transparent,Width=Ui.px(200),Height=Ui.px(22)};p.Controls.Add(d);}
  if(right!=null){right.Anchor=AnchorStyles.Top|AnchorStyles.Right;p.Controls.Add(right);}
  Action place=delegate{
   int edge=p.Width-Ui.px(16);
   if(right!=null){right.Left=edge-right.Width;right.Top=(p.Height-right.Height)/2;edge=right.Left-Ui.px(16);}
   int textWidth=Math.Max(Ui.px(40),edge-Ui.px(16));
   if(t!=null){t.Bounds=new Rectangle(Ui.px(16),Ui.px(desc.Length==0?(h-t.Height)/2:7),textWidth,t.Height);}
   if(d!=null){d.Bounds=new Rectangle(Ui.px(16),Ui.px(note?(h-d.Height)/2:31),textWidth,d.Height);}
  };
  p.Resize+=delegate{place();};if(right!=null)right.Resize+=delegate{place();};place();return p;
 }
 Card CardOf(params Control[] rows){var c=new Card();foreach(var r in rows)c.Controls.Add(r);c.Relayout();return c;}
 Label GroupTitle(string text){return new Label{Text=text,Font=Ui.Font(14.5f,FontStyle.Bold),ForeColor=Ui.C(0x1a,0x1a,0x1a),Height=Ui.px(30),Width=400,TextAlign=ContentAlignment.BottomLeft,BackColor=Color.Transparent};}
 // Rounded command button: filled accent for the primary action, outlined white otherwise.
 Button Cmd(string text,bool primary,Color fore){
  var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?Ui.C(0x21,0x65,0x78):Color.White,ForeColor=primary?Color.White:fore,Cursor=Cursors.Hand,Font=Ui.Font(13.5f,FontStyle.Regular),AutoSize=true,MinimumSize=new Size(Ui.px(96),Ui.px(32)),Padding=new Padding(Ui.px(10),0,Ui.px(10),0),Margin=new Padding(Ui.px(8),0,0,0)};
  b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Ui.C(0xd5,0xd5,0xd5);b.FlatAppearance.MouseOverBackColor=primary?Ui.C(0x1d,0x5a,0x6b):Ui.C(0xf4,0xf4,0xf4);b.FlatAppearance.MouseDownBackColor=primary?Ui.C(0x1a,0x52,0x62):Ui.C(0xe9,0xe9,0xe9);
  b.Resize+=delegate{if(b.Width>4&&b.Height>4)using(var path=Ui.Rounded(new Rectangle(0,0,b.Width,b.Height),Ui.px(4)))b.Region=new Region(path);};return b;
 }
 // Value label on the left, slider on the right, as one unit for the row.
 Panel SliderBox(Slider s,out Label value){
  var box=new Panel{Width=Ui.px(230),Height=Ui.px(26),BackColor=Color.White};
  value=new Label{Text=s.Value+"%",Font=Ui.Font(13,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),TextAlign=ContentAlignment.MiddleRight,Width=Ui.px(46),Height=box.Height,Location=new Point(0,0)};
  s.Location=new Point(Ui.px(54),0);s.Width=box.Width-Ui.px(54);box.Controls.Add(value);box.Controls.Add(s);return box;
 }
 // Vertical list of group titles and cards; the panel's height follows its content so the page scrolls.
 void StackCards(Panel stack){
  int y=0;foreach(Control c in stack.Controls){if(!c.Visible)continue;c.Bounds=new Rectangle(0,y,stack.Width,c.Height);y+=c.Height+Ui.px(8);}
  int h=Math.Max(0,y-(stack.Controls.Count>0?Ui.px(8):0));if(h!=stack.Height)stack.Height=h;
 }
// Responsive tile grid: 2..5 equal columns; the tile height comes from grid.Tag (212 by default).
 void StackTiles(Panel grid){
  int gap=Ui.px(12),cols=Math.Max(2,Math.Min(5,(grid.Width+gap)/(Ui.px(170)+gap))),tw=(grid.Width-(cols-1)*gap)/cols,th=grid.Tag is int?(int)grid.Tag:Ui.px(212),i=0;
  foreach(Control t in grid.Controls){if(!t.Visible)continue;t.Bounds=new Rectangle((i%cols)*(tw+gap),(i/cols)*(th+gap),tw,th);i++;}
  int h=i==0?0:((i+cols-1)/cols)*(th+gap)-gap;if(h!=grid.Height)grid.Height=h;
 }
 void Book(Panel grid,string[] names){
  var speeds=Array.ConvertAll(pace,v=>v>1.35?"快速":v>1?"中等偏快":v>.78?"中等偏慢":"缓慢");
  for(int i=0;i<N;i++){int id=i;var tile=new Tile();grid.Controls.Add(tile);
   tile.Paint+=(sender,e)=>PaintPortrait(e,tile,id,Ui.px(150),null,false);
   var name=new Label{Text=names[i],Font=Ui.Font(14,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};
   var info=new Label{Text=speeds[i]+" · "+Cost(i)+" · 耐饿"+survival[i]+"天",Font=Ui.Font(12,FontStyle.Regular),ForeColor=Ui.C(0x21,0x65,0x78),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};
   tile.Controls.Add(name);tile.Controls.Add(info);
   tile.Resize+=delegate{name.Bounds=new Rectangle(Ui.px(8),Ui.px(104),tile.Width-Ui.px(16),Ui.px(26));info.Bounds=new Rectangle(Ui.px(8),Ui.px(132),tile.Width-Ui.px(16),Ui.px(22));};
  }
 }
 void Looks(Panel grid,bool rocks){
  string[] names=rocks?new[]{"苔岩洞窟","翠峰飞瀑","紫晶石林","赤砂遗迹","沉木森林","珊瑚花园","沉船宝藏","睡莲池塘","蓝光蘑菇","灯火鸟居"}:new[]{"午夜蓝","胡桃木","薄荷玻璃","樱花粉","奶油黄铜","铆钉重工","翠竹清池","霓虹星轨","朱红灯笼","冰晶雪境"};
  var tiles=new Tile[names.Length];
  for(int i=0;i<names.Length;i++){int id=i;var tile=new Tile{Hoverable=true,Tag=id};tiles[i]=tile;grid.Controls.Add(tile);
   tile.Paint+=(sender,e)=>{var saved=g;using(var img=new Bitmap(164,104)){try{using(g=Graphics.FromImage(img)){g.Clear(C(0x265b77));B(0,88,164,16,0xf7bd77);DrawRocks(rocks?id:landscape);Flora(rocks?id:landscape,false);DrawRim(rocks?rim:id);}}finally{g=saved;}
    float z=Math.Min((tile.Width-Ui.px(20))/164f,(float)Ui.px(150)/104f);e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;e.Graphics.DrawImage(img,new Rectangle((tile.Width-(int)(164*z))/2,Ui.px(10),(int)(164*z),(int)(104*z)));}};
   var name=new Label{Text=names[i],Font=Ui.Font(13.5f,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};tile.Controls.Add(name);
   tile.Resize+=delegate{int top=Ui.px(10)+(int)(104*Math.Min((tile.Width-Ui.px(20))/164f,(float)Ui.px(150)/104f))+Ui.px(8);name.Bounds=new Rectangle(Ui.px(8),top,tile.Width-Ui.px(16),Ui.px(26));};
   tile.Click+=delegate{Pick(rocks,id);foreach(var t in tiles)t.Selected=((rocks?landscape:rim)==(int)t.Tag);};
   tile.Selected=(rocks?landscape:rim)==id;
  }
 }
 Action StockPage(Panel grid,FlowLayoutPanel cmds,Label summary,string[] names){
  grid.Tag=Ui.px(236);var net=Cmd("批量捞出",false,Ui.C(0x1a,0x1a,0x1a));cmds.Controls.Add(net);
  var add=new AddTile{Text="放入鱼缸",Font=Ui.Font(14,FontStyle.Regular)};grid.Controls.Add(add);
  var cards=new Tile[CapacityUnits];var edits=new Button[CapacityUnits];var numbers=new Label[CapacityUnits];var statuses=new Label[CapacityUnits];var times=new Label[CapacityUnits];var scoops=new Button[CapacityUnits];var wasLost=new bool[CapacityUnits];
  Action syncStock=null;
  for(int j=0;j<CapacityUnits;j++){
   var card=new Tile();cards[j]=card;grid.Controls.Add(card);
   var number=new Label{Font=Ui.Font(12,FontStyle.Regular),ForeColor=Ui.C(0x27,0x68,0x75),TextAlign=ContentAlignment.MiddleCenter};numbers[j]=number;
   var edit=new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,ForeColor=C(0x175968),AutoEllipsis=true,UseMnemonic=false,BackColor=Color.White,Font=Ui.Font(14,FontStyle.Regular)};edit.FlatAppearance.BorderSize=0;edit.FlatAppearance.MouseOverBackColor=C(0xe8f3f1);edits[j]=edit;
   var status=new Label{Font=Ui.Font(12,FontStyle.Regular),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};statuses[j]=status;
   var time=new Label{Font=Ui.Font(12,FontStyle.Regular),TextAlign=ContentAlignment.MiddleCenter};times[j]=time;
   var one=Cmd("捞出",false,C(0xb24c44));one.AutoSize=false;one.Font=Ui.Font(13,FontStyle.Regular);scoops[j]=one;
   card.Controls.Add(number);card.Controls.Add(edit);card.Controls.Add(status);card.Controls.Add(time);card.Controls.Add(one);
   edit.Click+=delegate{var member=card.Tag as Dot;if(member!=null&&NameForm(member.kind,member,names))syncStock();};
   one.Click+=delegate{var member=card.Tag as Dot;if(member!=null&&ConfirmScoop(member,names)){Schedule(new List<Dot>{member});syncStock();}};
   card.Paint+=(sender,e)=>{var p=card.Tag as Dot;if(p!=null)PaintPortrait(e,card,p.kind,Ui.px(150),p.look,p.lost);};
   card.Resize+=delegate{int w=card.Width-Ui.px(20);number.Bounds=new Rectangle(Ui.px(10),Ui.px(100),w,Ui.px(20));edit.Bounds=new Rectangle(Ui.px(10),Ui.px(120),w,Ui.px(28));status.Bounds=new Rectangle(Ui.px(10),Ui.px(150),w,Ui.px(20));time.Bounds=new Rectangle(Ui.px(10),Ui.px(172),w,Ui.px(20));one.Bounds=new Rectangle(Ui.px(14),Ui.px(200),card.Width-Ui.px(28),Ui.px(32));};
  }
  syncStock=delegate{
   Expire();summary.Text="容量 "+(UsedUnits()/2.0).ToString("0.#")+" / 10   ·   "+fish.Count+" 条";
   var counts=new int[N];
   for(int j=0;j<CapacityUnits;j++){
    var card=cards[j];Dot p=j<fish.Count?fish[j]:null;
    if(card.Tag!=p){card.Tag=p;card.Invalidate();}card.Visible=p!=null;if(p==null)continue;if(wasLost[j]!=p.lost){wasLost[j]=p.lost;card.Invalidate();}
    numbers[j].Text="#"+(++counts[p.kind]);edits[j].Text=(p.nickname.Length==0?names[p.kind]:p.nickname)+"  ✎";
    bool group=Schooling(p.kind)&&fish.Exists(q=>q!=p&&q.kind==p.kind&&!q.lost);
    long left=Hunger(p.kind)-(DateTime.UtcNow.Ticks-Math.Max(fed,p.since));bool busy=Scooping(p);scoops[j].Enabled=!busy;
    statuses[j].Text=(p.nickname.Length>0?names[p.kind]+" · ":"")+(busy?"捞出中…":p.lost?"已死亡":group?"结群中":"游动中");
    times[j].Text=busy||p.lost?"":"剩 "+(left<TimeSpan.TicksPerDay?((left+TimeSpan.TicksPerHour-1)/TimeSpan.TicksPerHour)+" 小时":((left+TimeSpan.TicksPerDay-1)/TimeSpan.TicksPerDay)+" 天");
    statuses[j].ForeColor=busy?C(0x276875):p.lost||left<TimeSpan.TicksPerDay?C(0xb24c44):C(0x237673);times[j].ForeColor=statuses[j].ForeColor;
   }
   net.Enabled=fish.Count>0;add.Enabled=UsedUnits()<CapacityUnits;add.Text=add.Enabled?"放入鱼缸":"鱼缸已满";StackTiles(grid);
  };
  net.Click+=delegate{NetDialog(names);syncStock();};add.Click+=delegate{int kind=AddDialog(names);if(kind<0)return;syncStock();};
  syncStock();return syncStock;
 }
 Action GravePage(Panel grid,Panel body,Label summary,string[] names){
  var empty=new Label{Text="鱼冢还空着，缸里的小鱼都平平安安",Font=Ui.Font(13,FontStyle.Regular),ForeColor=Ui.C(0x62,0x62,0x62),AutoSize=true,BackColor=body.BackColor};body.Controls.Add(empty);
  body.Resize+=delegate{empty.Left=(body.Width-empty.Width)/2;empty.Top=(body.Height-empty.Height)/2;};
  var tiles=new List<Tile>();var numbers=new List<Label>();var names_=new List<Label>();var lives=new List<Label>();var dates=new List<Label>();
  Action sync=delegate{
   summary.Text="共 "+ghosts.Count+" 条";empty.Visible=ghosts.Count==0;
   while(tiles.Count<ghosts.Count){
    var card=new Tile();grid.Controls.Add(card);tiles.Add(card);
    var number=new Label{Font=Ui.Font(12,FontStyle.Regular),ForeColor=Ui.C(0x27,0x68,0x75),TextAlign=ContentAlignment.MiddleCenter};
    var name=new Label{Font=Ui.Font(14,FontStyle.Regular),ForeColor=C(0x175968),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true,UseMnemonic=false};
    var life=new Label{Font=Ui.Font(12,FontStyle.Regular),ForeColor=C(0x237673),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};
    var date=new Label{Font=Ui.Font(12,FontStyle.Regular),ForeColor=C(0x276875),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};
    numbers.Add(number);names_.Add(name);lives.Add(life);dates.Add(date);card.Controls.Add(number);card.Controls.Add(name);card.Controls.Add(life);card.Controls.Add(date);
    card.Paint+=(sender,e)=>{var q2=card.Tag as Ghost;if(q2!=null)PaintPortrait(e,card,q2.kind,Ui.px(150),q2.look,true);};
    card.Resize+=delegate{int w=card.Width-Ui.px(20);number.Bounds=new Rectangle(Ui.px(10),Ui.px(100),w,Ui.px(20));name.Bounds=new Rectangle(Ui.px(10),Ui.px(120),w,Ui.px(26));life.Bounds=new Rectangle(Ui.px(10),Ui.px(148),w,Ui.px(22));date.Bounds=new Rectangle(Ui.px(10),Ui.px(172),w,Ui.px(22));};
   }
   var counts=new int[N];
   for(int j=0;j<tiles.Count;j++){
    var card=tiles[j];Ghost q=j<ghosts.Count?ghosts[j]:null;if(card.Tag!=q){card.Tag=q;card.Invalidate();}card.Visible=q!=null;if(q==null)continue;
    int days=(int)TimeSpan.FromTicks(q.died-q.since).TotalDays;
    numbers[j].Text="#"+(++counts[q.kind]);names_[j].Text=q.nickname.Length>0?q.nickname:names[q.kind];
    lives[j].Text=(q.nickname.Length>0?names[q.kind]+" · ":"")+(days<1?"养了不到 1 天":"养了 "+days+" 天");
    dates[j].Text=new DateTime(q.died,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd")+" 去世";
   }
   StackTiles(grid);
  };
  sync();return sync;
 }
 void Options(TrackBar slider){
  if(prefs!=null){if(prefs.WindowState==FormWindowState.Minimized)prefs.WindowState=FormWindowState.Normal;prefs.Activate();return;}
  var f=new Form{Text="PixelReef  /  设置",Icon=Icon,StartPosition=FormStartPosition.CenterScreen,ShowInTaskbar=true,FormBorderStyle=FormBorderStyle.Sizable,MaximizeBox=true,MinimizeBox=true,KeyPreview=true,AutoScaleMode=AutoScaleMode.None};prefs=f;
  using(var dg=f.CreateGraphics())Ui.Scale=Math.Max(1f,dg.DpiX/96f);
  f.Font=Ui.Font(14,FontStyle.Regular);f.ForeColor=Ui.C(0x1a,0x1a,0x1a);f.BackColor=Ui.C(0xf3,0xf3,0xf3);
  var work=Screen.FromPoint(Cursor.Position).WorkingArea;f.ClientSize=new Size(Math.Min(Ui.px(800),work.Width*9/10),Math.Min(Ui.px(540),work.Height*9/10));
  var nav=new Panel{Name="sidebar",Dock=DockStyle.Left,Width=Ui.px(200),BackColor=f.BackColor};f.Controls.Add(nav);
  nav.Controls.Add(new Label{Text="PixelReef",Location=new Point(Ui.px(24),Ui.px(20)),AutoSize=true,ForeColor=Ui.C(0x21,0x65,0x78),Font=Ui.Font(22,FontStyle.Bold),BackColor=f.BackColor});
  var exit=new NavItem{Name="exit",Text="退出 PixelReef",Font=Ui.Font(14,FontStyle.Regular),Size=new Size(Ui.px(168),Ui.px(34)),Location=new Point(Ui.px(16),nav.Height-Ui.px(52))};exit.Click+=delegate{QuitAll();};
  nav.Controls.Add(exit);nav.Resize+=delegate{exit.Top=nav.Height-Ui.px(52);};
  string[] titles={"通用","鱼图鉴","造景","鱼缸","权限","缸中鱼","鱼冢"};int[] order={0,5,6,1,2,3,4};
  var tabs=new NavItem[7];var pages=new Panel[7];var bodies=new Panel[7];var stacks=new Panel[7];var cmdBars=new FlowLayoutPanel[7];var hints=new Label[7];var extras=new Label[7];var fits=new Action[7];
  Action syncStock=null,syncGrave=null,sync=null;bool busy=false;
  Action<int> select=id=>{for(int j=0;j<7;j++){pages[j].Visible=j==id;tabs[j].Selected=j==id;}if(id==5&&syncStock!=null)syncStock();if(id==6&&syncGrave!=null)syncGrave();};
  // Every page: a header with the title, a hint line, a summary label and command buttons, then a scrolling body holding one stack panel.
  for(int i=0;i<7;i++){
   int id=i;var tab=new NavItem{Name="tab"+i,Text=titles[i],Font=Ui.Font(14,FontStyle.Regular),Location=new Point(Ui.px(16),Ui.px(72)+Array.IndexOf(order,i)*Ui.px(38)),Size=new Size(Ui.px(168),Ui.px(34))};tabs[i]=tab;nav.Controls.Add(tab);tab.Click+=delegate{select(id);};
   var page=new Panel{Name="page"+i,Dock=DockStyle.Fill,BackColor=f.BackColor,Visible=i==0};pages[i]=page;f.Controls.Add(page);page.BringToFront();
   var header=new Panel{Dock=DockStyle.Top,Height=Ui.px(76),BackColor=f.BackColor};page.Controls.Add(header);
   header.Controls.Add(new Label{Text=titles[i],Font=Ui.Font(22,FontStyle.Bold),ForeColor=Ui.C(0x1a,0x1a,0x1a),Location=new Point(Ui.px(24),Ui.px(12)),AutoSize=true,BackColor=f.BackColor});
   var hint=new Label{Font=Ui.Font(12,FontStyle.Regular),ForeColor=Ui.C(0x62,0x62,0x62),Location=new Point(Ui.px(24),Ui.px(48)),AutoSize=true,BackColor=f.BackColor};hints[i]=hint;header.Controls.Add(hint);
   var extra=new Label{Font=Ui.Font(13,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),AutoSize=true,BackColor=f.BackColor,TextAlign=ContentAlignment.MiddleRight,Location=new Point(0,Ui.px(18))};extras[i]=extra;header.Controls.Add(extra);
   var cmds=new FlowLayoutPanel{Anchor=AnchorStyles.Top|AnchorStyles.Right,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,WrapContents=false,BackColor=f.BackColor,Location=new Point(0,Ui.px(22))};cmdBars[i]=cmds;header.Controls.Add(cmds);
   Action place=delegate{cmds.Left=header.Width-cmds.Width-Ui.px(24);cmds.Top=(header.Height-cmds.Height)/2;extra.Left=cmds.Left-extra.Width-Ui.px(20);extra.Top=cmds.Top+(cmds.Height-extra.Height)/2;};
   header.Resize+=delegate{place();};cmds.Resize+=delegate{place();};cmds.PerformLayout();place();
   var body=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=f.BackColor};bodies[i]=body;page.Controls.Add(body);body.BringToFront();
   var stack=new Panel{Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right,Location=new Point(Ui.px(24),Ui.px(8)),Width=Ui.px(600),Height=0,BackColor=f.BackColor};stacks[i]=stack;body.Controls.Add(stack);
   bool gridPage=i==1||i==2||i==3||i==5||i==6;
   Action fit=delegate{stack.Width=Math.Max(Ui.px(200),body.ClientSize.Width-Ui.px(48));if(gridPage)StackTiles(stack);else StackCards(stack);};fits[i]=fit;
   body.ClientSizeChanged+=delegate{fit();};stack.Resize+=delegate{if(gridPage)StackTiles(stack);else StackCards(stack);};
  }
  // page 0: 通用
  var pin=new Toggle{Checked=TopMost};var full=new Toggle();
  var sizeSlider=new Slider{Minimum=25,Maximum=100,Value=percent};Label sizeText;var sizeBox=SliderBox(sizeSlider,out sizeText);
  var glassSlider=new Slider{Value=glass};Label glassText;var glassBox=SliderBox(glassSlider,out glassText);
  var fedText=new Label{Font=Ui.Font(13,FontStyle.Regular),ForeColor=Ui.C(0x1a,0x1a,0x1a),AutoSize=true,TextAlign=ContentAlignment.MiddleRight,Text="0000-00-00 00:00:00"};
  stacks[0].Controls.Add(GroupTitle("喂食"));stacks[0].Controls.Add(CardOf(Row("上次喂食时间","各品种耐饿时间不同（"+Span+"），到期不喂食会饿死",fedText),Row("","每条鱼剩余时间见「缸中鱼」，品种期限见「鱼图鉴」。",null)));
  stacks[0].Controls.Add(GroupTitle("小窗"));stacks[0].Controls.Add(CardOf(Row("小窗始终置顶","鱼缸小窗保持在其他窗口之上",pin),Row("全屏壁纸","把鱼缸画进桌面壁纸，位于图标之下",full),Row("小窗大小","25%～100%，托盘菜单里也能调",sizeBox),Row("玻璃透明度","小缸后玻璃的透明程度",glassBox)));
  var layers=new Toggle[3];string[] labels={"显示气泡","显示水草","显示造景"};for(int k=0;k<3;k++)layers[k]=new Toggle{Checked=k==0?bubbles:k==1?plants:decor};
  stacks[0].Controls.Add(GroupTitle("显示"));stacks[0].Controls.Add(CardOf(Row(labels[0],"",layers[0]),Row(labels[1],"",layers[1]),Row(labels[2],"",layers[2])));
  pin.CheckedChanged+=delegate{TopMost=pin.Checked;SavePrefs();};
  full.CheckedChanged+=delegate{if(!busy){option.PerformClick();sync();f.Activate();}};
  for(int k=0;k<3;k++){int k2=k;layers[k].CheckedChanged+=delegate{if(k2==0)bubbles=layers[0].Checked;else if(k2==1)plants=layers[1].Checked;else decor=layers[2].Checked;if(k2!=0){foreach(var tile in thumbs)if(tile!=null)tile.Dispose();Array.Clear(thumbs,0,thumbs.Length);Scenery();if(garden!=null){garden.Dispose();lagoon.Dispose();garden=null;lagoon=null;}}Invalidate();if(wall!=null)wall.Invalidate();SaveGlass();};}
  var delay=new Timer{Interval=250};delay.Tick+=delegate{delay.Stop();SaveGlass();};
  sizeSlider.ValueChanged+=delegate{if(!busy)slider.Value=sizeSlider.Value;sizeText.Text=sizeSlider.Value+"%";};
  glassSlider.ValueChanged+=delegate{RefreshGlass(glassSlider.Value);glassText.Text=glassSlider.Value+"%";delay.Stop();delay.Start();};
  // page 4: 权限
  var small=new Toggle{Checked=localFood};var large=new Toggle{Checked=deskFood};var startup=new Toggle();
  string cmd="\""+Application.ExecutablePath+"\"";bool startupOn=false;try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(loginPath))startupOn=k!=null&&string.Equals(k.GetValue("PixelReef") as string,cmd,StringComparison.OrdinalIgnoreCase);}catch(Exception){}
  startup.Checked=startupOn;bool fixing=false;
  startup.CheckedChanged+=delegate{if(fixing)return;try{using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(loginPath)){var old=k.GetValue("PixelReef");if(startup.Checked&&old!=null&&!string.Equals(old as string,cmd,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("已有其他 PixelReef 启动项");if(startup.Checked)k.SetValue("PixelReef",cmd);else k.DeleteValue("PixelReef",false);}}catch(Exception ex){fixing=true;startup.Checked=!startup.Checked;fixing=false;MessageBox.Show(f,ex.Message,"PixelReef");}};
  small.CheckedChanged+=delegate{localFood=small.Checked;if(!localFood)HideArrow(false);SavePrefs();};large.CheckedChanged+=delegate{deskFood=large.Checked;UpdateAir();SavePrefs();};
  stacks[4].Controls.Add(GroupTitle("投喂"));stacks[4].Controls.Add(CardOf(Row("允许点击小窗投喂","点小窗的水面投喂",small),Row("允许点击壁纸顶部水面投喂","全屏壁纸时点屏幕最上方的水面投喂，会避开桌面图标",large),Row("","关闭投喂不会暂停耐饿计时，"+Span+"不喂一样会饿死。",null)));
  stacks[4].Controls.Add(GroupTitle("启动"));stacks[4].Controls.Add(CardOf(Row("开机自启动","登录 Windows 后自动启动鱼缸",startup)));
  // pages 1, 2, 3, 5, 6
  string[] names={"橙白小丑鱼","红白锦鲤","蓝色灯鱼","金色神仙鱼","金鱼","孔雀鱼","泰国斗鱼","红绿灯鱼","七彩神仙鱼","龙鱼","花罗汉鱼","斑马鱼","红剑鱼","鼠鱼","血鹦鹉","虎皮鱼"};
  Book(stacks[1],names);hints[1].Text="速度 · 占用容量 · 耐饿天数";stacks[1].Tag=Ui.px(176);
  Looks(stacks[2],true);hints[2].Text="点击切换，小窗和全屏壁纸同步更换";Looks(stacks[3],false);hints[3].Text="缸框仅在小窗模式显示";stacks[2].Tag=stacks[3].Tag=Ui.px(200);
  syncStock=StockPage(stacks[5],cmdBars[5],extras[5],names);hints[5].Text="点名字可以改备注名，编号始终保留";
  syncGrave=GravePage(stacks[6],bodies[6],extras[6],names);hints[6].Text="在缸里饿死、捞出后才安葬在这里；活着捞出的不算";stacks[6].Tag=Ui.px(204);
  // periodic refresh, fullscreen, show
  sync=delegate{if(pages[5].Visible&&syncStock!=null)syncStock();if(pages[6].Visible&&syncGrave!=null)syncGrave();busy=true;sizeSlider.Value=slider.Value;sizeText.Text=slider.Value+"%";full.Checked=wall!=null;pin.Enabled=sizeSlider.Enabled=glassSlider.Enabled=wall==null;fedText.Text=new DateTime(fed,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");busy=false;};
  var watch=new Timer{Interval=800};watch.Tick+=delegate{sync();};f.FormClosed+=delegate{watch.Dispose();prefs=null;if(delay.Enabled)SaveGlass();delay.Dispose();};
  bool fullScreen=false,maximized=false;Rectangle saved=f.Bounds;
  Action toggleFullscreen=delegate{if(!fullScreen){var bounds=Screen.FromControl(f).Bounds;maximized=f.WindowState==FormWindowState.Maximized;saved=maximized?f.RestoreBounds:f.Bounds;f.WindowState=FormWindowState.Normal;f.FormBorderStyle=FormBorderStyle.None;f.Bounds=bounds;}else{f.FormBorderStyle=FormBorderStyle.Sizable;f.Bounds=saved;if(maximized)f.WindowState=FormWindowState.Maximized;}fullScreen=!fullScreen;};
  f.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.F11||(fullScreen&&e.KeyCode==Keys.Escape)){e.SuppressKeyPress=true;toggleFullscreen();}};
  f.Load+=delegate{f.MinimumSize=new Size(Ui.px(660)+(f.Width-f.ClientSize.Width),Ui.px(440)+(f.Height-f.ClientSize.Height));};f.Shown+=delegate{foreach(var p in pages)p.PerformLayout();foreach(var a in fits)a();};
  select(0);sync();f.Show();watch.Start();
 }

 void SetupTray(){try{if(File.Exists(prefsFile)){var p=File.ReadAllText(prefsFile);if(p.Length==3){TopMost=p[0]!='0';localFood=p[1]!='0';deskFood=p[2]!='0';}}}catch(IOException){}

  var popup=new ContextMenuStrip();
  popup.Items.Add("显示/隐藏").Click+=delegate{ToggleTank();};
  var size=new ToolStripMenuItem();popup.Items.Add(size);
  var slider=new TrackBar{Minimum=25,Maximum=100,Value=percent,SmallChange=1,LargeChange=5,TickStyle=TickStyle.None,AutoSize=false,Size=new Size(210,30),BackColor=SystemColors.Menu};
  var host=new ToolStripControlHost(slider){AutoSize=false,Size=slider.Size,Margin=new Padding(6,4,6,0)};
  size.DropDownItems.Add(host);
  var caption=new ToolStripLabel{AutoSize=false,Size=new Size(210,22),TextAlign=ContentAlignment.MiddleCenter};
  size.DropDownItems.Add(caption);
  Action refreshSize=delegate{size.Text="大小 ("+percent+"%)";caption.Text="25%             "+percent+"%             100%";};
  slider.ValueChanged+=delegate{ResizeTank(slider.Value);refreshSize();};
  size.DropDownOpened+=delegate{slider.Focus();};
  refreshSize();var pass=new ToolStripMenuItem("切换穿透模式"){CheckOnClick=true};popup.Items.Add(pass);
  pass.Click+=delegate{moving=false;Capture=false;HideArrow(false);through=pass.Checked;Pass();};
  HandleCreated+=delegate{if(through||glass>0)Pass();};VisibleChanged+=delegate{if(Visible&&(through||glass>0))Pass();};
  popup.Items.Add("重置鱼缸位置").Click+=delegate{var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Right-Width-24,area.Bottom-Height-24);};
  popup.Items.Add("退出 PixelReef").Click+=delegate{QuitAll();};option=new ToolStripMenuItem("全屏壁纸");popup.Items.Insert(popup.Items.Count-1,option);option.Click+=delegate{SwitchWall();};popup.Opening+=delegate{size.Enabled=pass.Enabled=wall==null;};FormClosed+=delegate{EndAir();if(wall!=null)wall.Dispose();};var settings=new ToolStripMenuItem("\u8bbe\u7f6e");popup.Items.Insert(popup.Items.Count-1,settings);settings.Click+=delegate{Options(slider);};FormClosed+=delegate{if(prefs!=null)prefs.Close();};tray.Icon=Icon;tray.Text=Text;tray.ContextMenuStrip=popup;
  
  tray.Visible=true;
  Resize+=delegate{if(Visible&&WindowState==FormWindowState.Minimized)BeginInvoke(new Action(delegate{if(Visible&&WindowState==FormWindowState.Minimized)ToggleTank();}));};
  FormClosed+=delegate{clock.Stop();tray.Visible=false;tray.Dispose();popup.Dispose();};
 }
 static void RunTank(bool first){
  using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\PixelReefToggleTom")){
   if(!first){signal.Set();return;}
   using(var tank=new Tank()){
    tank.SetupTray();
    var watcher=new Timer();watcher.Interval=180;
    watcher.Tick+=delegate{if(signal.WaitOne(0))tank.ToggleTank();};watcher.Start();
    Application.Run(tank);watcher.Dispose();
   }
  }
 }
 Tank(){ShowInTaskbar=false;Text="PixelReef";FormBorderStyle=FormBorderStyle.None;ClientSize=new Size(492,312);StartPosition=FormStartPosition.Manual;var a=Screen.PrimaryScreen.WorkingArea;Location=new Point(a.Right-Width-24,a.Bottom-Height-24);TopMost=true;DoubleBuffered=true;Icon=new Icon(dir+"fish.ico");LoadLook();LoadGlass();LoadGrave();Scenery();if(!File.Exists(save)||!long.TryParse(File.ReadAllText(save),out fed))Feed();LoadStock();
 MouseDown+=(s,e)=>{if(through)return;Point hit=Logical(e.Location);if(e.Button==MouseButtons.Left){moving=hit.Y<21||hit.Y>=291;drag=e.Location;if(!moving)Drop(hit.X/3);}};
 MouseUp+=delegate{moving=false;};MouseMove+=(s,e)=>{if(through)return;if(moving)Location=new Point(Cursor.Position.X-drag.X,Cursor.Position.Y-drag.Y);mouse=Logical(e.Location);HideArrow(localFood&&!moving&&!dead&&mouse.Y>=21&&mouse.Y<291&&ClientRectangle.Contains(e.Location));};MouseLeave+=delegate{HideArrow(false);};FormClosed+=delegate{HideArrow(false);};var elapsed=System.Diagnostics.Stopwatch.StartNew();double previous=0;
clock.Interval=15;
clock.Tick+=delegate{
 double now=elapsed.Elapsed.TotalSeconds;
 double dt=Math.Min(.05,now-previous);previous=now;
 if(wall!=null&&!wall.Valid){SwitchWall();return;}if(dt>0)Step(dt*30);if(glass>0&&wall==null&&Visible)Present();if(wall!=null)wall.Invalidate();if(air!=null)air.UpdateArea();
};clock.Start();}
 [STAThread]static void Main(string[] args){Application.EnableVisualStyles();if(args.Length>0){File.WriteAllBytes(dir+"fish.ico",MakeIcon());
 save=dir+"test.txt";using(var a=new Tank()){if(a.Dead(a.fed+Hunger(2)-1,2)||!a.Dead(a.fed+Hunger(2),2))throw new Exception("clock");a.Drop(80);if(a.food.Count!=9)throw new Exception("drop");for(int i=0;i<110;i++)a.Step();if(a.food.Count>=9)throw new Exception("eat");using(var b=new Bitmap(492,312)){a.DrawToBitmap(b,a.ClientRectangle);b.Save(dir+"preview.png",System.Drawing.Imaging.ImageFormat.Png);}}return;}
 bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\PixelReefTom",out first)){RunTank(first);}}
}


// ---- Settings window chrome in the Windows 11 manner: rounded group cards, toggle switches, sliders, nav items, tiles.
// Everything is measured in logical pixels and multiplied by the screen scale once (Ui.Scale), instead of the old
// "grow with the window" scheme; the layout reflows instead.
static class Ui {
 public static float Scale=1;
 public static int px(float n){return (int)Math.Round(n*Scale);}
 public static void EnsureScale(Control c){if(Scale!=1)return;using(var g=c.CreateGraphics())Scale=Math.Max(1f,g.DpiX/96f);}
 public static Color C(int c){return Color.FromArgb(c>>16,(c>>8)&255,c&255);}
 public static Color C(int r,int g,int b){return Color.FromArgb(r,g,b);}
 public static Font Font(float px,FontStyle style){return new Font("Microsoft YaHei UI",px*Scale,style,GraphicsUnit.Pixel);}
 public static GraphicsPath Rounded(Rectangle r,int radius){
  var path=new GraphicsPath();int d=Math.Max(1,Math.Min(radius*2,Math.Min(r.Width,r.Height)));
  path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;
 }
}

// A white rounded panel with a hairline border. Its children are rows stacked top-down; a hairline is drawn between rows.
public sealed class Card : Panel {
 public int Radius=Ui.px(8);public Color Border=Ui.C(0xe1e1e1);
 public Card(){BackColor=Color.White;DoubleBuffered=true;SetStyle(ControlStyles.ResizeRedraw,true);}
 protected override void OnResize(EventArgs e){base.OnResize(e);if(Width>2&&Height>2){using(var p=Ui.Rounded(new Rectangle(0,0,Width,Height),Radius))Region=new Region(p);}Relayout();}
 public void Relayout(){int y=0;foreach(Control row in Controls){if(Visible&&!row.Visible)continue;row.Bounds=new Rectangle(0,y,Width,row.Height);y+=row.Height;}if(y>0&&y!=Height)Height=y;}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;
  using(var pen=new Pen(Ui.C(0xee,0xee,0xee)))for(int i=1;i<Controls.Count;i++)if(Controls[i].Visible&&Controls[i-1].Visible)g.DrawLine(pen,0,Controls[i].Top,Width,Controls[i].Top);
  using(var pen=new Pen(Border))g.DrawPath(pen,Ui.Rounded(new Rectangle(0,0,Width-1,Height-1),Radius));
 }
}

// Windows 11 style switch.
public sealed class Toggle : Control {
 bool on;public bool Checked{get{return on;}set{if(value==on)return;on=value;Invalidate();if(CheckedChanged!=null)CheckedChanged(this,EventArgs.Empty);}}
 public event EventHandler CheckedChanged;
 public Toggle(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);Cursor=Cursors.Hand;Size=new Size(Ui.px(42),Ui.px(21));}
 protected override void OnClick(EventArgs e){base.OnClick(e);if(Enabled)Checked=!Checked;}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Space){e.SuppressKeyPress=true;if(Enabled)Checked=!Checked;}}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var track=new Rectangle(0,1,Width-1,Height-2);int d=Math.Max(2,track.Height-1);
  using(var path=Ui.Rounded(track,d/2))using(var b=new SolidBrush(!Enabled?Ui.C(0xd0,0xd0,0xd0):on?Ui.C(0x21,0x65,0x78):Ui.C(0x8a,0x8a,0x8a)))g.FillPath(b,path);
  int knob=track.Height-Ui.px(6);int kx=on?track.Right-knob-Ui.px(3):track.X+Ui.px(3);
  using(var kb=new SolidBrush(Color.White))g.FillEllipse(kb,kx,track.Y+Ui.px(3),knob,knob);
  if(Focused&&ShowFocusCues)using(var pen=new Pen(Ui.C(0x1a,0x1a,0x1a)){DashStyle=DashStyle.Dot})g.DrawRectangle(pen,track.X-2,track.Y-2,track.Width+3,track.Height+3);
 }
}

// Windows 11 style slider: hairline track, accent fill, round thumb, optional tick marks; continuous unless Tick is set.
public sealed class Slider : Control {
 int min,max=100,val,tick=1;bool drag;int pad;
 public int Minimum{get{return min;}set{min=value;}}
 public int Maximum{get{return max;}set{max=Math.Max(min+1,value);if(val>max)val=max;Invalidate();}}
 public int Tick{get{return tick;}set{tick=Math.Max(1,value);}}
 public int Value{get{return val;}set{int v=Math.Max(min,Math.Min(max,value));v=min+(int)Math.Round((v-min)/(double)tick)*tick;if(v>max)v=max;if(v==val)return;val=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
 public event EventHandler ValueChanged;
 public Slider(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);pad=Ui.px(8);Size=new Size(Ui.px(180),Ui.px(26));}
 int Pos(int v){return pad+(int)Math.Round((Width-2*pad)*(double)(v-min)/Math.Max(1,max-min));}
 void SetFrom(int x){Value=min+(int)Math.Round((x-pad)*(double)(max-min)/Math.Max(1,Width-2*pad));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(!Enabled)return;Focus();drag=true;SetFrom(e.X);}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(drag)SetFrom(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);drag=false;}
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Down)Value=val-tick;else if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Up)Value=val+tick;else if(e.KeyCode==Keys.Home)Value=min;else if(e.KeyCode==Keys.End)Value=max;else return;
  e.Handled=true;e.SuppressKeyPress=true;
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int y=Height/2,th=Math.Max(2,Ui.px(4));var off=!Enabled?Ui.C(0xd8,0xd8,0xd8):Ui.C(0xe0,0xe0,0xe0);var on=!Enabled?Ui.C(0xc0,0xc0,0xc0):Ui.C(0x21,0x65,0x78);
  using(var b=new SolidBrush(off))g.FillRectangle(b,pad,y-th/2,Width-2*pad,th);
  int p=Pos(val);using(var b=new SolidBrush(on))g.FillRectangle(b,pad,y-th/2,p-pad,th);
  if((max-min)/tick<=20&&tick>1)using(var b=new SolidBrush(off))for(int v=min;v<=max;v+=tick){int x=Pos(v);g.FillRectangle(b,x-1,y+Ui.px(8),2,Ui.px(4));}
  int r=Ui.px(7);using(var b=new SolidBrush(on))g.FillEllipse(b,p-r,y-r,2*r,2*r);
  using(var b=new SolidBrush(Color.White))g.FillEllipse(b,p-r/2,y-r/2,r,r);
  if(Focused&&ShowFocusCues)using(var pen=new Pen(Ui.C(0x1a,0x1a,0x1a)){DashStyle=DashStyle.Dot})g.DrawRectangle(pen,pad-3,y-r-3,Width-2*pad+6,2*r+6);
 }
}

// Sidebar entry: a highlight pill on hover, plus the accent bar when selected.
public sealed class NavItem : Control {
 bool sel,hover;
 public bool Selected{get{return sel;}set{if(value==sel)return;sel=value;Invalidate();}}
 public NavItem(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Cursor=Cursors.Hand;Size=new Size(Ui.px(168),Ui.px(34));}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  if(sel||hover)using(var path=Ui.Rounded(new Rectangle(0,0,Width-1,Height-1),Ui.px(4)))using(var b=new SolidBrush(sel?Ui.C(0xe4,0xe4,0xe4):Ui.C(0xeb,0xeb,0xeb)))g.FillPath(b,path);
  if(sel)using(var b=new SolidBrush(Ui.C(0x21,0x65,0x78)))g.FillRectangle(b,0,Height/2-Ui.px(9),Ui.px(3),Ui.px(18));
  TextRenderer.DrawText(g,Text,Font,new Rectangle(Ui.px(16),0,Width-Ui.px(20),Height),Enabled?Ui.C(0x1a,0x1a,0x1a):Ui.C(0xa0,0xa0,0xa0),TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
 }
}

// A white rounded tile for the grid pages; the border warms up on hover and turns accent when selected. Pages paint the picture area.
public class Tile : Panel {
 public bool Hoverable;public bool Selected;
 public Tile(){BackColor=Color.White;DoubleBuffered=true;SetStyle(ControlStyles.ResizeRedraw,true);}
 protected override void OnResize(EventArgs e){base.OnResize(e);if(Width>2&&Height>2){using(var p=Ui.Rounded(new Rectangle(0,0,Width,Height),Ui.px(8)))Region=new Region(p);}}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);if(Hoverable)Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);bool hot=Hoverable&&Enabled&&ClientRectangle.Contains(PointToClient(Cursor.Position));
  using(var pen=new Pen(Selected?Ui.C(0x21,0x65,0x78):hot?Ui.C(0xb0,0xb0,0xb0):Ui.C(0xe1,0xe1,0xe1),Selected?Math.Max(2,Ui.px(1.5f)):1))e.Graphics.DrawPath(pen,Ui.Rounded(new Rectangle(0,0,Width-1,Height-1),Ui.px(8)));
 }
}

// The first tile of the fish page: a dashed frame with a plus sign, opening the add dialog.
public sealed class AddTile : Tile {
 public AddTile(){Hoverable=true;Cursor=Cursors.Hand;}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var pen=new Pen(Enabled?Ui.C(0xb4,0xb4,0xb4):Ui.C(0xdc,0xdc,0xdc)){DashStyle=DashStyle.Dash})g.DrawPath(pen,Ui.Rounded(new Rectangle(Ui.px(8),Ui.px(8),Width-1-Ui.px(16),Height-1-Ui.px(16)),Ui.px(6)));
  int cx=Width/2,cy=Ui.px(56),s=Ui.px(14),t=Math.Max(2,Ui.px(2));
  using(var b=new SolidBrush(Enabled?Ui.C(0x21,0x65,0x78):Ui.C(0xc8,0xc8,0xc8))){g.FillRectangle(b,cx-s,cy-t/2,2*s,t);g.FillRectangle(b,cx-t/2,cy-s,t,2*s);}
  TextRenderer.DrawText(g,Text,Font,new Rectangle(0,Ui.px(104),Width,Ui.px(28)),Enabled?Ui.C(0x1a,0x1a,0x1a):Ui.C(0xa0,0xa0,0xa0),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 }
}


// Quantity stepper: a bordered "−", the value, a bordered "+".
public sealed class Stepper : Control {
 int min=1,max=20,val=1;Rectangle minus,plus;bool overMinus,overPlus;
 public int Minimum{get{return min;}set{min=value;if(val<min)val=min;Invalidate();}}
 public int Maximum{get{return max;}set{max=Math.Max(min,value);if(val>max)val=max;Invalidate();}}
 public int Value{get{return val;}set{int v=Math.Max(min,Math.Min(max,value));if(v==val)return;val=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
 public event EventHandler ValueChanged;
 public Stepper(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Cursor=Cursors.Hand;Size=new Size(Ui.px(120),Ui.px(32));}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Cursor=Enabled?Cursors.Hand:Cursors.Default;Invalidate();}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);bool m=minus.Contains(e.Location),p=plus.Contains(e.Location);if(m!=overMinus||p!=overPlus){overMinus=m;overPlus=p;Invalidate();}}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);overMinus=overPlus=false;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button!=MouseButtons.Left||!Enabled)return;if(minus.Contains(e.Location)){if(Value>min)Value--;}else if(plus.Contains(e.Location)){if(Value<max)Value++;}}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int h=Height;minus=new Rectangle(0,0,h,h);plus=new Rectangle(Width-h,0,h,h);
  foreach(var r in new[]{minus,plus}){
   bool on=r==minus?overMinus:overPlus,enabled=Enabled&&(r==minus?Value>min:Value<max);
   using(var path=Ui.Rounded(new Rectangle(r.X,r.Y,r.Width-1,r.Height-1),Ui.px(4))){
    using(var b=new SolidBrush(on&&enabled?Ui.C(0xe9,0xe9,0xe9):Color.White))g.FillPath(b,path);
    using(var pen=new Pen(Enabled?Ui.C(0xd5,0xd5,0xd5):Ui.C(0xe4,0xe4,0xe4)))g.DrawPath(pen,path);
   }
   int cx=r.X+r.Width/2,cy=r.Height/2,s=Ui.px(5),t=Math.Max(2,Ui.px(1.5f));
   using(var b=new SolidBrush(enabled?Ui.C(0x1a,0x1a,0x1a):Ui.C(0xc8,0xc8,0xc8))){g.FillRectangle(b,cx-s,cy-t/2,2*s,t);if(r==plus)g.FillRectangle(b,cx-t/2,cy-s,t,2*s);}
  }
  TextRenderer.DrawText(g,Value.ToString(),Font,new Rectangle(minus.Right,0,plus.X-minus.Right,Height),Enabled?Ui.C(0x1a,0x1a,0x1a):Ui.C(0xa0,0xa0,0xa0),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 }
}

// Dropdown: a field showing the chosen item; clicking opens a rounded popup list of NavItems (two columns past eight
// items). The popup never takes activation (like a system menu), so the dialog stays active; choosing an item, Escape,
// or pressing the mouse anywhere else closes it.
public sealed class DropList : Control {
 string[] items=new string[0];int index=-1;DropPopup popup;Closer closer;
 public string[] Items{get{return items;}set{items=value??new string[0];index=-1;Invalidate();}}
 public int SelectedIndex{get{return index;}set{if(value==index)return;index=value;Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
 public event EventHandler SelectedIndexChanged;
 public DropList(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);Cursor=Cursors.Hand;Size=new Size(Ui.px(260),Ui.px(34));}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Cursor=Enabled?Cursors.Hand:Cursors.Default;Invalidate();}
 protected override void OnClick(EventArgs e){base.OnClick(e);if(!Enabled)return;if(popup!=null)Close();else Open();}
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);
  if(popup==null){if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space){e.SuppressKeyPress=true;Open();}}
  else if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Close();}
 }
 void Close(){if(popup!=null)popup.Close();}
 void Open(){
  popup=new DropPopup();
  int cols=items.Length>8?2:1,rows=(items.Length+cols-1)/cols,iw=Ui.px(250),ih=Ui.px(36);
  popup.Size=new Size(cols*iw+Ui.px(16),rows*ih+Ui.px(16));
  using(var path=Ui.Rounded(new Rectangle(0,0,popup.Width,popup.Height),Ui.px(8)))popup.Region=new Region(path);
  popup.Paint+=(s,e)=>{using(var pen=new Pen(Ui.C(0xd5,0xd5,0xd5)))e.Graphics.DrawRectangle(pen,0,0,popup.Width-1,popup.Height-1);};
  for(int i=0;i<items.Length;i++){
   int id=i;var item=new NavItem{Text=items[i],Font=Ui.Font(13,FontStyle.Regular),Selected=i==index,Size=new Size(iw,ih),Location=new Point(Ui.px(8)+(i/rows)*iw,Ui.px(8)+(i%rows)*ih)};
   item.Click+=delegate{SelectedIndex=id;Close();};popup.Controls.Add(item);
  }
  var pt=Parent==null?PointToScreen(Point.Empty):Parent.PointToScreen(Location);popup.Location=new Point(pt.X,pt.Y+Height);
  closer=new Closer(popup,this);Application.AddMessageFilter(closer);
  popup.Closed+=delegate{popup=null;Application.RemoveMessageFilter(closer);closer=null;Invalidate();};
  popup.Show(this);Invalidate();
 }
 // Closes the popup on a mouse press outside both the popup and its field.
 sealed class Closer : IMessageFilter {
  readonly Form popup;readonly Control owner;
  public Closer(Form popup,Control owner){this.popup=popup;this.owner=owner;}
  public bool PreFilterMessage(ref Message m){
   if((m.Msg==0x201||m.Msg==0x204)&&!popup.IsDisposed){var p=Cursor.Position;var own=owner.RectangleToScreen(owner.ClientRectangle);if(!popup.Bounds.Contains(p)&&!own.Contains(p))popup.Close();}
   return false;
  }
 }
 sealed class DropPopup : Form {
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000000;return cp;}}
  public DropPopup(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;BackColor=Color.White;}
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var box=new Rectangle(0,0,Width-1,Height-1);
  using(var path=Ui.Rounded(box,Ui.px(6))){
   using(var b=new SolidBrush(Enabled?Color.White:Ui.C(0xf5,0xf5,0xf5)))g.FillPath(b,path);
   using(var pen=new Pen(!Enabled?Ui.C(0xe4,0xe4,0xe4):popup!=null||Focused?Ui.C(0x21,0x65,0x78):Ui.C(0xd5,0xd5,0xd5)))g.DrawPath(pen,path);
  }
  string text=index>=0&&index<items.Length?items[index]:"";if(text.Length>0&&text.Contains("      "))text=text.Substring(0,text.IndexOf("      "));
  TextRenderer.DrawText(g,text,Font,new Rectangle(Ui.px(12),0,Width-Ui.px(40),Height),Enabled?Ui.C(0x1a,0x1a,0x1a):Ui.C(0xa0,0xa0,0xa0),TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
  int cx=Width-Ui.px(16),cy=Height/2,s=Ui.px(4);
  using(var pen=new Pen(Enabled?Ui.C(0x1a,0x1a,0x1a):Ui.C(0xa0,0xa0,0xa0),Math.Max(1,Ui.px(1.2f)))){g.DrawLine(pen,cx-s,cy-Ui.px(2),cx,cy+Ui.px(2));g.DrawLine(pen,cx,cy+Ui.px(2),cx+s,cy-Ui.px(2));}
 }
}

// A selectable list row with a check box: used by the batch-net dialog.
public sealed class CheckRow : Control {
 bool on,hover;
 public bool Danger;
 public bool Checked{get{return on;}set{if(value==on)return;on=value;Invalidate();if(CheckedChanged!=null)CheckedChanged(this,EventArgs.Empty);}}
 public event EventHandler CheckedChanged;
 public CheckRow(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Cursor=Cursors.Hand;Height=Ui.px(38);}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
 protected override void OnClick(EventArgs e){base.OnClick(e);Checked=!Checked;}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  if(hover)using(var path=Ui.Rounded(new Rectangle(0,0,Width-1,Height-1),Ui.px(4)))using(var b=new SolidBrush(Ui.C(0xf3,0xf3,0xf3)))g.FillPath(b,path);
  int s=Ui.px(18);var box=new Rectangle(Ui.px(18),(Height-s)/2,s,s);
  using(var path=Ui.Rounded(box,Ui.px(4))){
   if(on)using(var b=new SolidBrush(Ui.C(0x21,0x65,0x78)))g.FillPath(b,path);
   using(var pen=new Pen(on?Ui.C(0x21,0x65,0x78):Ui.C(0x8a,0x8a,0x8a)))g.DrawPath(pen,path);
  }
  if(on)using(var pen=new Pen(Color.White,Math.Max(2,Ui.px(1.6f)))){g.DrawLine(pen,box.Left+Ui.px(4),box.Top+Ui.px(9),box.Left+Ui.px(8),box.Top+Ui.px(13));g.DrawLine(pen,box.Left+Ui.px(8),box.Top+Ui.px(13),box.Left+Ui.px(14),box.Top+Ui.px(5));}
  TextRenderer.DrawText(g,Text,Font,new Rectangle(Ui.px(48),0,Width-Ui.px(56),Height),Danger?Ui.C(0xb2,0x4c,0x44):Ui.C(0x1a,0x1a,0x1a),TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
 }
}
