using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public sealed class TerrainGrid
    {
        public static readonly Vector2[] Forest = {
            new(565,313),new(656,294),new(757,320),new(1008,320),new(1104,385),new(1210,470)
        };
        // Authored in overland.png coordinates, independently of world scale.
        public static readonly Vector2[] South={
            new(380,601),new(366,642),new(414,706),new(480,755),new(608,755),
            new(690,776),new(922,776),new(1056,745),new(1150,680),
            new(1210,605),new(1210,470)
        };
        public static readonly Vector2[] Ruins={
            new(350,326),new(284,301),new(218,230)
        };
        public static readonly Vector2[] Farm={
            new(1150,680),new(1250,674),new(1330,568),new(1331,442)
        };
        public static readonly Vector2[] Ridge={
            new(1104,385),new(1170,269),new(1240,321),new(1331,442)
        };
        static readonly Vector2[] route={
            new(145,525),new(199,526),new(236,510),new(262,478),new(281,409),
            new(307,366),new(348,326),new(402,295),new(465,278),new(511,284),
            new(559,306),new(603,353),new(643,414),new(681,493),new(713,543),
            new(752,583),new(803,604),new(885,590),new(968,617),new(1017,612),
            new(1064,590),new(1113,554),new(1167,501),new(1210,470),new(1264,452),
            new(1331,442),new(1385,424),new(1448,383),new(1495,316)};
        static readonly float[] dist=new float[route.Length];
        static TerrainGrid()
        {
            for(int i=1;i<route.Length;i++)dist[i]=dist[i-1]+Vector2.Distance(route[i-1],route[i]);
        }
        public static Vector2 Road(float fraction)
        {
            float d=Clamp01(fraction)*dist[^1];
            int i=1;
            while(i<dist.Length-1 && dist[i]<d)i++;
            return Vector2.Lerp(route[i-1],route[i],InverseLerp(dist[i-1],dist[i],d));
        }

        // Overlay a walkability layer on the existing illustrated terrain.
        const int W=140,H=79,N=W*H;
        public float Scale {get;}
        float Size=>12*Scale;
        readonly bool[] open=new bool[N];
        readonly int[] parent=new int[N],queue=new int[N];
        static readonly int[] offsets={1,-1,W,-W};
        Vector2 Center(int i)=>new Vector2(i%W+.5f,i/W+.5f)*Size;
        int Cell(Vector2 p)=>Clamp(FloorToInt(p.y/Size),0,H-1)*W+Clamp(FloorToInt(p.x/Size),0,W-1);
        static readonly Vector4[] solids={
            // center and radii of buildings, tree stands and rock outcrops
            new(119,486,124,111),new(237,109,182,111),new(78,264,88,133),
            new(641,133,161,94),new(413,441,46,45),new(561,542,38,45),
            new(744,326,88,126),new(299,812,124,70),new(506,772,77,55),
            new(1356,723,105,73),new(1503,217,176,140),new(1160,146,164,83),
            new(1338,333,68,63),new(1585,498,70,84),new(1160,844,88,40),
            new(383,423,63,60),new(527,356,53,49),new(577,409,52,67),
            new(477,620,57,57),new(264,640,50,56),new(328,509,53,49),
            new(1190,584,53,56),new(1010,675,52,50),new(39,713,82,100),new(1011,117,73,60),new(732,488,39,50)
        };
        static readonly Vector2[] river={new(916,0),new(969,152),new(865,368),
            new(870,470),new(885,595),new(870,687),new(756,790),new(710,940)};
        // Inner meadow boundaries in overland.png, allowing room for a wagon.
        // The road is checked first so the narrow village exit and bridge stay open.
        static readonly Vector2[] west={
            new(114,402),new(198,342),new(292,292),new(424,231),new(506,222),
            new(598,263),new(655,364),new(690,467),new(750,567),new(711,578),
            new(635,481),new(586,490),new(523,565),new(550,664),new(632,718),
            new(564,822),new(380,763),new(218,709),new(122,732),new(122,648),
            new(217,606),new(299,616),new(322,549),new(270,503),new(166,474)
        };
        static readonly Vector2[] east={
            new(960,605),new(1030,472),new(1079,359),new(1221,279),
            new(1262,372),new(1395,411),new(1454,377),new(1393,490),
            new(1262,589),new(1130,702),new(1073,760),new(998,693)
        };
        static bool Inside(Vector2[] edge,Vector2 p)
        {
            bool inside=false;
            var a=edge[edge.Length-1];
            foreach(var b in edge)
            {
                if((a.y>p.y)!=(b.y>p.y) && p.x<a.x+(p.y-a.y)*(b.x-a.x)/(b.y-a.y))
                    inside=!inside;
                a=b;
            }
            return inside;
        }
        static bool Corridor(Vector2 p,Vector2[] line,float radius)
        {
            for(int k=1;k<line.Length;k++)
            {
                Vector2 v=line[k]-line[k-1],a=p-line[k-1];
                if((a-v*Clamp01(Vector2.Dot(a,v)/v.sqrMagnitude)).sqrMagnitude<radius*radius)return true;
            }
            return false;
        }
        static bool Land(Vector2 p,bool forest)
        {
            if(p.x<55||p.x>1615||p.y<105||p.y>850)return false;
            if(Corridor(p,route,26))return true;
            if(forest && (Corridor(p,Forest,21)||Corridor(p,South,24)||
                Corridor(p,Ruins,21)||Corridor(p,Farm,21)||Corridor(p,Ridge,21)))return true;
            if(!Inside(west,p)&&!Inside(east,p))return false;
            int i=1;
            while(p.y>river[i].y)i++;
            float x=Lerp(river[i-1].x,river[i].x,InverseLerp(river[i-1].y,river[i].y,p.y));
            if(Abs(p.x-x)<90)return false;
            foreach(var b in solids)
            {
                float dx=(p.x-b.x)/b.z,dy=(p.y-b.y)/b.w;
                if(dx*dx+dy*dy<1)return false;
            }
            return true;
        }
        public TerrainGrid(bool forest=false,float worldScale=2)
        {
            Scale=forest?worldScale:1;
            for(int i=0;i<N;i++)open[i]=Land(Center(i)/Scale,forest);
            Flood(Cell(route[0]*Scale));
            for(int i=0;i<N;i++)open[i]=parent[i]>=0;
        }
        public bool Walkable(Vector2 p)=>open[Cell(p)];
        public Vector2 Snap(Vector2 p)
        {
            if(open[Cell(p)])return p;
            float best=float.MaxValue;
            int closest=0;
            for(int i=0;i<N;i++)if(open[i])
            {
                float d=(Center(i)-p).sqrMagnitude;
                if(d<best){best=d;closest=i;}
            }
            return Center(closest);
        }

        // Traverse every grid boundary crossed, including corners.
        public bool Clear(Vector2 a,Vector2 b)
        {
            int i=Cell(a),end=Cell(b);
            if(!open[i]||!open[end])return false;
            int sx=b.x>a.x?1:-1,sy=b.y>a.y?W:-W;
            float dx=Abs(b.x-a.x),dy=Abs(b.y-a.y);
            float tx=(Size*.5f+(Center(i).x-a.x)*sx)*dy;
            float ty=(Size*.5f+(Center(i).y-a.y)*(sy/W))*dx;
            while(i!=end)
            {
                if(tx==ty && i/W!=end/W && i%W!=end%W && !open[i+sx])return false;
                if(i/W==end/W || (i%W!=end%W && tx<ty)){i+=sx;tx+=Size*dy;}
                else {i+=sy;ty+=Size*dx;}
                if(!open[i])return false;
            }
            return true;
        }
        int last=-1;
        void Flood(int target)
        {
            if(last==target)return;
            last=target;
            System.Array.Fill(parent,-1);
            parent[target]=target;
            queue[0]=target;
            int count=1;
            for(int i=0;i<count;i++)
            foreach(int offset in offsets)
            {
                int k=queue[i]+offset;
                if(!open[k]||parent[k]>=0)continue;
                parent[k]=queue[i];
                queue[count++]=k;
            }
        }
        public Vector2 Step(Vector2 from,Vector2 to)
        {
            if(!open[Cell(from)])return Snap(from);
            to=Snap(to);
            if(Clear(from,to))return to;
            int target=Cell(to),i=Cell(from);
            Flood(target);
            Vector2 next=Center(i);
            while(i!=target)
            {
                i=parent[i];
                if(!Clear(from,Center(i)))break;
                next=Center(i);
            }
            return next;
        }
        public List<Vector2> Path(Vector2 from,Vector2 to)
        {
            from=Snap(from);to=Snap(to);
            var points=new List<Vector2>{from};
            while(from!=to && points.Count<N)
            {
                var next=Step(from,to);
                if(next==from)break;
                points.Add(next);
                from=next;
            }
            return points;
        }
    }
}
