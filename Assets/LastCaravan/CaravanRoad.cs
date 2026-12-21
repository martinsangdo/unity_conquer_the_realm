using UnityEngine;
using static UnityEngine.Mathf;
using Unit=LastCaravan.Journey.Unit;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly int[] Stride={2,6,7,8};
        static readonly int[] Wings={0,1,2,1};
        static readonly string[] Names={"","Archer","Healer","Mage","Wolf Warrior","Knight"};
        float Bounce(int i)=>Sin(road*.31f+i*2)*3;
        void Shadow(float x,float y,float w)
        {
            Shine(x,y,w*1.45f,58,new Color(.15f,.04f,0,.92f));
        }

        void Wagon(float x,float y,int kind,float width)
        {
            float b=Bounce(kind);
            Shadow(x,y,width);
            if(kind==0&&Run==null)Box(x+width/2,y-60,100,13,bronze,4);
            if(kind==0&&Run==null)Box(x+width/2,y-64,100,4,gold,2);
            float height=width*.84f;
            Sprite(cart,kind==0?0:kind+2,x,y-46-height/2+b,width,height);
            float d=width*.37f;
            for(int side=-1;side<=1;side+=2)
                Sprite(cart,1,x+width*.295f*side,y-d/2,d,d,false,road*Rad2Deg/(d*.112f));
        }
        void Lead(float x,float y,float w)
        {
            float size=w*.89f;
            float horse=x+w*.82f;
            Shadow(horse,y,size);
            Sprite(cart,Stride[(int)(road*.09f)%4],horse,y-size*.38f,size,size*.76f);
            Line(new Vector2(x,y-80),new Vector2(horse+24,y-80),9,bronze);
            Wagon(x,y,0,w);
        }

        void Person(int id,float x,float feet,float height,bool flip=false,float attack=0)
        {
            int frame=id==1?8+(attack>0?Clamp((int)((.37f-attack)*11)+1,1,3):0):
                (id==2?12:14)+(attack>0?1:0);
            if(id==5)Sprite(cast,4,x,feet-height/2,height*.88f,height,flip);
            else if(id==4)Sprite(foes,12,x,feet-height/2,height*1.1f,height,flip);
            else Sprite(cast,frame,x,feet-height/2,height*(frame==10?.98f:.85f),height,flip);
        }

        // Draw the squad back to front by the actual world foot point.
        readonly System.Collections.Generic.List<(float y,int part,Unit actor)> layers=new();
        void Queue(int part,Vector2 p,Unit u=null)=>layers.Add((p.y,part,u));
        float ArtScale=>Zoom/2.55f;
        void Convoy()
        {
            layers.Clear();
            Queue(-1,Run.Horse);
            Vector2 last=Run.Horse;
            for(int i=0;i<=3;i++)
            {
                var u=Run.PassengerAt(i);
                if(i!=0&&u==null)break;
                var p=Run.Cart(i);
                Line(map.Project(last+Vector2.down*11),map.Project(p+Vector2.down*11),4*Zoom,bronze);
                last=p;
                Queue(i,p,u);
                if(i!=0&&(u.Moving||u.Posted))Queue(i+4,u.Pos,u);
            }
            foreach(var hire in Run.Recruits)Queue(hire.Ranged?9:8,hire.Pos,hire);
            foreach(var e in Run.Enemies)Queue(10,e.Pos,e);
            Queue(8,Run.Knight.Pos,Run.Knight);
            if(Run.Wolf.Active)Queue(8,Run.Wolf.Pos,Run.Wolf);
            layers.Sort((a,b)=>a.y.CompareTo(b.y));
            foreach(var piece in layers)
            {
                var unit=piece.actor;
                int i=piece.part;
                if(i==8||i==10){Fighter(unit,i==10);continue;}
                if(i<0)
                {
                    var horse=map.Project(Run.Horse);
                    Shadow(horse.x,horse.y,43*Zoom);
                    Sprite(cart,Stride[(int)Run.HorseGait%4],horse.x,horse.y-17*Zoom,46*Zoom,35*Zoom,Run.Direction.x<0);
                    continue;
                }
                if(i>=5)
                {
                    var rider=map.Project(unit.Pos);
                    Shadow(rider.x,rider.y,33*Zoom);
                    Person(Portrait(unit),rider.x,rider.y-Abs(Sin(unit.Gait*PI*.5f))*5,44*Zoom,unit.Facing<0,unit.Attack);
                    continue;
                }
                Vector2 point=map.Project(Run.Cart(i));
                var old=GUI.matrix;
                float scale=.224f*Zoom;
                GUI.matrix=old*Matrix4x4.TRS(point,Quaternion.identity,new Vector3(scale,scale,1))*
                    Matrix4x4.Translate(new Vector3(-800,-600,0));
                if(i>0&&!unit.Moving&&!unit.Posted)
                    Person(Portrait(unit),800,544+Bounce(Portrait(unit))+Sin(t*4+i)*3,238,unit.Facing<0,unit.Attack);
                Wagon(800,600,i==0?0:Portrait(unit),i==0?239:201);
                GUI.matrix=old;
            }
        }

        void Fighter(Unit u,bool enemy=false)
        {
            if(!u.Active)return;
            var point=map.Project(u.Pos);
            float x=point.x,y=point.y;
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.Translate(point)*Matrix4x4.Scale(new Vector3(.65f*ArtScale,.65f*ArtScale,1))*Matrix4x4.Translate(-point);
            bool wolf=u==Run.Wolf;
            int stride=(int)u.Gait%4;
            bool running=u.Moving;
            int hit=Clamp((int)((.36f-u.Attack)*9),0,2);
            bool attacking=u.Attack>0;
            float h=enemy?(u.Kind==0?142:u.Kind==1?106:190):wolf?178:194;
            float w=enemy?(u.Kind==0?144:u.Kind==1?183:208):wolf?203:176;
            float step=running?Abs(Sin(u.Gait*PI*.5f))*5:Sin(t*4+u.Kind)*2;
            Shadow(x,y,w);
            if(enemy||wolf)
            {
                int frame=(wolf?12:u.Kind*4)+(attacking?2+Min(1,hit):running?stride%2:0);
                if(attacking&&hit==0)h*=1.16f;
                Sprite(foes,frame,x,y-h/2-step,w,h,wolf?u.Facing<0:u.Facing>0);
            }
            else Sprite(cast,attacking?5+hit:running?stride:4,x,y-h/2-step,
                attacking&&hit>0?225:w,h,u.Facing<0);
            if(u.Flash>0)Shine(x,y-90,205,200,new Color(1,.78f,.37f,u.Flash*6));
            if(attacking&&hit==1)
            {
                float sx=x+u.Facing*90;
                Shine(sx,y-87,165,155,gold);
                Sprite(hud,8,sx,y-87,42,50,false,24);
            }
            if(enemy&&u.HP<u.MaxHP)
            {
                Box(x,y-h-20,108,14,ink,6);
                float bar=102*u.HP/u.MaxHP;
                Box(x-51+bar/2,y-h-20,bar,9,Color.red,4);
            }
            GUI.matrix=matrix;
        }

        int Portrait(Unit u)=>u.Ranged||u==Run.Archer?1:u==Run.Healer?2:3;
        float SiteHeight=>176*ArtScale+29;
        Vector2 SiteLabel(int i,Vector2 p)=>i==1
            ? p+new Vector2(84+35*Zoom,-SiteHeight*.56f)
            : p+Vector2.down*SiteHeight;
        static readonly string[] SiteNames={"Archer","Healer","Wolf","Mage","Knight","Archer"};
        static readonly int[] SiteTypes={1,2,4,3,5,1};
        void Prison(Vector2 site,int captive)
        {
            Vector2 c=map.Project(site);
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.Translate(c)*Matrix4x4.Scale(new Vector3(.62f*ArtScale,.62f*ArtScale,1))*Matrix4x4.Translate(-c);
            Shadow(c.x,c.y,300);
            Box(c.x-10,c.y-118,176,192,new Color(.14f,.07f,.04f,.68f),14);
            Sprite(hud,0,c.x,c.y-142,258,284);
            // Frame the captive with the cage posts but keep the face readable.
            Person(captive,c.x-13,c.y-35,182,true);
            Rect lockUV=hud.uv[0];
            lockUV.height*=.34f;
            GUI.DrawTextureWithTexCoords(new Rect(c.x-129,c.y-96.56f,258,96.56f),hud.texture,lockUV);
            if(Run.Rescuing){GUI.matrix=matrix;return;}
            float pulse=Sin(t*5)*9;
            Shine(c.x,c.y-38,195,185,gold);
            Sprite(hud,1,c.x+65+pulse,c.y+24+pulse,121,127);
            GUI.matrix=matrix;
            if(Run.Minute||Run.Rescued!=0)return;
            Vector2 start=map.Project(Run.Knight.Pos)+new Vector2(56,-32);
            Vector2 end=c+new Vector2(-80,-32);
            if(Vector2.Distance(end,start)<90)return;
            for(int i=0;i<10;i++)
            {
                var p=Vector2.Lerp(start,end,(i+t*4)%10/10);
                Shine(p.x,p.y,37,37,gold);
                Box(p.x,p.y,11,11,cream,6);
            }
            Vector2 axis=(start-end).normalized;
            var cross=new Vector2(-axis.y,axis.x);
            Line(end,end+axis*24+cross*14,8,gold);
            Line(end,end+axis*24-cross*14,8,gold);
        }

        void Dragon()
        {
            var p=map.Project(Run.BossPos);
            int frame=Run.Warning>0||Run.Fire>0?3:Wings[(int)(t*4)%4];
            float h=frame==0||frame==3?313:frame==1?259:209;
            Shadow(p.x,p.y,462);
            Sprite(boss,frame,p.x+12,p.y-h/2+6*Sin(t*4),325,h);
            if(Run.BossFlash>0)Shine(p.x,p.y-150,380,310,new Color(1,.37f,.15f,Run.BossFlash*4));
            if(Run.Warning>0)Shine(p.x-135,p.y-139,240,210,new Color(1,.35f,0,.8f+Sin(t*20)*.2f));
        }

        void DrawEffects(System.Collections.Generic.List<Journey.FX> effects)
        {
            foreach(var f in effects)
            {
                float a=1-f.Life/f.Duration;
                var fromPoint=map.Project(f.From);
                var toPoint=f.Kind==3?f.To:map.Project(f.To);
                var p=Vector2.Lerp(fromPoint,toPoint,a);
                if(f.Kind==0)
                {
                    var d=(toPoint-fromPoint).normalized;
                    Shine(p.x,p.y,165,68,gold);
                    Line(p-d*100,p,6,gold);
                    Line(p-d*65,p,3,cream);
                    var v=new Vector2(d.y,-d.x)*11;
                    Line(p,p-d*22+v,6,cream);Line(p,p-d*22-v,6,cream);
                }
                else if(f.Kind==1)
                {
                    Shine(p.x,p.y,120,140,Color.green);
                    Text("+",p.x,p.y,65);
                }
                else if(f.Kind==2)
                {
                    Shine(p.x,p.y,180,135,Color.magenta);
                    Shine(p.x,p.y,65,68,cream);
                }
                else if(f.Kind==3)Sprite(hud,4,p.x,p.y,44,44);
                else
                {
                    Shine(p.x,p.y,350,160,gold);
                    Text(Names[f.Recruit]+" rescued!",p.x,p.y,44);
                }
            }
        }

        void Effects()
        {
            DrawEffects(Run.Effects);
            Vector2 middle=Run.Lead;
            int last=Run.PassengerAt(3)!=null?3:Run.PassengerAt(2)!=null?2:Run.PassengerAt(1)!=null?1:0;
            if(last>0)middle=Vector2.Lerp(middle,Run.Cart(last),.36f);
            var shieldCenter=map.Project(middle+Vector2.down*18);
            float radius=174*Zoom;
            if(Run.Shield>0)
            {
                GUI.DrawTexture(new Rect(shieldCenter.x-radius,shieldCenter.y-radius*.82f,2*radius,1.64f*radius),dome);
                for(int i=0;i<14;i++)
                {
                    float a=(t*.42f+i*.22f)%PI;
                    Shine(shieldCenter.x-radius*.93f*Cos(a),shieldCenter.y-radius*.76f*Sin(a),68,68,Color.cyan);
                }
            }
            if(Run.Fire>0)
            {
                var from=map.Project(Run.BossPos)-new Vector2(132,138);
                var to=Run.Shield>0?shieldCenter+(from-shieldCenter).normalized*radius*.89f:map.Project(Run.Lead)+Vector2.down*48;
                Line(from,to,57,new Color(1,.2f,.01f,.92f));
                Line(from,to,37,gold);
                for(int i=0;i<24;i++)
                {
                    float d=(t*2+i/24f)%1;
                    var p=Vector2.Lerp(from,to,d);
                    float flicker=Sin(i*25.6f+t*23)*d;
                    p.y+=flicker*65;
                    Shine(p.x,p.y,95,78,new Color(1,.31f,.03f,.65f));
                    Line(p,p+new Vector2(-15,14*flicker),5+d*14,gold);
                }
                Line(from,to,12,cream);
                Shine(to.x,to.y,115,145,cream);
                if(Run.Perfect)Text("Perfect Rally!",800,290,66,gold);
            }
        }

        void Landscape(int region) => GUI.DrawTexture(new Rect(0,0,1600,900),bg[region]);

        void Draw()
        {
            if(Run==null){ Camp();return; }
            if(Overview){OverviewScreen();return;}
            map.Draw();
            if(Run.Minute)ForestPass(ScreenPoint(Vector2.zero),Zoom*Run.WorldScale);
            if(Run.Boss)Dragon();
            if(Run.Manual&&preview!=null)
            {
                while(preview.Count>1 && Run.Grid.Clear(Run.Lead,preview[1]))preview.RemoveAt(0);
                Vector2 from=Run.Lead;
                foreach(var wp in preview)
                {
                    float length=Vector2.Distance(from,wp);
                    for(float d=10;d<length;d+=14)Dot(map.Project(Vector2.Lerp(from,wp,d/length)),true);
                    from=wp;
                }
                var p=map.Project(Run.Destination);
                Shine(p.x,p.y,95,42,gold);
                Sprite(hud,7,p.x+20,p.y-31,53,64);
            }
            if(Run.Minute&&!Run.Boss)
            {
                SurvivalField();
                CastleMarker(ScreenPoint(Run.Castle),false);
                foreach(var camp in Run.Camps)CampMarker(ScreenPoint(camp));
            }
            if(Run.Minute)OrdersOnGround();
            Convoy();
            if(Run.Cage>0)Prison(Run.CagePos,Run.Cage);
            if(Run.Minute&&!Run.Boss)
            {
                for(int i=0;i<Run.Sites.Length;i++)
                {
                    if(!Run.Seen[i]||Run.Claimed[i])continue;
                    Prison(Run.Sites[i],SiteTypes[i]);
                    var p=map.Project(Run.Sites[i]);
                    var label=SiteLabel(i,p);
                    Plate(label.x,label.y,166,54,false,25);
                    Text(SiteNames[i],label.x,label.y,35,gold);
                }
            }
            Effects();
            if(pressing&&drag>=0&&!Modal)
            {
                var p=Run.Minute?Hero(drag).Pos:drag==0?Run.Knight.Pos:Run.Wolf.Pos;
                Line(map.Project(p),pointer,6,gold);
                Shine(pointer.x,pointer.y,140,55,gold);
            }
            Hud();
            MapButton();
            if(tray!=Tray.None)DrawTray();
            else if(ChoosingRoute)RoutePanel();
            else if(Recruiting)RecruitmentPanel();
            else if(Modal)Overlay();
        }
    }
}
