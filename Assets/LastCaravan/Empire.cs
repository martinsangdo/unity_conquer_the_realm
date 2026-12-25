using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public sealed partial class Empire
    {
        public enum Role { King, Worker, Knight, Archer, Elite, Mage, Healer, Beast, Scout, Ranger }
        public enum Site { Hall, House, Farm, Mill, Mine, Barracks, Range, Tower, Smith, Castle, Academy, Market, Monument }
        public enum Resource { Wood, Food, Gold }
        public enum Job { Idle, Move, Gather, Deliver, Build, Attack, Hunt }

        public class Entity
        {
            public Vector2 Pos;
            public float HP, MaxHP, Flash;
            public bool Active => HP>0;
            public bool Enemy;
            internal Entity next;
        }
        public sealed class Unit : Entity
        {
            public Role Kind;
            public Job Task;
            public bool Moving;
            public bool FemaleWorker {get;internal set;}
            public float Facing=1, Attack, Gait;
            // Render history is local to the last simulated step, never saved.
            internal Vector2? previousPos;
            internal float previousGait;
            internal float detourSide,detourUntil;
            public Vector2 Destination;
            public Entity Target;
            public Node Source;
            public Resource Cargo;
            internal bool carryingFruit;
            public bool ShowsPickaxe=>!Enemy && Kind==Role.Worker && Task==Job.Gather && Source?.Kind==Resource.Gold;
            public bool ShowsHammer=>!Enemy && Kind==Role.Worker && Task==Job.Build;
            public bool ShowsFruitBasket=>!Enemy && Kind==Role.Worker &&
                (Task==Job.Gather && Source?.Fruit==true || Task==Job.Deliver && Load>0 && carryingFruit);
            public int Load;
            internal Vector2 waypoint, home;
            internal float reroute,reload,work;
            // While idle the saved task timer holds the next assignment time.
            // Order clears it before the next job starts accumulating work.
            internal float IdleUntil {get=>work;set=>work=value;}
            internal bool raider;
            public bool Fleeing {get;internal set;}
            public bool Sheltered {get;internal set;}
            internal Building refuge;
            internal float safeAt,searchAt;
            internal Vector2 dangerOrigin;
        }
        public sealed class Building : Entity
        {
            public Site Kind;
            public bool Complete => Progress>=1;
            public bool Capital, Connected, Prosperous;
            public float Progress, TrainProgress;
            public Role? Training;
            public Building Parent;
            public int Occupants {get;internal set;}
            internal float reload;
            internal Node crop;
        }
        public enum Catch { None, Deer, Rabbit, Fish }
        public sealed class Node
        {
            public Vector2 Pos;
            public Resource Kind;
            public int Remaining;
            internal Node next;
            internal Building farm;
            internal bool isMeat;
            internal bool Fruit=>Kind==Resource.Food && Wildlife==Catch.None && !isMeat;
            public Catch Wildlife;
            internal float phase, pondWidth;
            public Vector2 Location(float time)
            {
                if(Wildlife==Catch.None||Wildlife==Catch.Fish)return Pos;
                float cycle=Repeat(time+phase,10);
                float step=SmoothStep(0,1,Repeat(cycle,5)/1.35f);
                return Pos+Vector2.right*((cycle>=5?-1:1)*Lerp(-57,57,step));
            }
        }

        public readonly List<Unit> Units=new(150);
        bool nextFemaleWorker;
        public readonly List<Building> Buildings=new();
        public readonly List<Node> Nodes=new();
        public readonly List<Journey.FX> Effects=new(120);
        internal readonly List<(Unit Unit,float Life)> Deaths=new(24);
        internal System.Func<Vector2,bool> DeathVisible;
        public readonly Unit Scout;
        public Unit Warlord {get;private set;}
        public readonly Building Capital;
        public Building Rival {get;private set;}
        public const int KingdomCount=3;
        public int Freed {get;private set;}
        public float Time {get;private set;}
        public bool Won,Lost;
        public string Result="", Error="";
        public const float MonumentGoal=120;
        public float MonumentTime {get;private set;}
        public int Population=>own.population;
        public int QueuedPopulation=>own.queued;
        public const int WorkerCap=15, MilitaryCap=25, PopulationCap=WorkerCap+MilitaryCap;
        public int Limit=>Min(PopulationCap,own.limit);
        public int Workers=>WorkerCount(false);
        public int Military=>Population-Workers;
        public int QueuedWorkers=>WorkerReservations(false);
        public int QueuedMilitary=>own.queued-QueuedWorkers;

        // Derive the split from the roster so existing saves need no new counters.
        int WorkerCount(bool enemy)
        {
            int count=0;
            foreach(var u in Units)
                if(u.Enemy==enemy&&u.Active&&u.Kind==Role.Worker)count++;
            return count;
        }
        int WorkerReservations(bool enemy)
        {
            int count=0;
            foreach(var b in Buildings)
                if(b.Enemy==enemy&&b.Active&&b.Training==Role.Worker)count++;
            return count;
        }
        public string PopulationBlock(Role kind)=>PopulationError(kind,false)??"";
        string PopulationError(Role role,bool enemy,bool includeQueues=true)
        {
            var stock=Side(enemy);
            int total=stock.population+(includeQueues?stock.queued:0);
            int workers=WorkerCount(enemy)+(includeQueues?WorkerReservations(enemy):0);
            if(role==Role.Worker&&workers>=WorkerCap)return "Workers full";
            if(role!=Role.Worker&&total-workers>=MilitaryCap)return "Army full";
            if(total>=PopulationCap)return "Population full";
            if(total>=stock.limit)return "Build more houses";
            return null;
        }
        public int Wood=>own.wood;
        public int Gold=>own.gold;
        public int Food=>own.food;
        public int Age=>own.age;
        public int Upgrades=>own.upgrades;
        public int Towns {get;private set;}
        public int ProsperousTowns {get;private set;}
        public float RaidIn=>Max(0,nextRaid-Time);
        class Stock
        {
            public int population, queued, upgrades, limit=10, age=1, wood=190,food=140,gold=80;
        }
        readonly Stock own=new();
        Stock rival=new();
        Stock Side(bool enemy)=>enemy?rival:own;
        bool ended=>Won||Lost;
        float accumulated, supplyCheck;
        internal float FrameTime=>accumulated;
        const float Fixed=.05f;

        public readonly int Level;
        public readonly EmpireMap Map;
        public Empire(int level=0,bool legacy=false,bool originalLayout=false,bool regional=false)
        {
            Map=new EmpireMap(level,legacy,originalLayout,regional);
            Level=level;
            Capital=Base(Map.Start,false);
            Rival=Base(Map.First,true);
            Scout=Soldier(Role.Scout,Capital.Pos+HomeOffset(0,210),false);
            StartSettlement(Capital);
            StartSettlement(Rival);
            if(Level!=0)Soldier(SpecialRole,Rival.Pos+new Vector2(-215,-100),true);

            for(int i=0;i<30;i++)
            {
                Vector2 p=Map.Snap(new Vector2(900+i%6*2730+(i*197+level*293)%650,730+i/6*1940+(i*251+level*157)%580));
                if(Dist(p,Capital.Pos)<1100 || Dist(p,Rival.Pos)<1100)p+=Vector2.right*1250;
                p=Map.Inland(p,490);
                for(int j=0;j<3;j++)
                {
                    float a=i+j*2.1f;
                    Deposit((Resource)j,p+new Vector2(Cos(a),Sin(a))*300,j==(int)Resource.Gold?700:1300);
                }
                Soldier(Role.Beast,p,false);
            }
            // Keep 39,000 gold outside the capitals. Distribute three pairs of
            // rich seams over the crossings, regardless of the number of barriers.
            for(int lane=0;lane<3;lane++)
            {
                if(Map.Shaped)
                {
                    var crossing=Map.Crossings[lane*Map.Crossings.Length/3];
                    var offset=Map.CrossingOffset(lane*Map.Crossings.Length/3);
                    Deposit(Resource.Gold,Map.Inland(crossing-offset,180),1800);
                    Deposit(Resource.Gold,Map.Inland(crossing+offset,180),1800);
                    continue;
                }
                var band=Map.Bands[lane%Map.Bands.Length];
                float y=band.Lanes[lane],x=band.HalfWidth+460;
                Deposit(Resource.Gold,Map.Local(new Vector2(band.Center-x,y-370)),1800);
                Deposit(Resource.Gold,Map.Local(new Vector2(band.Center+x,y+370)),1800);
            }
            for(int row=0;row<3;row++)
            {
                int y=1790+row*3000;
                Deposit(Resource.Gold,Map.Inland(new Vector2(3100,y),180),800);
                Deposit(Resource.Gold,Map.Inland(new Vector2(row==1?9150:6850,y),180),800);
                Deposit(Resource.Gold,Map.Inland(new Vector2(12900,y),180),800);
            }
            // Scatter smaller harvestable groves between the rich deposits.
            // Leave the starting regions clear for the first two settlements.
            var roll=new System.Random(713+level*103);
            int standSpacing=level switch {1=>920,2=>490,3=>750,4=>830,_=>620};
            for(int cy=0;cy<10;cy++)
            for(int cx=0;cx<16;cx++)
            {
                var p=new Vector2(cx*1000+roll.Next(180,820),cy*1000+roll.Next(150,850));
                if(!Map.CanBuild(p,130)||Dist(p,Capital.Pos)<2400||Dist(p,Rival.Pos)<2100)continue;
                bool space=true;
                foreach(var n in Nodes)if(Dist(p,n.Pos)<350){space=false;break;}
                if(space)Deposit(Resource.Wood,p,650);
            }
            // Smaller stands between settlements. Keep the main road and bridge decks open.
            int firstStand=Nodes.Count;
            for(int y=300;y<9900;y+=580)
            for(int x=260;x<15900;x+=standSpacing)
            {
                var p=new Vector2(x+roll.Next(-140,141),y+roll.Next(-150,151));
                TryStand(p);
            }
            // Append after existing deposits to preserve the starting worker assignments.
            int endStand=Nodes.Count;
            Deposit(Resource.Wood,Capital.Pos+HomeOffset(-180,-75),650);
            for(int i=firstStand;i<endStand;i++)
            {
                float angle=(float)roll.NextDouble()*2*PI;
                var p=Nodes[i].Pos+new Vector2(Cos(angle),Sin(angle))*335;
                if(Dist(p,Capital.Pos)>2500&&Dist(p,Rival.Pos)>2500)TryStand(p);
            }
            Supply();
        }
        internal Vector2 HomeOffset(float x,float y)=>Map.SettlementOffset(x,y);

        void StartSettlement(Building hall)
        {
            bool ai=hall.Enemy;
            Vector2 h=hall.Pos;
            // Rival construction plots retain their original orientation.
            Vector2 Offset(float x,float y)=>ai?new Vector2(-x,-y):HomeOffset(x,y);
            int first=Nodes.Count;
            Deposit(Resource.Wood,h+Offset(-440,0),3600);
            Deposit(Resource.Food,h+Offset(410,105),2400);
            Deposit(Resource.Gold,h+Offset(395,-145),1000);
            Deposit(Resource.Gold,h+Offset(-65,-235),1000);
            Deposit(Resource.Gold,h+Offset(175,250),1000);
            for(int n=0;n<3;n++)
            {
                var offset=n==0?new Vector2(-180,100):n==1?new Vector2(185,95):new Vector2(156,-120);
                Unit u=Soldier(Role.Worker,h+Offset(offset.x,offset.y),ai);
                if(ai&&u!=null)Collect(u,Nodes[first+n]);
            }
        }
        void TryStand(Vector2 p)
        {
            if(!Map.ClearOfCrossings(p,220,1070,300))return;
            float road=7900-5800*Clamp01((p.x-2800)/10100)+Sin(p.x*.0013f)*178;
            if(Abs(p.y-road)<210||Dist(p,Capital.Pos)<950||Dist(p,Rival.Pos)<1100)return;
            foreach(var n in Nodes)if((p-n.Pos).sqrMagnitude<320*320)return;
            Deposit(Resource.Wood,p,420);
        }
        static float Dist(Vector2 a,Vector2 b)=>Vector2.Distance(a,b);
        Node Deposit(Resource kind,Vector2 p,int amount)
        {
            var n=new Node{Kind=kind,Pos=Map.Snap(p),Remaining=amount};
            Nodes.Add(n);
            return n;
        }
        Unit Soldier(Role role,Vector2 p,bool enemy)
        {
            if(role!=Role.Beast&&PopulationError(role,enemy)!=null)return null;
            return SpawnUnit(role,p,enemy);
        }
        Unit SpawnUnit(Role role,Vector2 p,bool enemy)
        {
            float hp=role switch {Role.Scout=>110,Role.Ranger=>280,Role.King=>680,Role.Worker=>80,Role.Archer=>95,Role.Elite=>320,
                Role.Knight=>190,Role.Beast=>65,_=>100};
            if(enemy&&Level==3&&role==Role.Elite)hp=480;
            p=Map.Snap(p);
            var u=new Unit{Kind=role,Pos=p,home=p,Destination=p,HP=hp,MaxHP=hp,Enemy=enemy};
            if(role==Role.Worker&&!enemy)
            {
                u.FemaleWorker=nextFemaleWorker;
                nextFemaleWorker=!nextFemaleWorker;
            }
            Units.Add(u);
            if(enemy&&role==Role.Knight&&Freed<KingdomCount-1&&Warlord==null)Warlord=u;
            if(role!=Role.Beast)Side(enemy).population++;
            return u;
        }
        bool Mine(Unit u)=>!ended && u!=null && u.Active&&!u.Sheltered&&!u.Enemy && u.Kind!=Role.Beast && Units.Contains(u);
        bool Worker(Unit u)=>Mine(u)&&u.Kind==Role.Worker;
        bool Fail(string reason){Error=reason;return false;}
        void Order(Unit u,Job job,Entity target=null)
        {
            u.Fleeing=false;
            u.refuge=null;
            u.Task=job;
            u.detourUntil=0;
            u.Target=target;
            u.Source=null;
            u.reroute=0;
            u.Moving=false;
            u.work=0;
            u.home=u.Pos;
            u.Destination=u.Pos;
        }
        public bool Stop(Unit u)
        {
            if(!Mine(u))return false;
            Order(u,Job.Idle);
            return true;
        }
        public bool Move(Unit u,Vector2 point)
        {
            if(!Mine(u)||!Map.Walkable(point))return Fail("Choose open ground");
            Order(u,Job.Move);
            u.Destination=point;
            return true;
        }

        Building NearbyShelter(Unit u)
        {
            Building best=null;
            float distance=1800;
            foreach(var b in Buildings)
            {
                if(b.Enemy||!b.Active||!b.Complete||b.Kind==Site.Farm||b.Kind==Site.Monument)continue;
                var step=Map.Step(u.Pos,b.Pos);
                float route=Dist(u.Pos,step)+Dist(step,b.Pos);
                if(route>=distance)continue;
                best=b;
                distance=route;
            }
            return best;
        }

        // Suspend the job in place so cargo, work progress and orders survive the retreat.
        bool SeekSafety(Unit u)
        {
            if(u.refuge!=null&&!u.refuge.Active)
            {
                if(u.Sheltered)u.refuge.Occupants--;
                u.Sheltered=false;
                u.refuge=null;
                u.reroute=u.searchAt=0;
            }
            var threat=Closest(u,600,threatsOnly:true);
            if(threat!=null)
            {
                if(!u.Fleeing&&!u.Sheltered)
                {
                    u.dangerOrigin=u.Pos;
                    u.reroute=u.searchAt=u.Attack=0;
                }
                u.safeAt=Time+3;
            }
            else if(!u.Fleeing&&!u.Sheltered)return false;
            else if(Time>=u.safeAt)
            {
                // Avoid sending workers straight back to occupied ground.
                if(Closest(u,600,threatsOnly:true,origin:u.dangerOrigin)==null)
                {
                    if(u.Sheltered)u.refuge.Occupants--;
                    u.Sheltered=u.Fleeing=false;
                    u.refuge=null;
                    u.reroute=0;
                    return false;
                }
                u.safeAt=Time+3;
            }
            if(u.Sheltered)return true;
            u.Fleeing=true;
            if(u.refuge==null&&Time>=u.searchAt)
            {
                u.refuge=NearbyShelter(u);
                u.searchAt=Time+.5f;
                u.reroute=0;
            }
            if(u.refuge==null)
            {
                if(threat!=null)
                {
                    var away=u.Pos-threat.Pos;
                    Walk(u,Map.Snap(u.Pos+(away==Vector2.zero?Vector2.right:away.normalized)*300));
                }
            }
            else if(Dist(u.Pos,u.refuge.Pos)>Radius(u.refuge.Kind)+.1f)Walk(u,u.refuge.Pos);
            else
            {
                u.Fleeing=false;
                u.Sheltered=true;
                u.refuge.Occupants++;
            }
            return true;
        }

        // A short squall visits one crossing at a time. Its phase is derived
        // from simulation time, so pausing or reloading never resets it.
        public const float WeatherRadius=530;
        public float WeatherLeft=>Map.Legacy||Time<75?0:Max(0,9-Repeat(Time-75,75));
        public bool WeatherActive=>WeatherLeft>0;
        public Vector2 WeatherCenter
        {
            get
            {
                int cycle=Max(0,FloorToInt((Time-75)/75));
                if(Map.Shaped)return Map.Crossings[cycle%Map.Crossings.Length];
                var b=Map.Bands[cycle%Map.Bands.Length];
                int lane=(1+cycle%Map.Bands.Length+cycle/Map.Bands.Length)%3;
                return Map.Local(new Vector2(b.Center,b.Lanes[lane]));
            }
        }

        // Sweep each step, allowing units caught in new construction or an old
        // save to leave a footprint. Use the same spatial index as troop spacing.
        static bool Enters(Vector2 from,Vector2 to,Vector2 center,float radius)
        {
            var delta=to-from;
            var offset=center-from;
            float projection=Vector2.Dot(offset,delta);
            if(projection<=0)return false;
            var nearest=offset-delta*Min(1,projection/delta.sqrMagnitude);
            return nearest.sqrMagnitude<radius*radius;
        }

        bool Blocked(Vector2 from,Vector2 to,out Vector2 center,out float radius)
        {
            const int margin=128; // largest structure plus one simulation step
            int left=Max(0,(int)(from.x-margin)/Cell),right=Min(Cols-1,(int)(from.x+margin)/Cell);
            int top=Max(0,(int)(from.y-margin)/Cell),bottom=Min(Rows-1,(int)(from.y+margin)/Cell);
            for(int y=top;y<=bottom;y++)
            for(int x=left;x<=right;x++)
            {
                int id=y*Cols+x;
                for(var n=resources[id];n!=null;n=n.next)
                {
                    radius=n.Kind==Resource.Gold?72:46;
                    if(n.Remaining>0&&Enters(from,to,n.Pos,radius)){center=n.Pos;return true;}
                }
                for(var e=cells[id];e!=null;e=e.next)
                {
                    if(e is not Building b||!b.Active||b.Kind==Site.Farm)continue;
                    radius=Radius(b.Kind);
                    if(Enters(from,to,b.Pos,radius)){center=b.Pos;return true;}
                }
            }
            center=default;
            radius=0;
            return false;
        }

        void Walk(Unit u,Vector2 goal)
        {
            if(u.reroute<=Time || Dist(u.Pos,u.waypoint)<1)
            {
                u.waypoint=Map.Step(u.Pos,goal);
                u.reroute=Time+.28f;
            }
            if(Abs(u.waypoint.x-u.Pos.x)>2)u.Facing=Sign(u.waypoint.x-u.Pos.x);
            float speed=u.Kind==Role.Scout?235:u.Kind==Role.Worker?(u.Fleeing?215:164):u.Kind==Role.Elite?180:142;
            if(IsSpecial(u))speed=Level switch {1=>295,3=>110,_=>speed};
            if(WeatherActive&&(u.Pos-WeatherCenter).sqrMagnitude<WeatherRadius*WeatherRadius)speed*=.9f;
            var p=Vector2.MoveTowards(u.Pos,u.waypoint,speed*Fixed);
            if(Blocked(u.Pos,p,out var center,out float radius))
            {
                // Approach an interaction point at the rim, otherwise slide
                // along the tangent on the side nearer the route.
                var normal=(u.Pos-center).normalized;
                if((goal-center).sqrMagnitude<=radius*radius)
                {
                    if(u.Task==Job.Move)u.Destination=u.Pos;
                    p=center+normal*(radius+.01f);
                    if(Dist(u.Pos,center)<=radius+.01f)return;
                }
                else
                {
                    // Keep circling in the same direction across overlapping footprints.
                    var tangent=new Vector2(-normal.y,normal.x);
                    if(Time>=u.detourUntil)
                        u.detourSide=Vector2.Dot(tangent,u.waypoint-center)<0?-1:1;
                    u.detourUntil=Time+.35f;
                    p=u.Pos+normal*.01f+tangent*(u.detourSide*speed*Fixed);
                    if(Blocked(u.Pos,p,out var adjacent,out _))
                    {
                        var outward=(u.Pos-adjacent).normalized;
                        p=u.Pos+outward*.01f+new Vector2(-outward.y,outward.x)*(u.detourSide*speed*Fixed);
                    }
                    if(!Map.Walkable(p)||Blocked(u.Pos,p,out _,out _))
                    {
                        u.detourSide=-u.detourSide;
                        p=u.Pos+normal*.01f+tangent*(u.detourSide*speed*Fixed);
                    }
                }
                if(Blocked(u.Pos,p,out _,out _))return;
            }
            // Formation separation may have pushed a soldier off its cached approach.
            if(!Map.Legacy&&!Map.Walkable(p)){u.reroute=0;return;}
            u.Moving=p!=u.Pos;
            if(u.Moving)
            {
                float cycle=u.Kind==Role.Scout?105:u.Kind==Role.Beast?85:75;
                u.Gait=Repeat(u.Gait+4*Vector2.Distance(u.Pos,p)/cycle,4);
            }
            u.Pos=p;
        }
        float RenderFraction=>ended?1:Clamp01(accumulated/Fixed);

        public Vector2 RenderPosition(Unit u)
        {
            if(!u.previousPos.HasValue)return u.Pos;
            var from=u.previousPos.Value;
            // Snap scripted relocations instead of sliding across the map.
            return (u.Pos-from).sqrMagnitude<14400?Vector2.Lerp(from,u.Pos,RenderFraction):u.Pos;
        }

        public float RenderGait(Unit u)
        {
            if(!u.previousPos.HasValue)return u.Gait;
            float step=u.Gait-u.previousGait;
            if(step<0)step+=4;
            return Repeat(u.previousGait+step*RenderFraction,4);
        }

        public void Tick(float dt)
        {
            accumulated+=dt;
            while(!ended && accumulated>=Fixed)
            {
                accumulated-=Fixed;
                Time+=Fixed;
                for(int i=Deaths.Count-1;i>=0;i--)
                {
                    var death=Deaths[i];
                    death.Life-=Fixed;
                    if(death.Life<=0)Deaths.RemoveAt(i);
                    else Deaths[i]=death;
                }
                for(int i=Effects.Count-1;i>=0;i--)
                {
                    var f=Effects[i];
                    f.Life-=Fixed;
                    if(f.Life<=0)Effects.RemoveAt(i);
                    else Effects[i]=f;
                }
                Index();
                if(Time>=supplyCheck){Supply();supplyCheck=Time+.5f;}
                Think();
                foreach(var b in Buildings)
                {
                    b.Flash=Max(0,b.Flash-Fixed);
                    if(b.Active&&b.Complete)UpdateBuilding(b);
                }
                foreach(var u in Units)
                {
                    if(!u.Active)continue;
                    u.previousPos=u.Pos;
                    u.previousGait=u.Gait;
                    u.Flash=Max(0,u.Flash-Fixed);
                    u.Attack=Max(0,u.Attack-Fixed);
                    u.Moving=false;
                    if(u==Boss){GuardCapital();continue;}
                    if(!u.Enemy&&u.Kind==Role.Worker&&u.Task!=Job.Attack&&SeekSafety(u))continue;
                    if(u.Task==Job.Move)
                    {
                        Walk(u,u.Destination);
                        if(Dist(u.Pos,u.Destination)<5)Order(u,Job.Idle);
                    }
                    else if(u.Task==Job.Gather || u.Task==Job.Deliver || u.Task==Job.Build)Work(u);
                    else Combat(u);
                    if(u.Active)SpaceTroops(u);
                }
                for(int i=Units.Count-1;i>=0;i--)
                {
                    var u=Units[i];
                    if(u.Active)continue;
                    if(!u.Sheltered&&((!u.Enemy&&u.Kind!=Role.Beast)||DeathVisible?.Invoke(u.Pos)==true))
                        Deaths.Add((u,.5f));
                    if(u.Kind!=Role.Beast)Side(u.Enemy).population--;
                    Units.RemoveAt(i);
                }
                if(BossAlive&&!Rival.Active)Rival.HP=1;
                for(int i=Buildings.Count-1;i>=0;i--)
                {
                    var b=Buildings[i];
                    if(b.Active)continue;
                    if(b.crop!=null)b.crop.Remaining=0;
                    if(b.Training.HasValue)Side(b.Enemy).queued--;
                    if(b.Kind==Site.Monument)MonumentTime=0;
                    Buildings.RemoveAt(i);
                    supplyCheck=0;
                }
                if(!Capital.Active){Lost=true;Result="Capital fallen";}
                else if(!Rival.Active)Occupy();
                if(ended)break;
                if(ProsperousTowns>=5){Won=true;Result="Five prosperous towns";}
                else if(MonumentTime>=MonumentGoal){Won=true;Result="Monument defended";}
            }
        }
    }
}
