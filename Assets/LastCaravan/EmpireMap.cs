using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    // In local coordinates each barrier runs north/south, with three passages.
    // The shader consumes the same centers, widths and openings as navigation.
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
        public Vector3 Bridges=>Bands[0].Lanes;
        public float Bridge(float y)=>Bands[0].Nearest(y);
        public Vector2 Local(Vector2 p)=>Horizontal?new Vector2(p.y,p.x):p;
        public EmpireMap(int level,bool legacy=false,bool originalLayout=false)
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
        public bool Walkable(Vector2 p)
        {
            if(p.x<64||p.x>Width-64||p.y<64||p.y>Height-64)return false;
            var q=Local(p);
            foreach(var b in Bands)
                if(Abs(q.x-b.Center)<b.HalfWidth&&Abs(q.y-b.Nearest(q.y))>b.Gap)return false;
            return true;
        }
        public bool CanBuild(Vector2 p,float radius)
        {
            if(!Walkable(p))return false;
            float x=Local(p).x;
            foreach(var b in Bands)if(Abs(x-b.Center)<b.HalfWidth+(Legacy?0:radius))return false;
            return true;
        }
        // Move a whole resource cluster together so snapping individual
        // deposits never puts a grove or its guard on a crossing.
        public Vector2 Inland(Vector2 p,float margin)
        {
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
            p=Local(new Vector2(Clamp(p.x,64,Width-64),Clamp(p.y,64,Height-64)));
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
