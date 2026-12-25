using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    // Old campaigns retain their original barrier geometry and route selection.
    public sealed class EmpireMap
    {
        public const int Width=16000, Height=10000;
        public const float West=7800, East=8200, Deck=124;
        public static readonly Vector2 Home=new(2200,7700), Rival=new(13800,2300);
        // Original coordinates are also the signature of pre-layout saves.
        public readonly Vector2 Start, First, Second, Final;
        readonly Vector2 facing;
        public Vector2 SettlementOffset(float x,float y)=>
            new(x*facing.x-y*facing.y,x*facing.y+y*facing.x);
        public readonly bool Legacy, Horizontal;
        public readonly struct Barrier
        {
            public readonly float Center, HalfWidth, Gap;
            public readonly Vector3 Lanes;
            public float Low=>Center-HalfWidth;
            public float High=>Center+HalfWidth;
            public Barrier(float center,float half,float gap,float a,float b,float c)
            {
                Center=center;HalfWidth=half;Gap=gap;Lanes=new Vector3(a,b,c);
            }
            public float Nearest(float y)=>y<(Lanes.x+Lanes.y)*.5f?Lanes.x:y<(Lanes.y+Lanes.z)*.5f?Lanes.y:Lanes.z;
        }
        public readonly Barrier[] Bands;
        public float Bridge(float y)=>Shaped?throw new System.InvalidOperationException("Use Crossings on shaped maps"):Bands[0].Nearest(y);
        public Vector2 Local(Vector2 p)=>Horizontal?new Vector2(p.y,p.x):p;
        public EmpireMap(int level,bool legacy=false,bool originalLayout=false,bool regional=false)
        {
            Legacy=legacy;
            Horizontal=!legacy&&level==3;
            // Home, three successive rivals, and the orientation of the home village.
            (Start,First,Second,Final,facing)=(legacy||originalLayout?0:level) switch
            {
                1=>(new Vector2(2450,2750),new Vector2(13400,7600),new Vector2(8000,1800),new Vector2(13750,1950),Vector2.left),
                2=>(new Vector2(13900,4050),new Vector2(1850,7750),new Vector2(2450,2200),new Vector2(7750,5150),new Vector2(.8f,-.6f)),
                3=>(new Vector2(10700,1800),new Vector2(2600,7100),new Vector2(13150,8100),new Vector2(8000,6800),new Vector2(-.8f,.6f)),
                4=>(new Vector2(2250,5250),new Vector2(13750,4750),new Vector2(9550,7900),new Vector2(14100,1900),new Vector2(.8f,.6f)),
                _=>(Home,Rival,new Vector2(13800,7700),new Vector2(3300,2000),Vector2.right)
            };
            if(!legacy&&!regional&&!originalLayout)
            {
                Bands=System.Array.Empty<Barrier>();
                passes=Passages(level);
                Crossings=System.Array.ConvertAll(passes,v=>v.center);
                ground=new float[Cols*Rows];
                open=new bool[Cols*Rows];
                Surface=new Color32[Cols*Rows];
                Rasterize(level,passes);
                routes=new EmpireRoutes(open,Cols,Rows,Cell);
                return;
            }
            Vector3 old=level switch
            {
                0=>new(2050,5000,7950),1=>new(1100,3650,7300),2=>new(2850,6300,8900),
                3=>new(3650,5000,6350),4=>new(950,5650,9050),
                _=>throw new System.ArgumentOutOfRangeException(nameof(level))
            };
            Bands=legacy?new[]{new Barrier(8000,200,Deck,old.x,old.y,old.z)}:level switch
            {
                // Wide, evenly spaced beginner crossings.
                0=>new Barrier[]{new(8000,270,215,2050,5000,7950)},
                // Staggered sandstone ridges and broad caravan trails.
                1=>new Barrier[]{new(5700,350,480,1200,4450,7650),new(10400,420,520,2050,5400,8950)},
                // Two channels enclose a long wetland island.
                2=>new Barrier[]{new(6550,250,175,2300,5250,8460),new(9390,230,175,1700,4730,7710)},
                // East/west mountain range with three snow passes.
                3=>new Barrier[]{new(4950,695,420,3040,7980,13000)},
                // Three lava fissures with staggered basalt causeways.
                _=>new Barrier[]{new(4990,165,235,1340,5100,8200),new(8080,215,260,2140,4500,7520),new(11080,160,225,1550,5240,8880)}
            };
        }
        // Each texel describes 50 world units. The CPU and both views consume the
        // same signed distances. Positive ground is dry, positive passage is open.
        internal const int Cell=50,Cols=Width/Cell,Rows=Height/Cell;
        internal readonly Color32[] Surface;
        public readonly Vector2[] Crossings;
        public bool Shaped=>Surface!=null;
        readonly bool[] open;
        readonly float[] ground;
        readonly EmpireRoutes routes;
        readonly struct Passage
        {
            public readonly Vector2 center;
            public readonly float length,width;
            public readonly bool vertical,ford;
            public Passage(float x,float y,float halfLength,float halfWidth,bool vertical=false,bool ford=false)
            {
                center=new Vector2(x,y);
                length=halfLength;width=halfWidth;
                this.vertical=vertical;this.ford=ford;
            }
        }
        readonly Passage[] passes;
        internal Vector2 CrossingOffset(int index)
        {
            var pass=passes[index];
            return pass.vertical?new Vector2(430,pass.length):new Vector2(pass.length,430);
        }
        static Passage[] Passages(int level)=>level switch
        {
            0=>new Passage[]{new(River(1800),1800,1100,240),new(River(4950),4950,1000,275),
                new(River(8350),8350,1050,225)},
            // Open trails through the narrow spaces between mesas.
            1=>new Passage[]{new(5300,4100,1000,280),new(10000,6450,1150,280),new(7650,5750,850,260,true)},
            2=>new Passage[]{new(WestChannel(1450),1450,1050,200),new(WestChannel(5200),5200,1000,290,false,true),
                new(WestChannel(8450),8450,1100,185),new(EastChannel(2050),2050,1150,290,false,true),
                new(EastChannel(4500),4500,1100,200),new(EastChannel(8750),8750,1100,265,false,true),
                new(7150,UpperCreek(7150),850,190,true),new(8900,LowerCreek(8900),900,200,true),
                new(9300,NorthCreek(9300),530,245,true,true)},
            3=>new Passage[]{new(3800,Range(3800),1550,230,true),new(11800,Range(11800),1550,270,true)},
            4=>new Passage[]{new(5300,2600,1000,195),new(4800,6850,1050,210),
                new(7900,1450,1150,175),new(7400,8150,1200,210),
                new(11400,3350,1150,205),new(11550,7100,1100,195),
                new(6300,4450,1050,185,true),new(9950,5500,1100,180,true)},
            _=>throw new System.ArgumentOutOfRangeException(nameof(level))
        };
        static float River(float y)=>7900+1230*Sin(y*.00105f)+360*Sin(y*.0021f);
        static float WestChannel(float y)=>5100+600*Sin(y*.00124f);
        static float EastChannel(float y)=>10800+680*Sin(y*.00142f+.5f);
        static float NorthCreek(float x)=>620+155*Sin(x*.00175f);
        static float UpperCreek(float x)=>3120+260*Sin(x*.00165f);
        static float LowerCreek(float x)=>6910+310*Sin(x*.00142f);
        static float Range(float x)=>4700+370*Sin(x*.00112f)+160*Sin(x*.003f);
        // Rounded segments join without cracks at bends and forks.
        static float Ridge(Vector2 p,float x,float y,float endX,float endY,float radius)
        {
            var v=new Vector2(endX-x,endY-y);
            var q=p-new Vector2(x,y);
            return (q-v*Clamp01(Vector2.Dot(q,v)/v.sqrMagnitude)).magnitude-radius;
        }
        static float Land(int level,Vector2 p,out bool ice)
        {
            ice=false;
            float x=p.x,y=p.y;
            switch(level)
            {
                case 0:return Abs(x-River(y))-300-55*Sin(y*.003f);
                case 1:
                    float cliff=Ridge(p,4300,800,5500,3200,550);
                    cliff=Min(cliff,Ridge(p,4900,5050,3850,7600,590));
                    cliff=Min(cliff,Ridge(p,6250,7050,7000,9300,510));
                    cliff=Min(cliff,Ridge(p,6900,3650,9100,4700,570));
                    cliff=Min(cliff,Ridge(p,11200,1250,10350,5450,565));
                    cliff=Min(cliff,Ridge(p,9300,7400,11500,8900,550));
                    cliff=Min(cliff,Ridge(p,13400,4250,14300,5000,430));
                    return cliff+35*Sin(x*.007f)*Sin(y*.005f);
                case 2:
                    float west=WestChannel(y),east=EastChannel(y);
                    float bank=Min(Abs(x-west)-390,Abs(x-east)-440);
                    if(x>=west&&x<=east)
                    {
                        bank=Min(bank,Abs(y-NorthCreek(x))-150);
                        bank=Min(bank,Min(Abs(y-UpperCreek(x))-270,Abs(y-LowerCreek(x))-320));
                    }
                    return bank+35*Sin((x+y)*.004f);
                case 3:
                    float mountains=Abs(y-Range(x))-715-120*Sin(x*.004f);
                    float lake=Ridge(p,5450,1680,7390,2350,920)+75*Sin((x-y)*.004f);
                    ice=lake<mountains;
                    return Min(lake,mountains);
                default:
                    float crater=(p-new Vector2(8100,5000)).magnitude-1210+85*Sin(x*.005f)*Sin(y*.004f);
                    float lava=Min(crater,Ridge(p,8100,5000,5300,4200,200));
                    lava=Min(lava,Ridge(p,5300,4200,5200,-200,220));
                    lava=Min(lava,Ridge(p,5300,4200,4250,10200,230));
                    lava=Min(lava,Ridge(p,8100,5000,7800,-200,165));
                    lava=Min(lava,Ridge(p,8100,5000,7000,10200,205));
                    lava=Min(lava,Ridge(p,8100,5000,11400,5800,220));
                    lava=Min(lava,Ridge(p,11400,5800,11400,-200,175));
                    lava=Min(lava,Ridge(p,11400,5800,11900,10200,210));
                    return lava+48*Sin(x*.005f+y*.004f);
            }
        }
        static byte Encode(float distance)=>(byte)Clamp(RoundToInt(128+distance*.25f),0,255);
        static Vector2 Center(int i)=>new((i%Cols+.5f)*Cell,(i/Cols+.5f)*Cell);
        static int Index(Vector2 p)=>(int)p.x/Cell+(int)p.y/Cell*Cols;
        void Rasterize(int level,Passage[] passes)
        {
            for(int i=0;i<open.Length;i++)
            {
                var p=Center(i);
                float land=Land(level,p,out bool ice);
                float gap=-10000;
                Passage closest=default;
                foreach(var pass in passes)
                {
                    var offset=p-pass.center;
                    float inside=Min(pass.length-Abs(pass.vertical?offset.y:offset.x),
                        pass.width-Abs(pass.vertical?offset.x:offset.y));
                    if(inside<=gap)continue;
                    gap=inside;closest=pass;
                }
                ground[i]=land;
                open[i]=p.x>=64&&p.x<=Width-64&&p.y>=64&&p.y<=Height-64&&(land>=0||gap>=0);
                Surface[i]=new Color32(Encode(land),Encode(gap),ice?(byte)255:closest.ford?(byte)128:(byte)0,
                    closest.vertical?(byte)255:(byte)0);
            }
        }
        // Search outward in rings only for invalid destinations or deposits.
        Vector2 NearestLand(Vector2 p,float margin)
        {
            int cx=(int)p.x/Cell,cy=(int)p.y/Cell;
            Vector2 result=p;
            float best=float.MaxValue;
            for(int r=0;r<Cols&&r*Cell<best+Cell;r++)
            for(int y=Max(1,cy-r);y<=Min(Rows-2,cy+r);y++)
            for(int x=Max(1,cx-r);x<=Min(Cols-2,cx+r);x++)
            {
                if(Abs(cx-x)!=r&&Abs(cy-y)!=r)continue;
                int i=y*Cols+x;
                if(margin==0?!open[i]:ground[i]<margin)continue;
                var candidate=Center(i);
                float distance=Vector2.Distance(p,candidate);
                if(distance<best){result=candidate;best=distance;}
            }
            return result;
        }
        public bool Walkable(Vector2 p)
        {
            if(p.x<64||p.x>Width-64||p.y<64||p.y>Height-64)return false;
            if(Shaped)return open[Index(p)];
            var q=Local(p);
            foreach(var b in Bands)
                if(Abs(q.x-b.Center)<b.HalfWidth&&Abs(q.y-b.Nearest(q.y))>b.Gap)return false;
            return true;
        }
        public bool CanBuild(Vector2 p,float radius)
        {
            if(!Walkable(p))return false;
            if(Shaped)return ground[Index(p)]>=radius+50;
            float x=Local(p).x;
            foreach(var b in Bands)if(Abs(x-b.Center)<b.HalfWidth+(Legacy?0:radius))return false;
            return true;
        }
        // Move a whole resource cluster together so snapping individual
        // deposits never puts a grove or its guard on a crossing.
        public Vector2 Inland(Vector2 p,float margin)
        {
            if(Shaped)
            {
                p=new Vector2(Clamp(p.x,margin,Width-margin),Clamp(p.y,margin,Height-margin));
                return ground[Index(p)]>=margin+50?p:NearestLand(p,margin+50);
            }
            if(Legacy)return p;
            var q=Local(p);
            foreach(var b in Bands)
                if(Abs(q.x-b.Center)<b.HalfWidth+margin)
                    q.x=q.x<b.Center?b.Low-margin:b.High+margin;
            return Local(q);
        }
        public bool ClearOfCrossings(Vector2 p,float margin,float approach,float laneWidth)
        {
            if(!Walkable(p))return false;
            if(Shaped)
            {
                if(ground[Index(p)]<margin+50)return false;
                foreach(var c in Crossings)
                    if((p-c).sqrMagnitude<approach*approach)return false;
                return true;
            }
            var q=Local(p);
            foreach(var b in Bands)
            {
                float distance=Abs(q.x-b.Center)-b.HalfWidth;
                if(distance<margin||distance<approach&&Abs(q.y-b.Nearest(q.y))<laneWidth)return false;
            }
            return true;
        }
        public Vector2 Snap(Vector2 p)
        {
            p=new Vector2(Clamp(p.x,64,Width-64),Clamp(p.y,64,Height-64));
            if(Shaped)return Walkable(p)?p:NearestLand(p,0);
            p=Local(p);
            foreach(var b in Bands)
            {
                if(Abs(p.x-b.Center)>=b.HalfWidth)continue;
                float lane=b.Nearest(p.y);
                if(Abs(p.y-lane)<b.Gap+70)p.y=lane+Clamp(p.y-lane,-b.Gap,b.Gap);
                else p.x=p.x<b.Center?b.Low:b.High;
            }
            return Local(p);
        }

        // Work back from the destination, keeping only three remaining costs.
        // No heap allocations, searches over tiles or per-unit route storage.
        float BestLane(Vector2 from,Vector2 goal,int first,int direction)
        {
            int last=first;
            while(last+direction>=0&&last+direction<Bands.Length)
            {
                var next=Bands[last+direction];
                if(direction>0?goal.x<=next.Low:goal.x>=next.High)break;
                last+=direction;
            }
            Vector3 costs=default;
            for(int k=last;;k-=direction)
            {
                var b=Bands[k];
                Vector3 current=default;
                for(int j=0;j<3;j++)
                {
                    var exit=new Vector2(b.Center+direction*b.HalfWidth,b.Lanes[j]);
                    if(k==last)
                    {
                        bool inside=Abs(goal.x-b.Center)<b.HalfWidth;
                        current[j]=inside&&b.Nearest(goal.y)!=exit.y?float.PositiveInfinity:Vector2.Distance(exit,goal);
                        continue;
                    }
                    var next=Bands[k+direction];
                    float best=float.PositiveInfinity;
                    for(int i=0;i<3;i++)
                        best=Min(best,costs[i]+Vector2.Distance(exit,new Vector2(next.Center-direction*next.HalfWidth,next.Lanes[i])));
                    current[j]=best;
                }
                costs=current;
                if(k==first)break;
            }
            var entry=Bands[first];
            float score=float.PositiveInfinity,lane=entry.Lanes.x;
            for(int j=0;j<3;j++)
            {
                float y=entry.Lanes[j];
                float d=costs[j]+Vector2.Distance(from,new Vector2(entry.Center-direction*entry.HalfWidth,y));
                if(d<score){score=d;lane=y;}
            }
            return lane;
        }

        public Vector2 Step(Vector2 from,Vector2 goal)
        {
            if(Shaped)return routes.Step(from,Snap(goal));
            if(Legacy)return LegacyStep(from,goal);
            from=Local(from);
            goal=Local(Snap(goal));
            int dir=goal.x>=from.x?1:-1;
            for(int i=dir>0?0:Bands.Length-1;i>=0&&i<Bands.Length;i+=dir)
            {
                var b=Bands[i];
                if(dir>0?from.x>=b.High||goal.x<=b.Low:from.x<=b.Low||goal.x>=b.High)continue;
                bool inside=Abs(from.x-b.Center)<b.HalfWidth;
                bool endsInside=Abs(goal.x-b.Center)<b.HalfWidth;
                float lane=inside?b.Nearest(from.y):BestLane(from,goal,i,dir);
                float edge=b.Center-dir*b.HalfWidth;
                if(!inside&&(from.x!=edge||Abs(from.y-lane)>b.Gap-1))
                    return Local(new Vector2(edge,lane));
                if(endsInside&&b.Nearest(goal.y)==lane)return Local(goal);
                return Local(new Vector2(b.Center+dir*b.HalfWidth,lane));
            }
            return Local(goal);
        }
        Vector2 LegacyStep(Vector2 from,Vector2 goal)
        {
            goal=Snap(goal);
            if(from.x<=West&&goal.x<=West||from.x>=East&&goal.x>=East)return goal;
            bool onDeck=from.x>West&&from.x<East;
            bool toDeck=goal.x>West&&goal.x<East;
            bool east=goal.x>from.x;
            float y=onDeck?Bridge(from.y):toDeck?Bridge(goal.y):Bridge((from.y+goal.y)*.5f);
            bool same=toDeck&&Bridge(goal.y)==y;
            if(onDeck&&toDeck&&!same)east=false;
            float lane=y+Clamp((goal.y-y)*.1f,-85,85);
            if(!onDeck)
            {
                float edge=east?West:East;
                if(Abs(from.x-edge)>.5f||Abs(from.y-y)>Deck-1)return new Vector2(edge,lane);
            }
            if(same)return goal;
            return new Vector2(east?East:West,lane);
        }
    }
}
