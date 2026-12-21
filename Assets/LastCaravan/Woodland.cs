using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly Rect[] wildlife={
            Cell(42,6,270,306),Cell(337,95,266,217),Cell(630,24,310,281),Cell(990,12,255,225),
            Cell(37,329,243,279),Cell(333,414,262,192),Cell(640,342,295,248),Cell(986,325,244,230),
            Cell(10,684,294,191),Cell(321,744,298,135),Cell(639,626,283,301),Cell(940,689,310,225),
            Cell(2,944,309,286),Cell(318,939,306,306),Cell(637,967,301,248),Cell(941,952,309,264)
        };
        enum Habitat { Pond, Deer, Rabbit, Rocks, Flowers }
        readonly List<(Vector2 pos,Habitat kind,int seed)> clearings=new(700);

        readonly Dictionary<Vector2,Empire.Node> catches=new();
        void SeedWoodland()
        {
            clearings.Clear();
            catches.Clear();
            var home=EmpireMap.Home;
            clearings.Add((home+new Vector2(-349,-169),Habitat.Pond,2));
            clearings.Add((home+new Vector2(-425,154),Habitat.Deer,7));
            clearings.Add((home+new Vector2(291,13),Habitat.Rabbit,4));
            var random=new System.Random(8421);
            // Try the edge of each wood first, then fill the larger gaps between groves.
            foreach(var n in EmpireRun.Nodes)
            {
                if(n.Kind!=Empire.Resource.Wood)continue;
                float a=random.Next(628)*.01f;
                Habitat habitat=(Habitat)random.Next(5);
                for(int j=0;j<4;j++,a+=PI*.5f)
                    if(AddClearing(n.Pos+new Vector2(Cos(a),Sin(a))*225,
                        habitat,random.Next(1000)))break;
            }
            for(int y=230;y<9900;y+=313)
            for(int x=220;x<15900;x+=343)
            {
                int roll=random.Next(18);
                Habitat kind=roll==0?Habitat.Pond:roll==1?Habitat.Deer:roll<4?Habitat.Rabbit:
                    roll<11?Habitat.Rocks:Habitat.Flowers;
                AddClearing(new Vector2(x+random.Next(-100,101),y+random.Next(-84,85)),kind,random.Next(1000));
            }
            // Append only after woodland placement so supplies never change the layout.
            foreach(var (pos,kind,seed) in clearings)
            {
                if(kind==Habitat.Pond)
                {
                    AddCatch(pos,Empire.Catch.Fish,180,seed*.71f);
                    catches[pos].pondWidth=175+seed%63;
                }
                if(kind!=Habitat.Deer&&kind!=Habitat.Rabbit)continue;
                var prey=kind==Habitat.Deer?Empire.Catch.Deer:Empire.Catch.Rabbit;
                AddCatch(pos,prey,kind==Habitat.Deer?35:18,seed*.71f);
                if(seed%3==1)AddCatch(pos+new Vector2(-29,39),prey,kind==Habitat.Deer?26:14,seed*.71f+.7f);
            }
        }

        // Deposits affect procedural clearings. Older maps must draw their saved
        // ponds and animals instead of looking them up at newly generated positions.
        void RestoreWildlife(Empire restored)
        {
            catches.Clear();
            clearings.RemoveAll(c=>c.kind==Habitat.Pond||c.kind==Habitat.Deer||c.kind==Habitat.Rabbit);
            foreach(var n in restored.Nodes)
            {
                if(n.Wildlife==Empire.Catch.None)continue;
                catches[n.Pos]=n;
                // The smaller animal is drawn with its parent clearing.
                if(catches.ContainsKey(n.Pos-new Vector2(-29,39)))continue;
                Habitat kind=n.Wildlife==Empire.Catch.Fish?Habitat.Pond:
                    n.Wildlife==Empire.Catch.Deer?Habitat.Deer:Habitat.Rabbit;
                clearings.Add((n.Pos,kind,RoundToInt(n.phase/.71f)));
            }
        }

        void AddCatch(Vector2 pos,Empire.Catch kind,int food,float phase)
        {
            var node=new Empire.Node{Kind=Empire.Resource.Food,Wildlife=kind,Remaining=food,Pos=pos,phase=phase};
            EmpireRun.Nodes.Add(node);
            catches.Add(pos,node);
        }

        bool OrderWildlife(Vector2 world)
        {
            Empire.Node best=null;
            float nearest=float.MaxValue;
            foreach(var n in catches.Values)
            {
                if((n.Pos-world).sqrMagnitude>160*160)continue;
                bool fish=n.Wildlife==Empire.Catch.Fish;
                if(!fish&&n.Remaining<=0)continue;
                var target=n.Location(EmpireRun.Time);
                var delta=world-target;
                if(fish)delta.y*=1.5f;
                else delta.y+=n.Wildlife==Empire.Catch.Deer?25:14;
                float radius=fish?n.pondWidth*.54f:Max(36,47/Zoom);
                if(delta.sqrMagnitude>=Min(nearest,radius*radius)||!field.Visible(target)||!EmpireRun.Available(n))continue;
                nearest=delta.sqrMagnitude;
                best=n;
            }
            if(best==null)return false;
            if(best.Remaining<=0){Notice("This pond is fished out");return true;}
            var worker=Labor??FreeWorker(best.Pos);
            if(worker==null){Notice("Select a worker or free one first");return true;}
            if(!EmpireRun.Gather(worker,best)){Notice(EmpireRun.Error);return true;}
            assigned=true;
            ClearOrder();
            Notice(best.Wildlife==Empire.Catch.Fish?"Fishing   •   "+best.Remaining+" food left":
                "Hunting "+best.Wildlife+"   •   "+best.Remaining+" food");
            return true;
        }

        void CatchEffect(Empire.Unit worker,Vector2 feet)
        {
            var source=worker.Source;
            var target=ScreenPoint(source.Location(EmpireRun.Time));
            if(source.Wildlife==Empire.Catch.Fish)
            {
                var hand=feet+new Vector2(worker.Facing*12,-21)*Zoom;
                var tip=hand+new Vector2(worker.Facing*24,-32+Sin(t*4)*3)*Zoom;
                var bob=Vector2.Lerp(feet,target,.78f)+Vector2.up*Sin(t*5)*2;
                field.Stroke(hand,tip,3*Zoom,new Color(.38f,.2f,.07f));
                field.Stroke(tip,bob,1.6f,cream);
                field.Quad(bob.x,bob.y,9,10,5,EmpireBatch.Tile,scarlet);
            }
            else if(worker.Attack>0)
            {
                var to=target-Vector2.up*16*Zoom;
                field.Stroke(feet-Vector2.up*22*Zoom,to,2.5f,gold);
            }
            float duration=source.Wildlife==Empire.Catch.Fish?3:source.Wildlife==Empire.Catch.Deer?2.5f:1.3f;
            Meter(feet.x,feet.y+10,46,Clamp01(worker.work/duration),gold);
        }

        bool AddClearing(Vector2 p,Habitat kind,int seed)
        {
            float road=7900-5800*Clamp01((p.x-2800)/10100)+Sin(p.x*.0013f)*178;
            if(p.x<170||p.x>15830||p.y<150||p.y>9850||Abs(p.x-8000)<410||
               Abs(p.y-road)<200||Abs(p.x-8000)<1240&&Abs(p.y-EmpireMap.Bridge(p.y))<290)return false;
            foreach(var n in EmpireRun.Nodes)if((n.Pos-p).sqrMagnitude<195*195)return false;
            foreach(var b in EmpireRun.Buildings)if((b.Pos-p).sqrMagnitude<300*300)return false;
            foreach(var other in clearings)
            {
                float spacing=kind==Habitat.Pond&&other.kind==Habitat.Pond?1050:214;
                if((other.pos-p).sqrMagnitude<spacing*spacing)return false;
            }
            clearings.Add((p,kind,seed));
            return true;
        }

        void Nature(int id,Vector2 p,float width,float height,bool flip=false)
        {
            var q=ScreenPoint(p);
            field.Quad(q.x,q.y,width*Zoom,height*Zoom,11,wildlife[id],Color.white,flip);
        }

        // Only visit the grid under the camera. Stable cell hashes keep scenery fixed when panning.
        void UnderGrowth()
        {
            Vector2 origin=map.Origin;
            int endX=CeilToInt((origin.x+map.View.width/Zoom)/146)+1;
            int endY=CeilToInt((origin.y+map.View.height/Zoom)/132)+1;
            for(int y=Max(0,FloorToInt(origin.y/132)-1);y<endY;y++)
            for(int x=Max(0,FloorToInt(origin.x/146)-1);x<endX;x++)
            {
                uint seed=unchecked((uint)(x*73856093 ^ y*19349663)*2654435761u);
                var p=new Vector2(x*146+22+(seed>>9)%105,y*132+16+(seed>>17)%98);
                float bank=Abs(p.x-8000);
                if(bank<218||p.x>15985||p.y>9985)continue;
                if(bank<360)
                {
                    if(Abs(p.y-EmpireMap.Bridge(p.y))<164)continue;
                    p.x=8000+Sign(p.x-8000)*(217+seed%32);
                    Nature(10,p,38,40);
                    Nature(14,p+new Vector2(Sign(p.x-8000)*40,12),56,35);
                    Nature(10,p+new Vector2(6,22),24,30,true);
                    continue;
                }
                float road=7900-5800*Clamp01((p.x-2800)/10100)+Sin(p.x*.0013f)*178;
                if(Abs(p.y-road)<86||bank<1130&&Abs(p.y-EmpireMap.Bridge(p.y))<90)continue;
                int variant=(int)((seed>>24)%9);
                var q=ScreenPoint(p);
                field.Quad(q.x,q.y,129*Zoom,65*Zoom,4,EmpireBatch.Tile,new Color32(53,112,34,76));
                if(variant<2)
                {
                    Prop(15,q,46*Zoom,Color.white,true);
                    Nature(11,p+new Vector2(31,8),23,15);
                }
                else if(variant==2)Nature(14,p,40,27);
                else
                {
                    Nature(11,p,variant==3?30:16,variant==3?20:11);
                    Nature(11,p+new Vector2(-20,10),11,8);
                }
            }
        }

        void DrawWoodland()
        {
            UnderGrowth();
            foreach(var (p,kind,seed) in clearings)
            {
                if(!InView(ScreenPoint(p)))continue;
                // Construction takes priority over scenery, including new farms.
                bool occupied=false;
                foreach(var b in EmpireRun.Buildings)
                    if((b.Pos-p).sqrMagnitude<200*200){occupied=true;break;}
                if(occupied&&kind!=Habitat.Deer&&kind!=Habitat.Rabbit)continue;
                float phase=EmpireRun.Time+seed*.71f;
                int side=seed%2==0?1:-1;
                if(kind==Habitat.Pond)
                {
                    float size=catches[p].pondWidth;
                    Nature(12+seed%2,p,size,size*.68f,seed%3==0);
                    Nature(10,p+new Vector2(-side*size*.39f,-size*.18f),38,44);
                    Nature(11,p+new Vector2(side*size*.38f,size*.21f),44,31);
                    if(!field.Visible(p)||catches[p].Remaining<=0)continue;
                    float a=phase*.69f;
                    var duck=p+new Vector2(Sin(a)*size*.16f,Cos(a)*size*.052f-4);
                    var wake=ScreenPoint(duck+Vector2.up*7);
                    float ripple=Repeat(phase,1.6f);
                    field.Quad(wake.x,wake.y,(26+ripple*13)*Zoom,(7+ripple*4)*Zoom,6,
                        EmpireBatch.Tile,new Color(1,1,1,.55f-.32f*ripple));
                    Motion(DuckSwim,(int)(Repeat(phase,3.2f)*2.5f),ScreenPoint(duck+Vector2.up*9),36*Zoom,Cos(a)<0,Color.white);
                }
                else if(kind==Habitat.Rocks||kind==Habitat.Flowers)
                {
                    float w=kind==Habitat.Flowers?38+seed%24:58+seed%39;
                    Nature(kind==Habitat.Flowers?11:14+seed%2,p,w,w*.76f,side<0);
                    Nature(11,p+new Vector2(w*side*.64f,w*.28f),30,21);
                    Nature(15,p+new Vector2(-side*65,33),40,32,true);
                    if(seed%3!=0)Prop(15,ScreenPoint(p+new Vector2(37,-36)),58*Zoom,Color.white,true);
                }
                else
                {
                    if(!occupied)Nature(11,p+new Vector2(-79,14),42,29);
                    if(!occupied)Nature(15,p+new Vector2(78*side,-46),54,42,side<0);
                    bool deer=kind==Habitat.Deer;
                    Grazer(p,phase,deer,1);
                    if(seed%3==1&&catches.ContainsKey(p+new Vector2(-29,39)))
                        Grazer(p+new Vector2(-29,39),phase+.7f,deer,.74f);
                }
            }
        }

        void Grazer(Vector2 p,float phase,bool deer,float scale)
        {
            var animal=catches[p];
            if(animal.Remaining<=0||!EmpireRun.Available(animal))return;
            p=animal.Location(EmpireRun.Time);
            if(!field.Visible(p))return;
            // Use the same eased distance as Node.Location for three bounds.
            float cycle=Repeat(phase,10);
            float elapsed=Repeat(cycle,5);
            float step=SmoothStep(0,1,elapsed/1.35f);
            bool running=elapsed<1.35f;
            float stride=Repeat(step*3,1);
            float hop=running?Sin(stride*PI)*(deer?7:10):0;
            int clip=running?(deer?DeerRun:RabbitRun):(deer?DeerIdle:RabbitIdle);
            int frame=running?(int)(stride*8):(int)((elapsed-1.35f)*8/3.65f);
            float size=(deer?62:33)*scale*Zoom;
            var q=ScreenPoint(p);
            field.Quad(q.x,q.y,size*.86f,12*Zoom,4,EmpireBatch.Tile,shadowInk);
            Motion(clip,Min(frame,7),q-Vector2.up*(hop*Zoom),size,cycle>=5,Color.white);
        }
    }
}
