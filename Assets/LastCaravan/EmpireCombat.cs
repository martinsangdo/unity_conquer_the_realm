using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public sealed partial class Empire
    {
        const int Cell=400,Cols=40,Rows=25;
        readonly Entity[] cells=new Entity[Cols*Rows];
        readonly Node[] resources=new Node[Cols*Rows];
        float nextRaid=125,nextThink;
        int raids;
        void Index()
        {
            System.Array.Clear(cells,0,cells.Length);
            System.Array.Clear(resources,0,resources.Length);
            foreach(var n in Nodes)
            {
                if(n.Remaining<=0||n.Wildlife!=Catch.None||n.isMeat||n.farm!=null)continue;
                int id=(int)n.Pos.x/Cell+Cols*((int)n.Pos.y/Cell);
                n.next=resources[id];
                resources[id]=n;
            }
            foreach(var u in Units)Insert(u);
            foreach(var b in Buildings)Insert(b);
        }
        void Insert(Entity e)
        {
            int id=(int)e.Pos.x/Cell+Cols*((int)e.Pos.y/Cell);
            e.next=cells[id];
            cells[id]=e;
        }
        const float CinderRadius=210;
        // Only evaluate splash when a mage can fire. Match the exclusions in Combat.
        int SplashTargets(Unit center)
        {
            int hits=0;
            foreach(var other in Units)
                if(other.Active&&!other.Enemy&&!other.Sheltered&&other.Kind!=Role.Beast&&
                    (other.Pos-center.Pos).sqrMagnitude<CinderRadius*CinderRadius)hits++;
            return hits;
        }

        Entity Closest(Entity source,float range,bool heal=false,bool threatsOnly=false,Vector2? origin=null,
            bool prioritizeThreats=false,float focusRange=0,bool splash=false)
        {
            Entity result=null;
            Vector2 p=origin??source.Pos;
            float limit=range*range,best=limit;
            int bestHits=0;
            float bestHP=float.MaxValue;
            int left=Max(0,(int)(p.x-range)/Cell), right=Min(Cols-1,(int)(p.x+range)/Cell);
            int top=Max(0,(int)(p.y-range)/Cell),bottom=Min(Rows-1,(int)(p.y+range)/Cell);
            for(int row=top;row<=bottom;row++)
            for(int col=left;col<=right;col++)
            for(Entity e=cells[row*Cols+col];e!=null;e=e.next)
            {
                if(!e.Active || e==source || (source.Enemy==e.Enemy)!=heal)continue;
                if(e is Unit u && (u.Sheltered||u.Kind==Role.Beast))continue;
                bool threat=(threatsOnly||prioritizeThreats)&&e is Unit troop&&troop.Kind!=Role.Healer&&
                    (troop.Kind!=Role.Worker||troop.Task==Job.Attack);
                if(threatsOnly&&!threat)continue;
                if(heal && (!(e is Unit)||e.HP>=e.MaxHP))continue;
                float dist=(e.Pos-p).sqrMagnitude;
                if(dist>=limit)continue;
                // For ranged rivals, prefer a shot now over pursuing a distant unit.
                // Break ties by remaining health, then distance.
                int hits=threat?1:0;
                float hp=float.MaxValue;
                if(threat&&focusRange>0&&dist<=focusRange*focusRange)
                {
                    hits+=splash?SplashTargets((Unit)e):1;
                    hp=e.HP;
                }
                if(hits<bestHits||hits==bestHits&&(hp>bestHP||hp==bestHP&&dist>=best))continue;
                bestHits=hits;
                bestHP=hp;
                best=dist;
                result=e;
            }
            return result;
        }
        // Use the combat broad phase for local spacing, never scan the whole army.
        void SpaceTroops(Unit u)
        {
            if(u.Kind==Role.Beast||u.Kind==Role.Worker||u.Sheltered)return;
            var pos=u.Pos;
            int l=Max(0,(int)(pos.x-46)/Cell),r=Min(Cols-1,(int)(pos.x+46)/Cell);
            int t=Max(0,(int)(pos.y-46)/Cell),b=Min(Rows-1,(int)(pos.y+46)/Cell);
            Vector2 push=Vector2.zero;
            for(int y=t;y<=b;y++)
            for(int x=l;x<=r;x++)
            for(Entity v=cells[y*Cols+x];v!=null;v=v.next)
            {
                if(v==u||v.Enemy!=u.Enemy||v is not Unit neighbor||neighbor.Sheltered)continue;
                var d=pos-v.Pos;
                if(d.sqrMagnitude>=46*46)continue;
                float length=d.magnitude;
                push+=length<.001f?Vector2.right*25:d*(46/length-1);
            }
            if(push.sqrMagnitude>.001f)
            {
                var next=pos+Vector2.ClampMagnitude(push*.37f,5);
                if(Map.Walkable(next)&&!Blocked(pos,next,out _,out _))u.Pos=next;
            }
        }
        public bool Attack(Unit u,Entity target)
        {
            if(!Mine(u)||u.Sheltered||target==null||!target.Active||target is Unit {Sheltered:true})return false;
            bool hunt=target is Unit prey&&prey.Kind==Role.Beast;
            if(!hunt&&!target.Enemy)return false;
            Order(u,hunt?Job.Hunt:Job.Attack,target);
            return true;
        }
        void Damage(Entity target,float amount,Unit attacker=null)
        {
            if(!target.Enemy&&!(target is Unit neutral&&neutral.Kind==Role.Beast))
                Sound?.Invoke(Cue.Alarm,target.Pos);
            if(target==Rival&&BossAlive)return;
            if(target==Boss&&BossShieldRemaining>0)amount*=.5f;
            target.HP=Max(0,target.HP-amount);
            target.Flash=.18f;
            if(target is Unit beast && beast.Kind==Role.Beast && attacker!=null)
            {
                if(beast.Active)beast.Target=attacker;
                else
                {
                    Node meat=Deposit(Resource.Food,beast.Pos,110);
                    meat.isMeat=true;
                    if(attacker.Kind==Role.Worker)Collect(attacker,meat);
                }
            }
        }
        void Fx(Vector2 origin,Vector2 end,int kind)
        {
            Effects.Add(new Journey.FX{From=origin,To=end,Kind=kind,Life=.22f,Duration=.22f});
        }
        void Shoot(Building b)
        {
            if(b.reload>Time)return;
            var e=Closest(b,b.Capital?445:625);
            if(e==null)return;
            b.reload=Time+(b.Capital?1.6f:.95f);
            Sound?.Invoke(Cue.Arrow,b.Pos);
            Damage(e,b.Capital?9:b.Kind==Site.Castle?42:30);
            Fx(b.Pos,e.Pos,0);
        }
        static float AttackRange(Entity target,float reach,bool ranged)
        {
            if(target is Building building)return reach+Radius(building.Kind);
            return ranged?reach:36f;
        }

        void Combat(Unit u)
        {
            if(u.Sheltered)return;
            bool healer=u.Kind==Role.Healer;
            bool beast=u.Kind==Role.Beast;
            bool longRange=u.Kind==Role.Ranger||Level==2&&IsSpecial(u);
            if(u.Target!=null&&(!u.Target.Active||u.Target is Unit {Sheltered:true}))Order(u,Job.Idle);
            if(u.Task==Job.Idle&&!beast&&u.Kind!=Role.Worker)
            {
                float sight=u.Kind==Role.Scout?58:longRange?520:465;
                if(Level>=1&&u.Enemy&&!healer)
                {
                    float focus=Level>=2&&(u.Kind==Role.Archer||u.Kind==Role.Mage)?(longRange?520:360):0;
                    u.Target=Closest(u,sight,prioritizeThreats:true,focusRange:focus,
                        splash:Level==4&&u.Kind==Role.Mage&&Time>=u.reload);
                }
                else u.Target=Closest(u,sight,healer);
                if(!healer&&u.raider&&u.Target==null)u.Target=Capital;
            }
            // Keep the hall as the saved order so a siege resumes when its guard falls.
            var aim=u.Target==Rival&&BossAlive?Boss:u.Target;
            if(aim==null)return;
            bool ranged=u.Kind==Role.Ranger||u.Kind==Role.Archer||u.Kind==Role.Mage||healer;
            float reach=longRange?520:ranged?360:58;
            float range=AttackRange(aim,reach,ranged);
            // Keep the march order while tending nearby allies. Stop short of the target.
            if(healer && u.Task==Job.Attack)
            {
                var patient=Closest(u,465,true);
                if(patient==null)
                {
                    if(Dist(u.Pos,aim.Pos)>range)Walk(u,aim.Pos);
                    return;
                }
                aim=patient;
                range=reach;
            }
            // A long-distance siege order should not march through a defending army.
            if(u.Task==Job.Attack && (aim is Building||aim==Boss) && Dist(u.Pos,aim.Pos)>range)
            {
                var defender=Closest(u,ranged?reach:125);
                if(defender!=null && defender!=aim && !(defender==Rival&&BossAlive))
                {
                    aim=defender;
                    range=AttackRange(aim,reach,ranged);
                }
            }
            if(Dist(u.Pos,aim.Pos)>range)
            {
                Walk(u,aim.Pos);
                return;
            }
            if(Time<u.reload)return;
            u.reload=Time+(ranged?1.35f:1.1f);
            u.Attack=.36f;
            u.Facing=Sign(aim.Pos.x-u.Pos.x);
            if(healer&&aim.Enemy==u.Enemy)
            {
                aim.HP=Min(aim.MaxHP,aim.HP+16);
                Fx(u.Pos,aim.Pos,1);
                return;
            }
            float power=u.Kind switch
            {
                Role.Scout=>8,Role.Ranger=>40,Role.Worker=>10,Role.King=>30,Role.Knight=>17,Role.Elite=>35,
                Role.Mage=>25,Role.Beast=>5,_=>14
            };
            if(!beast)power*=1+.2f*Side(u.Enemy).upgrades;
            if(ranged)Fx(u.Pos,aim.Pos,u.Kind==Role.Mage?2:0);
            Sound?.Invoke(ranged?Cue.Arrow:Cue.Clash,u.Pos);
            Damage(aim,power,u);
            if(u.Kind==Role.Mage)
                foreach(var other in Units)
                    if(aim!=other&&!other.Sheltered&&other.Active&&other.Enemy!=u.Enemy&&other.Kind!=Role.Beast&&Dist(aim.Pos,other.Pos)<(IsSpecial(u)?CinderRadius:120))
                        Damage(other,power*.5f);
        }

        // The rival spends its own delivered resources. Every order is handled by
        // the same construction, training and gathering ticks as the player's.
        static readonly Site[] Plan={Site.Barracks,Site.House,Site.Barracks,Site.Tower,Site.House,Site.House,Site.House,Site.House};
        static readonly Vector2[] Plots={new(-345,260),new(240,190),new(-305,-300),new(-580,0),
            new(425,300),new(280,520),new(-55,560),new(-340,550)};
        int built;
        // Recommend a force large enough to reach a defended capital together.
        // The army panel still permits a manual attack at any size.
        const int SuggestedSiegeSize=18;
        internal bool SiegeReady(System.Collections.Generic.List<Unit> squad)=>SiegeReady(out _,squad);
        internal bool SiegeReady(out int guards,System.Collections.Generic.List<Unit> squad=null)
        {
            guards=0;
            static bool AvailableTroop(Unit u)=>u.Active&&!u.Enemy&&!u.Sheltered&&u.Task==Job.Idle&&
                u.Target==null&&u.Kind!=Role.Worker&&u.Kind!=Role.Scout&&u.Kind!=Role.Beast;
            static bool Melee(Unit u)=>u.Kind==Role.Knight||u.Kind==Role.Elite||u.Kind==Role.King;
            int melee=0,ranged=0,healers=0;
            foreach(var u in Units)
            {
                if(!AvailableTroop(u))continue;
                if(u.Kind==Role.Healer)healers++;
                else if(Melee(u))melee++;
                else ranged++;
            }
            if(melee<6||ranged<4||healers<1||melee+ranged<12)return false;
            Unit first=null,second=null;
            foreach(var u in Units)
            {
                if(!AvailableTroop(u)||u.Kind==Role.Healer||Dist(u.Pos,Capital.Pos)>750)continue;
                if(Melee(u)){if(melee<=6)continue;melee--;}
                else {if(ranged<=4)continue;ranged--;}
                if(first==null)first=u;
                else {second=u;break;}
            }
            // After a conquest most idle troops can be at the captured castle.
            // Missing home guards must not strand a full army there.
            guards=second!=null?2:first!=null?1:0;
            if(melee+ranged+healers<SuggestedSiegeSize)return false;
            if(squad!=null)
                foreach(var u in Units)
                    if(u!=first&&u!=second&&AvailableTroop(u))squad.Add(u);
            return true;
        }

        void Occupy()
        {
            // The dead hall has already been removed. Invalidate orders before replacing its army.
            foreach(var u in Units)
            {
                if(u.Enemy)u.HP=0;
                else if(u.Target?.Enemy==true)Order(u,Job.Idle);
            }
            foreach(var b in Buildings)if(b.Enemy)b.HP=0;
            Units.RemoveAll(u=>u.Enemy);
            Buildings.RemoveAll(b=>b.Enemy);
            Warlord=null;
            var castle=Place(Site.Castle,Rival.Pos,false);
            castle.Progress=1;
            castle.HP=castle.MaxHP;
            own.wood+=100;
            own.food+=100;
            own.gold+=100;
            Freed++;
            if(Freed==KingdomCount)
            {
                Won=true;
                Result="All kingdoms liberated";
                return;
            }

            rival=new Stock();
            built=raids=0;
            nextThink=Time+1;
            nextRaid=Time+125;
            Rival=Base(NextCapital(),true);
            StartSettlement(Rival);
            if(Freed==KingdomCount-1)SpawnBoss();
            for(int i=0;i<2+Freed;i++)
                Soldier(i==0&&Level!=0?SpecialRole:RaidRoster[i],Rival.Pos+new Vector2(-215,i*70-100),true);
            Supply();
        }
        Vector2 NextCapital()
        {
            // Leave room for the AI's construction plots if the player has already expanded here.
            Vector2 center=Freed==1?Map.Second:Map.Final;
            Vector2 best=center;
            float clearance=0;
            for(int ring=0;ring<=6;ring++)
            for(int x=-ring;x<=ring;x++)
            for(int y=-ring;y<=ring;y++)
            {
                if(Max(Abs(x),Abs(y))!=ring)continue;
                var point=center+new Vector2(x,y)*750;
                if(point.x<900||point.x>EmpireMap.Width-900||point.y<900||point.y>EmpireMap.Height-900)continue;
                if(!Map.CanBuild(point,900))continue;
                float space=float.MaxValue;
                foreach(var b in Buildings)space=Min(space,Dist(b.Pos,point));
                if(space<clearance)continue;
                best=point;
                clearance=space;
                if(space>=1200)return point;
            }
            return best;
        }
        Node RivalDeposit(Resource kind)
        {
            Node best=null;
            float distance=float.MaxValue;
            foreach(var n in Nodes)
            {
                if(n.Kind!=kind||n.Remaining<=0||n.farm!=null||n.isMeat||n.Wildlife!=Catch.None)continue;
                float d=Dist(n.Pos,Rival.Pos);
                if(d<distance){best=n;distance=d;}
            }
            return best;
        }
        // The first two places anchor each wave. Rotate the remaining roles
        // so specialists get turns even while raids are smaller than the roster.
        static readonly Role[][] RaidRosters={
            new[]{Role.Knight,Role.Archer},
            new[]{Role.Knight,Role.Archer,Role.Scout,Role.Healer},
            new[]{Role.Knight,Role.Archer,Role.Elite,Role.Mage,Role.Healer,Role.Scout}
        };
        Role SpecialRole=>Level switch {1=>Role.Scout,2=>Role.Archer,3=>Role.Elite,4=>Role.Mage,_=>Role.Knight};
        public bool IsSpecial(Unit u)=>Level!=0&&u!=null&&u.Enemy&&u.Kind==SpecialRole;
        Role[] RaidRoster=>RaidRosters[Freed];
        readonly int[] reserves=new int[(int)Role.Ranger+1];

        // Cap reinforcement pressure independently of the player's troop cap.
        // Count units on the march and in training as well as the garrison.
        const int RivalArmyLimit=12, RaidLimit=6;
        void RecruitRaiders(Building b)
        {
            int committed=rival.population+rival.queued-WorkerCount(true)-WorkerReservations(true);
            if(committed>=RivalArmyLimit||PopulationError(Role.Knight,true)!=null)return;
            int fewest=int.MaxValue;
            Role? choice=null;
            Price price=default;
            var roster=RaidRoster;
            // Give local troops first claim on recruitment when reserves are tied.
            for(int i=Level==0?0:-1;i<roster.Length;i++)
            {
                var role=i<0?SpecialRole:roster[i];
                if(Level!=0&&i>=0&&role==SpecialRole)continue;
                if(b.Kind==Site.Range&&role!=Role.Archer)continue;
                int count=reserves[(int)role];
                if(count>=fewest||role==Role.Healer&&count>=1)continue;
                // Rival barracks unlock by kingdom. Keep the full resource
                // costs without changing player age or building requirements.
                var cost=Cost(role);
                var recruitCost=new Price(cost.Wood,cost.Food,cost.Gold);
                if(!Enough(rival,recruitCost))continue;
                price=recruitCost;
                choice=role;
                fewest=count;
            }
            if(!choice.HasValue)return;
            var pick=choice.Value;
            Pay(rival,price);
            Queue(b,pick);
            reserves[(int)pick]++;
        }

        void DispatchRaid()
        {
            int limit=Min(RaidLimit,3+raids),remaining=limit;
            bool hasHealer=false;
            void Send(Role role)
            {
                if(remaining==0||role==Role.Healer&&(hasHealer||remaining==limit))return;
                foreach(var u in Units)
                {
                    if(!u.Enemy||!u.Active||u.Sheltered||u.raider||u==Boss||u.Kind!=role)continue;
                    u.raider=true;
                    if(role==Role.Healer)
                    {
                        hasHealer=true;
                        Order(u,Job.Attack,Capital);
                    }
                    remaining--;
                    return;
                }
            }
            var roster=RaidRoster;
            if(Level!=0)Send(SpecialRole);
            while(remaining>0)
            {
                int before=remaining;
                Send(Role.Knight);
                Send(Role.Archer);
                for(int i=0;i<roster.Length-2&&remaining>0;i++)
                    Send(roster[2+(raids+i)%(roster.Length-2)]);
                if(remaining==before)break;
            }
            raids++;
        }

        void Think()
        {
            if(Time<nextThink || !Rival.Active)return;
            nextThink=Time+1;
            int workers=0,wood=0,food=0,gold=0;
            System.Array.Clear(reserves,0,reserves.Length);
            Unit builder=null,spare=null;
            foreach(var u in Units)
            {
                if(!u.Enemy||!u.Active)continue;
                if(!u.raider&&u!=Boss)reserves[(int)u.Kind]++;
                if(u.Kind!=Role.Worker)continue;
                workers++;
                if(u.Task==Job.Idle&&Time>=u.IdleUntil)builder=u;
                if(u.Source==null||u.Source.Remaining<=0)continue;
                int assigned=u.Source.Kind switch
                {
                    Resource.Wood=>++wood,Resource.Food=>++food,_=>++gold
                };
                if(assigned>1&&u.Task==Job.Gather)spare=u;
            }
            // Reassign a duplicate gatherer if all workers are busy when construction becomes affordable.
            if(built<Plan.Length&&Enough(rival,Cost(Plan[built])))builder??=spare;
            if(workers<6 && !Rival.Training.HasValue && PopulationError(Role.Worker,true)==null &&
                Enough(rival,Cost(Role.Worker)))
            {
                Pay(rival,Cost(Role.Worker));
                Queue(Rival,Role.Worker);
            }
            if(builder!=null)
            {
                if(built<Plan.Length && Enough(rival,Cost(Plan[built])))
                {
                    Site kind=Plan[built];
                    Pay(rival,Cost(kind));
                    var site=Place(kind,Map.Snap(Rival.Pos+Plots[built++]),true);
                    Order(builder,Job.Build,site);
                }
                else
                {
                    Resource need=wood==0?Resource.Wood:food==0?Resource.Food:gold==0?Resource.Gold:
                        food<=wood&&food<=gold?Resource.Food:wood<=gold?Resource.Wood:Resource.Gold;
                    var deposit=RivalDeposit(need)??RivalDeposit(Resource.Food)??RivalDeposit(Resource.Wood)??RivalDeposit(Resource.Gold);
                    if(deposit!=null)Collect(builder,deposit);
                }
            }
            foreach(var b in Buildings)
            {
                if(!b.Enemy||!b.Active)continue;
                if(b.Training.HasValue)reserves[(int)b.Training.Value]++;
            }
            foreach(var b in Buildings)
            {
                if(!b.Enemy || !b.Active || !b.Complete || !b.Connected || b.Training.HasValue)continue;
                if(b.Kind!=Site.Barracks&&b.Kind!=Site.Range)continue;
                RecruitRaiders(b);
            }
            // Use surplus after recruitment. The rival pays the same prices as the player.
            if(Rival.Connected)
            {
                if(rival.gold<20&&rival.wood>=150)Trade(Resource.Wood,Resource.Gold,true);
                else if(rival.gold<20&&rival.food>=150)Trade(Resource.Food,Resource.Gold,true);
                else if(rival.food<40&&rival.gold>=150)Trade(Resource.Gold,Resource.Food,true);
                else if(rival.wood<20&&rival.gold>=150)Trade(Resource.Gold,Resource.Wood,true);
                if(rival.age==1&&Enough(rival,NextAgeCost(rival)))
                {
                    Pay(rival,NextAgeCost(rival));
                    rival.age++;
                }
                else if(rival.upgrades<3&&Enough(rival,AttackCost(rival))&&Has(Site.Barracks,true))
                    Upgrade(true);
            }
            if(Time<nextRaid)return;
            // Keep the garrison home during a siege without consuming a raid.
            if(Level>=3&&Closest(Rival,800,threatsOnly:true)!=null)
            {
                nextRaid=Time+5;
                return;
            }
            nextRaid=Time+Max(54,92-6*raids);
            DispatchRaid();
        }
#if UNITY_EDITOR
        public void Stress(int total)
        {
            // Benchmark a sustained full roster. No casualties or new AI queue during sampling.
            nextThink=float.MaxValue;
            while(Units.Count<Min(total,150))
            {
                bool ai=Population>rival.population;
                int i=Units.Count;
                SpawnUnit(i%2==0?Role.Knight:Role.Archer,Capital.Pos+new Vector2((ai?290:-290)+i%9*22,(i%15-7)*35),ai);
            }
            int animal=0,friend=0,enemy=0;
            foreach(var u in Units)
            {
                u.HP=u.MaxHP=10000;
                Order(u,Job.Idle);
                if(u.Kind==Role.Beast)
                {
                    u.Pos=Capital.Pos+new Vector2(animal%15*65-460,animal<15?-210:240);
                    animal++;
                }
                else
                {
                    int idx=u.Enemy?enemy++:friend++;
                    u.Pos=Capital.Pos+new Vector2((u.Enemy?1:-1)*(93+idx%8*53),-157+idx/8*47);
                }
                u.home=u.Pos;
            }
            Capital.HP=Capital.MaxHP=100000;
        }
#endif
    }
}
