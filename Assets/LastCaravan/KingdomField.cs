using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly string[] siteTitle={"Windmill","Watchtower","Barracks","Moon shrine","Forge"};
        static readonly string[] benefit={"Recover a heart after each battle","Fire on nearby enemies","Train a knight every 35s, up to four","Add magic to the king's attacks","Raise army damage by 25%"};
        static readonly Color jade=new Color32(120,255,189,255), scarlet=new Color32(255,70,40,255);
        readonly List<Kingdom.Unit> formation=new();
        static bool OnField(Vector2 p)=>p.x> -200&&p.x<1800&&p.y> -120&&p.y<1250;

        void DrawKingdom()
        {
            if(Atlas){KingdomAtlas();return;}
            var r=Realm;
            if(r.Won)
            {
                float z=SmoothStep(0,1,finishTime/2);
                var offset=Vector2.Lerp(map.Project(Vector2.zero),Vector2.zero,z);
                float factor=Lerp(Zoom*r.Grid.Scale,1600f/1672,z);
                map.DrawAt(offset,factor);
                ForestPass(offset,factor);
                for(int i=0;i<r.Buildings.Length;i++)if(r.Restored[i])Flag(offset+r.Buildings[i]/r.Grid.Scale*factor,true);
                Flag(offset+r.Castle/r.Grid.Scale*factor,true);
                if(finishTime<2)
                {
                    for(int i=0;i<72;i++)
                    {
                        float x=Repeat(i*383+Sin(i+finishTime*3)*45,1600);
                        float y=Repeat(i*119+finishTime*346,970)-40;
                        Box(x,y,6+Abs(Sin(i+finishTime*8))*9,10,i%3==0?jade:i%3==1?gold:cream,3);
                    }
                }
                FinishPanel();return;
            }
            map.Draw();
            ForestPass(map.Project(Vector2.zero),Zoom*r.Grid.Scale);
            if(!r.Boss)Landmarks();
            else Danger();
            RouteDots();
            formation.Clear();
            formation.AddRange(r.Units);
            formation.AddRange(r.Enemies);
            formation.Sort((a,b)=>a.Pos.y.CompareTo(b.Pos.y));
            foreach(var u in formation)DrawSoldier(u);
            if(r.Boss)
            {
                var p=map.Project(r.BossPos);
                int frame=r.Fire>0?3:Wings[(int)(t*4)%4];
                float h=frame==0||frame==3?313:frame==1?259:209;
                Shadow(p.x,p.y,395);
                Sprite(boss,frame,p.x,p.y-h/2+6*Sin(t*4),325,h);
            }
            DrawEffects(r.Effects);
            KingdomHud();
            if(r.Building>=0)Settlement();
            if(r.Lost)FinishPanel();
        }

        void RouteDots()
        {
            if(!Realm.Moving||preview==null)return;
            while(preview.Count>1&&Realm.Grid.Clear(Realm.Lead,preview[1]))preview.RemoveAt(0);
            var a=Realm.Lead;
            foreach(var wp in preview)
            {
                float d=Vector2.Distance(a,wp);
                for(float s=20;s<d;s+=23)
                {
                    var p=map.Project(Vector2.Lerp(a,wp,s/d));
                    if(!OnField(p))continue;
                    Box(p.x,p.y,12,12,ink,6);Box(p.x,p.y,8,8,gold,4);
                }
                a=wp;
            }
            var goal=map.Project(Realm.Destination);
            Ring(goal,48,20,jade);
        }

        void Ring(Vector2 p,float rx,float ry,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(p.x-rx,p.y-ry,rx*2,ry*2),dome);
            GUI.color=Color.white;
        }

        void Flag(Vector2 p,bool raised)
        {
            float y=p.y-(raised?123:90);
            Box(p.x,p.y-52,10,108,ink,4);
            Box(p.x,p.y-53,5,108,gold,2);
            Box(p.x,y,17,17,gold,9);
            for(int j=0;j<9;j++)
            {
                float x=p.x+7+j*8,dy=y+31+4*Sin(j*.55f-t*4);
                Box(x,dy,10,51,gold);
                Box(x,dy,10,44,raised?blue:bronze);
            }
            Text(raised?"+":"?",p.x+37,y+31,38);
        }

        void Landmark(Vector2 p,int i)
        {
            bool raised=Realm.Restored[i];
            float x=p.x,y=p.y;
            Shadow(x,y,154);
            // Stone foundation. The damaged roof rises and a banner unfurls on restoration.
            float build=raised?(i==recentSite?SmoothStep(0,1,(t-restoredAt)*1.2f):1):0;
            float height=42+(i==1?100:50)*build;
            Box(x,y-height/2,114,height+8,ink,7);
            Box(x,y-height/2,106,height,bronze,5);
            for(int row=0;row<height/21;row++)
                for(int col=0;col<3;col++)
                    Box(x+(col-1)*34,y-row*20-12,32,18,row%2==0?new Color32(213,172,120,255):new Color32(196,146,99,255),4);
            Box(x,y-20,30,45,ink,14);
            Box(x,y-15,20,33,raised?gold:bronze,8);
            if(raised)
            {
                for(int k=0;k<8;k++)
                {
                    Box(x,y-height-k*6,132-k*13,10,ink,3);
                    Box(x,y-height-k*6-2,126-k*13,6,i==3?new Color32(123,83,178,255):blue,2);
                }
                if(i==0)
                {
                    for(int j=0;j<4;j++)
                    {
                        var v=new Vector2(Cos(t+j*PI/2),Sin(t+j*PI/2));
                        var c=new Vector2(x,y-height+6);
                        Line(c,c+v*70,9,bronze);Line(c+v*27,c+v*68,15,cream);
                    }
                }
                if(i==3||i==4)Shine(x,y-height,148,180,i==3?Color.magenta:gold);
                Person(2,x-62,y+10+3*Sin(5*t),54,false,Sin(t*4)>0?.2f:0);
                if(i==recentSite&&t-restoredAt<2)Shine(x,y-48,385,310,gold);
            }
            Flag(p+new Vector2(53,0),raised);
            Box(x,y+32,213,50,navy,21);
            Text(siteTitle[i],x,y+31,31,raised?jade:cream);
        }

        void Landmarks()
        {
            var r=Realm;
            for(int i=0;i<r.Buildings.Length;i++)
            {
                var p=map.Project(r.Buildings[i]);
                if(OnField(p))Landmark(p,i);
            }
            for(int i=0;i<r.Sites.Length;i++)
            {
                if(r.Claimed[i])continue;
                var p=map.Project(r.Sites[i]);
                if(!OnField(p))continue;
                float x=p.x,y=p.y;
                Ring(p,106,36,gold);
                Shine(x,y-74,245,215,gold);
                var squad=r.Squads[i];
                for(int k=0;k<squad.Length;k++)
                {
                    int kind=squad[k];
                    Person(kind==0?5:kind==2?3:kind==3?2:kind,x+39*(k-(squad.Length-1)*.5f),y-12,72);
                }
                Sprite(hud,0,x,y-84,161,176);
                Sprite(hud,1,x+66,y-10,68,71,false,Sin(3*t)*8);
                if(i==0&&r.Rescued==0)
                {
                    float b=y-195+Sin(t*5)*5;
                    Line(new Vector2(x-16,b-14),new Vector2(x,b),9,gold);
                    Line(new Vector2(x+16,b-14),new Vector2(x,b),9,gold);
                }
            }
            var gate=map.Project(r.Castle);
            if(OnField(gate))
            {
                Sprite(boss,1,gate.x,gate.y-120,208,160);
                Plate(gate.x,gate.y-10,246,60);
                Text("Emberfang",gate.x,gate.y-10,35,gold);
            }
        }

        void DrawSoldier(Kingdom.Unit u)
        {
            var p=map.Project(u.Pos);
            if(!OnField(p))return;
            float x=p.x,y=p.y,s=Zoom/1.42f;
            if(!u.Active)
            {
                if(!u.Enemy&&!u.King){Box(x,y,34,34,navy,17);Text("+",x,y,32,scarlet);}
                return;
            }
            Shadow(x,y,62*s);
            if(u.King)
            {
                Ring(p,46*s,18*s,gold);
                Shine(x,y-22*s,86*s,98*s,gold);
                var mark=p+Vector2.down*83*s;
                Line(mark,mark+new Vector2(-10,-9)*s,6,gold);
                Line(mark,mark+new Vector2(10,-9)*s,6,gold);
            }
            int stride=(int)u.Gait%4;
            float hop=u.Moving?Abs(Sin(u.Gait*PI*.5f))*5:Sin(t*3+x*.012f);
            bool hit=u.Attack>0;
            int pose=Clamp((int)((.36f-u.Attack)*9),0,2);
            float h=(u.Enemy?u.Kind==2?72:u.Kind==1?42:54:u.Kind==0?71:64)*s;
            float cy=y-h/2-hop*s;
            if(u.Enemy||u.Kind==4)
            {
                int f=(u.Enemy?u.Kind*4:12)+(hit?2+Min(1,pose):u.Moving?stride%2:0);
                Sprite(foes,f,x,cy,h*(u.Kind==1?1.66f:1.12f),h,u.Enemy?u.Facing>0:u.Facing<0);
            }
            else if(u.Kind==0)Sprite(cast,hit?5+pose:u.Moving?stride:4,x,cy,h*(hit?1.12f:.92f),h,u.Facing<0);
            else Person(u.Kind==1?1:u.Kind==2?3:2,x,y-hop*s,h,u.Facing<0,u.Attack);
            if(u.Flash>0)Shine(x,cy,125*s,100*s,gold);
            if(u.Enemy||u.HP<u.MaxHP&&!u.King)
            {
                float bar=52*s*Clamp01(u.HP/u.MaxHP);
                Box(x,y-h-11,56*s,10,ink,4);
                Box(x-26*s+bar/2,y-h-11,bar,6,u.Enemy?scarlet:jade,3);
            }
        }

        void Danger()
        {
            var r=Realm;
            if(r.Warning<=0&&r.Fire<=0)return;
            Color fire=r.Fire>0?gold:scarlet;
            var p=map.Project(r.DangerPos);
            float radius=r.DangerRadius*Zoom,length=r.DangerLength*Zoom;
            if(r.Pattern==Kingdom.Strike.Cone||r.Pattern==Kingdom.Strike.Dive)
            {
                var old=GUI.matrix;
                Rotate(Atan2(r.DangerDir.y,r.DangerDir.x)*Rad2Deg,p);
                bool cone=r.Pattern==Kingdom.Strike.Cone;
                float half=cone?length*Tan(19*Deg2Rad):radius;
                for(int i=0;i<70;i++)
                {
                    float a=(i+.5f)/70;
                    Box(p.x+length*a,p.y,length/70,2*half*(cone?a:1),new Color(1,.14f,.025f,r.Fire>0?.7f:.32f));
                }
                foreach(int sign in new[]{-1,1})
                    Line(p+Vector2.up*(cone?0:sign*half),p+new Vector2(length,sign*half),6,fire);
                GUI.matrix=old;
                if(!cone){Blast(p,radius,fire);Blast(p+r.DangerDir*length,radius,fire);}
            }
            else if(r.Pattern==Kingdom.Strike.Storm)
                foreach(var target in r.Storm)Blast(map.Project(target),radius,fire);
            else Blast(p,Max(48,radius),fire);
        }

        void Blast(Vector2 p,float radius,Color c)
        {
            Box(p.x,p.y,2*radius,2*radius,new Color(1,.16f,.05f,.34f),radius);
            var prev=p+Vector2.right*radius;
            for(int i=1;i<=36;i++)
            {
                float a=i*PI/18;
                var v=p+new Vector2(Cos(a),Sin(a))*radius;
                Line(prev,v,5,c);prev=v;
            }
        }
    }
}
