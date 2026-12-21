using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public sealed partial class Empire
    {
        public readonly struct Price
        {
            public readonly int Wood, Food, Gold, Age;
            public Price(int wood,int food,int gold,int age=1){Wood=wood;Food=food;Gold=gold;Age=age;}
        }
        static readonly Price[] buildings={
            new(250,80,90,2),new(65,0,0),new(85,0,0),new(60,0,0),new(60,0,0),
            new(95,0,0),new(110,0,20),new(85,0,30),new(100,0,60,2),new(240,0,160,3),
            new(170,0,120,3),new(90,0,35,2),new(520,420,400,3)
        };
        static readonly Price[] troops={
            new(0,150,180,3),new(0,40,0),new(0,55,15),new(20,40,20),new(0,85,65,3),
            new(0,65,65,3),new(0,60,45,3),new(0,0,0),
            new(0,55,10),new(60,95,155,3)
        };
        public static Price Cost(Site kind)=>buildings[(int)kind];
        public static Price Cost(Role kind)=>troops[(int)kind];
        public Price AgeCost=>NextAgeCost(own);
        static Price NextAgeCost(Stock s)=>s.age==1?new(200,230,145):new(415,415,340);
        public Price UpgradeCost=>AttackCost(own);
        static Price AttackCost(Stock s)=>new(0,55+s.upgrades*30,75+s.upgrades*40,2);
        public static float Radius(Site kind)=>kind switch
        {
            Site.Hall or Site.Castle or Site.Monument=>104,Site.House or Site.Tower=>60,_=>78
        };
        public bool Afford(Price cost)=>Enough(own,cost);
        static bool Enough(Stock s,Price cost)=>s.age>=cost.Age && s.food>=cost.Food && s.wood>=cost.Wood && s.gold>=cost.Gold;
        bool Pay(Stock s,Price cost)
        {
            if(!Enough(s,cost))return Fail(s.age<cost.Age?"Advance to age "+cost.Age:"Not enough supplies");
            s.food-=cost.Food;
            s.wood-=cost.Wood;
            s.gold-=cost.Gold;
            return true;
        }
        public bool AgeUp()
        {
            if(ended || Age>=3)return Fail("Final age reached");
            if(!Pay(own,AgeCost))return false;
            own.age++;
            return true;
        }
        bool Has(Site kind,bool enemy=false)
        {
            foreach(var b in Buildings)if(b.Active&&b.Enemy==enemy&&b.Kind==kind&&b.Complete&&b.Connected)return true;
            return false;
        }
        public bool Upgrade()=>Upgrade(false);
        bool Upgrade(bool enemy)
        {
            var stock=Side(enemy);
            if(ended || stock.upgrades>=3)return Fail("Maximum upgrade reached");
            if(!Has(Site.Barracks,enemy)&&!Has(Site.Smith,enemy))return Fail("Requires connected barracks");
            if(!Pay(stock,AttackCost(stock)))return false;
            stock.upgrades++;
            return true;
        }
        static void Credit(Stock s,Resource kind,int n)
        {
            if(kind==Resource.Wood)s.wood+=n;
            else if(kind==Resource.Food)s.food+=n;
            else s.gold+=n;
        }
        public bool Trade(Resource sell,Resource buy)=>Trade(sell,buy,false);
        bool Trade(Resource sell,Resource buy,bool enemy)
        {
            var stock=Side(enemy);
            if(ended || sell==buy || (!Has(Site.Hall,enemy)&&!Has(Site.Market,enemy)))return Fail("Requires connected town hall and distinct goods");
            int amount=sell==Resource.Wood?stock.wood:sell==Resource.Food?stock.food:stock.gold;
            if(amount<50)return Fail("Need 50 to trade");
            Credit(stock,sell,-50);
            Credit(stock,buy,30);
            return true;
        }

        Building Base(Vector2 p,bool ai)
        {
            var hall=Place(Site.Hall,p,ai);
            hall.Capital=hall.Connected=true;
            hall.Progress=1;
            hall.HP=hall.MaxHP;
            return hall;
        }
        Building Place(Site kind,Vector2 point,bool ai)
        {
            float hp=kind switch {Site.Hall=>3400,Site.Monument=>2600,Site.Castle=>2100,Site.Tower=>820,_=>600};
            var b=new Building{Enemy=ai,Pos=point,Kind=kind,HP=hp*.1f,MaxHP=hp};
            Buildings.Add(b);
            return b;
        }
        // Menu order is independent of the saved site IDs and atlas indices.
        internal static readonly Site[] BuildPlans={
            Site.Farm,Site.House,Site.Mill,Site.Mine,Site.Barracks,
            Site.Tower,Site.Hall,Site.Castle,Site.Academy,Site.Monument
        };
        public static bool Buildable(Site kind)=>System.Array.IndexOf(BuildPlans,kind)>=0;
        public bool CanPlace(Site kind,Vector2 point)=>PlacementError(kind,point).Length==0;
        public string PlacementError(Site kind,Vector2 point)
        {
            if(!Buildable(kind))return "Building no longer available";
            float radius=Radius(kind);
            if(ended||!Map.CanBuild(point,radius))return "Choose open ground away from crossings";
            foreach(var b in Buildings)
            {
                if(!b.Active)continue;
                if(kind==Site.Monument && b.Kind==kind&&!b.Enemy)return "Only one monument";
                if(Dist(b.Pos,point)<(kind==Site.Hall&&b.Kind==kind ? 1000 : Radius(b.Kind)+radius+12))
                    return "Too close to another building";
            }
            foreach(var n in Nodes)
                if(n.Wildlife==Catch.None&&n.Remaining>0&&Dist(n.Pos,point)<radius+45)return "Resource in the way";
            return "";
        }
        public Building Build(Unit u,Site kind,Vector2 point)
        {
            if(!Worker(u)){Fail("Select a worker");return null;}
            Error=PlacementError(kind,point);
            if(Error.Length>0||!Pay(own,Cost(kind)))return null;
            var b=Place(kind,point,false);
            Order(u,Job.Build,b);
            return b;
        }
        public bool Repair(Unit u,Building b)
        {
            if(!Worker(u)||b==null||!b.Active||b.Enemy||b.HP>=b.MaxHP)return Fail("Choose a damaged or unfinished building");
            Order(u,Job.Build,b);
            return true;
        }
        public static bool Hero(Role role)=>role==Role.King||role==Role.Ranger;

        // Count reservations across every Castle. Fallen heroes and destroyed queues free their slot.
        public string HeroStatus(Role role)
        {
            foreach(var u in Units)
                if(!u.Enemy&&u.Active&&u.Kind==role)return "In army";
            foreach(var b in Buildings)
                if(!b.Enemy&&b.Active&&b.Training==role)return "Recruiting";
            return "";
        }

        public bool Train(Building b,Role kind)
        {
            if(ended||b==null||b.Enemy||!b.Active||!b.Complete||!b.Connected)return Fail("Requires connected building");
            if(b.Training.HasValue)return Fail("Already training");
            bool valid=b.Kind switch
            {
                Site.Hall=>kind==Role.Worker,Site.Barracks=>kind is Role.Knight or Role.Scout or Role.Archer,Site.Range=>kind==Role.Archer,
                Site.Castle=>kind==Role.Elite||Hero(kind),Site.Academy=>kind==Role.Mage||kind==Role.Healer,_=>false
            };
            if(!valid)return Fail("Wrong training building");
            if(Hero(kind)&&HeroStatus(kind)!="")return Fail("Only one "+kind+" at a time");
            string reason=PopulationError(kind,false);
            if(reason!=null)return Fail(reason);
            if(!Pay(own,Cost(kind)))return false;
            Queue(b,kind);
            return true;
        }
        void Queue(Building b,Role kind)
        {
            b.Training=kind;
            b.TrainProgress=0;
            Side(b.Enemy).queued++;
        }
        void UpdateBuilding(Building b)
        {
            if(b.Kind==Site.Tower || b.Kind==Site.Castle || b.Capital)Shoot(b);
            if(!b.Connected)return;
            if(b.Kind==Site.Monument)MonumentTime+=Fixed;
            if(b.crop!=null && b.crop.Remaining<100)b.crop.Remaining+=5;
            if(!b.Training.HasValue)return;
            Role role=b.Training.Value;
            b.TrainProgress=Min(1,b.TrainProgress+Fixed/(Hero(role)?25:role==Role.Worker?9:role==Role.Elite?19:13));
            if(b.TrainProgress<1)return;
            // A paid queue already owns a slot. Wait for housing or legacy overages to clear.
            if(PopulationError(role,b.Enemy,includeQueues:false)!=null)return;
            SpawnUnit(role,b.Pos+new Vector2(0,Radius(b.Kind)+52),b.Enemy);
            Side(b.Enemy).queued--;
            if(!b.Enemy)Sound?.Invoke(Cue.Trained,b.Pos);
            b.Training=null;
            b.TrainProgress=0;
        }

        void Supply()
        {
            Towns=ProsperousTowns=0;
            own.limit=rival.limit=0;
            foreach(var b in Buildings)
            {
                b.Parent=null;
                b.Connected=b.Capital&&b.Active;
                b.Prosperous=false;
            }
            // Flood outward from each capital. A blocked link can use another town.
            bool changed;
            do
            {
                changed=false;
                foreach(var hall in Buildings)
                {
                    if(!hall.Active || hall.Kind!=Site.Hall || hall.Connected || !hall.Complete)continue;
                    foreach(var parent in Buildings)
                    {
                        if(!parent.Connected||parent.Kind!=Site.Hall||parent.Enemy!=hall.Enemy)continue;
                        if(Dist(hall.Pos,parent.Pos)>3400 || Blocked(hall,parent))continue;
                        hall.Parent=parent;
                        hall.Connected=changed=true;
                        break;
                    }
                }
            }while(changed);
            foreach(var b in Buildings)
            {
                if(!b.Complete||!b.Active)continue;
                if(b.Kind!=Site.Hall)
                {
                    float best=1650;
                    foreach(var hall in Buildings)
                    {
                        if(hall.Kind!=Site.Hall||!hall.Connected||hall.Enemy!=b.Enemy)continue;
                        float d=Dist(b.Pos,hall.Pos);
                        if(d<best){best=d;b.Parent=hall;}
                    }
                    b.Connected=b.Parent!=null;
                }
                if(!b.Connected)continue;
                Stock stock=Side(b.Enemy);
                stock.limit=Min(PopulationCap,stock.limit+(b.Kind==Site.Hall?10:b.Kind==Site.House?6:0));
            }
            foreach(var hall in Buildings)
            {
                if(hall.Enemy||hall.Kind!=Site.Hall||!hall.Complete||!hall.Active)continue;
                Towns++;
                if(!hall.Connected)continue;
                bool house=false,farm=false;
                foreach(var b in Buildings)
                {
                    if(b.Parent!=hall||Dist(b.Pos,hall.Pos)>750)continue;
                    house|=b.Kind==Site.House;
                    farm|=b.Kind==Site.Farm;
                }
                if(house&&farm){hall.Prosperous=true;ProsperousTowns++;}
            }
        }
        bool Blocked(Building a,Building b)
        {
            Vector2 line=b.Pos-a.Pos;
            foreach(var u in Units)
            {
                if(!u.Active || u.Enemy==a.Enemy || u.Kind==Role.Beast || u.Kind==Role.Worker)continue;
                float t=Clamp01(Vector2.Dot(u.Pos-a.Pos,line)/line.sqrMagnitude);
                if(Dist(u.Pos,a.Pos+t*line)<170)return true;
            }
            return false;
        }

        public bool RegionalBonus(Node n)
        {
            if(n==null||Map.Legacy)return false;
            return Level switch
            {
                0=>n.Kind==Resource.Wood,
                1=>n.Fruit&&n.farm==null,
                2=>n.Wildlife==Catch.Fish,
                3=>n.Wildlife==Catch.Deer||n.Wildlife==Catch.Rabbit,
                4=>n.Kind==Resource.Gold,
                _=>false
            };
        }

        public bool Gather(Unit u,Node n)
        {
            if(!Worker(u)||n==null||n.Remaining<=0||!Nodes.Contains(n))return Fail("Select a worker and available resource");
            if(n.Wildlife!=Catch.None)
            {
                if(!Available(n))return Fail("Choose a clear hunting or fishing spot");
                if(n.Wildlife!=Catch.Fish)
                    foreach(var other in Units)
                        if(other!=u&&other.Active&&other.Source==n)return Fail("Already being hunted");
            }
            Collect(u,n);
            return true;
        }
        internal bool Available(Node n)
        {
            foreach(var b in Buildings)
                if(b.Active&&(b.Pos-n.Pos).sqrMagnitude<200*200)return false;
            return true;
        }
        void Collect(Unit u,Node n)
        {
            Order(u,u.Load>0?Job.Deliver:Job.Gather);
            u.Source=n;
        }
        const float RivalReassignmentDelay=10f;
        void Work(Unit u)
        {
            if(u.Task==Job.Build)
            {
                var b=u.Target as Building;
                if(b==null||!b.Active||b.HP>=b.MaxHP && b.Complete){Order(u,Job.Idle);return;}
                if(Dist(u.Pos,b.Pos)>Radius(b.Kind)+20){Walk(u,b.Pos);return;}
                if(!u.Enemy)Sound?.Invoke(Cue.Hammer,u.Pos);
                if(!b.Complete)
                {
                    float amount=Fixed/(b.Kind==Site.Monument?42:b.Kind==Site.Hall?28:14);
                    b.Progress=Min(1,b.Progress+amount);
                    b.HP=Min(b.MaxHP,b.HP+amount*.9f*b.MaxHP);
                    if(b.Complete)
                    {
                        if(!b.Enemy)Sound?.Invoke(Cue.Built,b.Pos);
                        if(b.Kind==Site.Farm)
                        {
                            b.crop=Deposit(Resource.Food,b.Pos+Vector2.up*135,400);
                            b.crop.farm=b;
                        }
                        supplyCheck=0;
                        Order(u,Job.Idle);
                    }
                }
                else b.HP=Min(b.MaxHP,b.HP+Fixed*36);
                return;
            }
            if(u.Task==Job.Gather)
            {
                var n=u.Source;
                if(n==null||n.Remaining<=0)
                {
                    Order(u,Job.Idle);
                    if(u.Enemy&&n!=null)u.IdleUntil=Time+RivalReassignmentDelay;
                    return;
                }
                bool wild=n.Wildlife!=Catch.None;
                bool fish=n.Wildlife==Catch.Fish;
                if(wild&&!Available(n)){Order(u,Job.Idle);return;}
                Vector2 target=n.Location(Time);
                float reach=wild?66:55;
                if(fish)
                {
                    var bank=(u.Pos-target).normalized;
                    if(bank==Vector2.zero)bank=Vector2.up;
                    target+=bank*(n.pondWidth*.5f/new Vector2(bank.x,bank.y/.68f).magnitude);
                    reach=10;
                }
                if(Dist(u.Pos,target)>reach)
                {
                    if(wild)u.reroute=0;
                    Walk(u,target);
                    return;
                }
                if(wild)u.Facing=Sign(n.Location(Time).x-u.Pos.x);
                u.work+=!u.Enemy&&RegionalBonus(n)?Fixed*1.1f:Fixed;
                if(wild)u.Attack=Repeat(u.work,.85f)<.34f?.2f:0;
                if(u.work<(fish?3:n.Wildlife==Catch.Deer?2.5f:wild?1.3f:2))return;
                u.work=0;
                u.Load=Min(n.Remaining,fish?15:wild?n.Remaining:n.farm!=null?18:10);
                u.Cargo=n.Kind;
                u.carryingFruit=n.Fruit;
                n.Remaining-=u.Load;
                if(!u.Enemy)Sound?.Invoke(n.Kind==Resource.Wood?Cue.Chop:
                    n.Kind==Resource.Gold?Cue.Pick:Cue.Gather,u.Pos);
                u.Task=Job.Deliver;
                u.reroute=0;
            }
            // Supply links can change while a worker is carrying resources.
            Building drop=null;
            float best=float.MaxValue;
            foreach(var b in Buildings)
            {
                if(b.Enemy!=u.Enemy||!b.Active||!b.Connected)continue;
                if(b.Kind!=Site.Hall && !(b.Kind==Site.Mill&&u.Cargo==Resource.Wood) &&
                   !(b.Kind==Site.Mine&&u.Cargo==Resource.Gold))continue;
                float d=(u.Pos-b.Pos).sqrMagnitude;
                if(d<best){best=d;drop=b;}
            }
            if(u.Target!=drop)u.reroute=0;
            u.Target=drop;
            if(drop==null)return;
            if(Dist(u.Pos,drop.Pos)>Radius(drop.Kind)+26){Walk(u,drop.Pos);return;}
            Credit(Side(u.Enemy),u.Cargo,u.Load+(drop.Kind==Site.Hall?0:4));
            u.Load=0;
            u.Task=u.Source==null?Job.Idle:Job.Gather;
            u.Target=null;
            u.reroute=0;
        }
    }
}
