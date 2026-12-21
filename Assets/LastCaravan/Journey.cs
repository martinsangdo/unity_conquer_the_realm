using System.Collections.Generic;
using UnityEngine;

namespace LastCaravan
{
    // Positions are feet in the painted world, independent of camera pan and zoom.
    public sealed partial class Journey
    {
        public sealed class Unit
        {
            public Vector2 Pos, Home;
            public float Gait;
            float stepTime;
            internal Vector2 Offset;
            public int Kind;
            public float HP, MaxHP, Attack, Flash, Facing = 1;
            public bool Active, Moving, Posted, Ranged, Free;
            public Unit Target => Focus != null && Focus.Active ? Focus : null;
            internal bool Ordered, CustomHome;
            internal float Reload;
            internal Unit Focus, SwingTarget;
            internal bool Pending;

            internal void Activate(Vector2 pos, float hp)
            {
                Pos = Home = pos;
                Active = true;
                HP = MaxHP = hp;
            }

            internal void Advance(float dt)
            {
                Attack = Mathf.Max(0, Attack - dt);
                Flash = Mathf.Max(0, Flash - dt);
                Reload -= dt;
                stepTime = dt;
                Moving = false;
            }

            internal void Walk(Vector2 point, float step)
            {
                if (Mathf.Abs(point.x - Pos.x) > 1) Facing = Mathf.Sign(point.x - Pos.x);
                Moving = (Pos - point).sqrMagnitude > 0;
                var next = Vector2.MoveTowards(Pos, point, step);
                // Keep slow escorts walking and fast pursuit poses readable.
                if (Moving) Gait += Mathf.Clamp(Vector2.Distance(Pos, next)*.13f, stepTime*5, stepTime*13);
                Pos = next;
            }
        }

        public struct FX
        {
            public Vector2 From, To;
            public int Kind, Recruit;
            public float Life, Duration;
        }

        public readonly Unit Knight = new Unit(), Wolf = new Unit(), Archer = new Unit(),
                             Healer = new Unit(), Mage = new Unit();
        public readonly List<Unit> Enemies = new List<Unit>();
        public readonly List<FX> Effects = new List<FX>();
        public float Time, Shield, Cooldown, Warning, Fire, HP, MaxHP,
                     BossHP, BossMax = 1650, Speed, BossFlash;
        public int Gold, Rescued, Cage, Choice;
        public bool Won, Lost, Revived, Boss, Perfect, Rescuing, WolfFirst;
        public Vector2 CagePos, BossPos;
        public readonly TerrainGrid Grid;
        public Vector2 Lead, Horse, Destination, Direction = Vector2.right;
        public float LeadX => Lead.x;
        public bool Manual { get; private set; }
        public float HorseGait { get; private set; }
        public float Travelled { get; private set; }
        readonly List<Vector2> trail = new List<Vector2>(128);
        readonly Vector2[] carts = new Vector2[4];
        static readonly float[] Stops = { .125f, .275f, .55f, .715f };
        public static float RescuePoint(int index) => Stops[index];
        public Vector2 Cart(int index) => carts[index];
        const float CartSpacing = 59;
        const float Start = .034f, Finish = .84f;
        static float ClassicRoute(float time) => Mathf.Lerp(Start, Finish, time / 210);
        bool returning;
        public int Region => Time < 70 ? 0 : Time < 174 ? 1 : 2;
        public float Progress => Won ? 1 : Boss ? 1 - .13f * BossHP / BossMax : .87f * Time / 210;
        float power, bellPeriod = 20, nextWave = 9, nextFire, impactDelay, bossStart;
        int wave, eventIndex;
        static readonly float[] Events = { 2, 39, 59, 100, 113, 154, 187, 210 };
        public const int RequiredRescues=4;
        public bool CastleUnlocked => Minute && Rescued>=RequiredRescues;
        public Vector2 Castle => new Vector2(1415,404)*WorldScale;
        public readonly bool Minute;
        public float WorldScale => Grid.Scale;
        public readonly Vector2[] Camps={new(681,493),new(480,755),new(1331,442)};
        public Vector2 CampPos => Camps[0];
        public Vector2 NearestCamp
        {
            get
            {
                var nearest=CampPos;
                foreach(var camp in Camps)
                    if((Lead-camp).sqrMagnitude<(Lead-nearest).sqrMagnitude)nearest=camp;
                return nearest;
            }
        }
        public const int HireCost=10, HireLimit=6;
        public readonly List<Unit> Recruits = new List<Unit>(HireLimit+2);
        public int Hired { get; private set; }
        public bool AtCamp => Minute && Vector2.Distance(Lead,NearestCamp)<=44;

        public bool Hire(bool archer)
        {
            if(!(AtCamp || Deployed) || Boss || Paused || Food<FoodCost || Gold<HireCost || Hired>=HireLimit)return false;
            AddEscort(archer,Deployed?Lead:NearestCamp,false);
            Food-=FoodCost;
            Gold-=HireCost;
            Hired++;
            return true;
        }

        void AddEscort(bool archer,Vector2 origin,bool free)
        {
            int slot=Recruits.Count;
            var recruit=new Unit { Ranged=archer, Free=free };
            // Pair the escorts on opposite sides of the convoy, front to rear.
            recruit.Offset=new Vector2(38-65*(slot/2),slot%2==0?68:-68);
            recruit.Activate(Grid.Snap(origin),5);
            Recruits.Add(recruit);
        }

        Vector2 Formation(Unit h)
        {
            Vector2 normal=new Vector2(-Direction.y,Direction.x);
            return Lead+Direction*h.Offset.x+normal*h.Offset.y;
        }
        public readonly Vector2[] Sites = { new(270,452), new(380,601), new(1210,470), new(218,230), new(1250,674), new(1170,269) };
        public readonly bool[] Seen = { true, true, true, true, true, true };
        public readonly bool[] Claimed = new bool[6];
        readonly Unit[] passengers = new Unit[3];
        int passengerCount;
        public Unit PassengerAt(int index) => index >= 1 && index <= passengerCount ? passengers[index-1] : null;

        public Journey(int training = 0, int armor = 0, bool minute = false)
        {
            Minute = minute;
            Grid = new TerrainGrid(minute);
            for(int i=0;i<Camps.Length;i++)Camps[i]*=WorldScale;
            for(int i=0;i<Sites.Length;i++)Sites[i]*=WorldScale;
            power = 1 + .05f * training;
            MaxHP = HP = 6 + armor;
            Lead = Destination = Grid.Snap(WorldScale*TerrainGrid.Road(Start));
            BossPos = Grid.Snap(WorldScale*(Minute?new Vector2(1480,350):TerrainGrid.Road(.967f)));
            for (int i=3; i>=0; --i)
            {
                carts[i] = Grid.Snap(Lead + Vector2.left * CartSpacing * i);
                trail.Add(carts[i]);
            }
            Horse = Grid.Snap(WorldScale*TerrainGrid.Road(Start + .03f));
            Knight.Activate(Grid.Snap(Lead + new Vector2(92, 44)), 5);
            if(Minute) InitSurvival();
        }

        public void Choose(int option)
        {
            if (Choice == 0 || Won || Lost || option < 0 || option > (Choice == 1 ? 2 : 1)) return;
            if (Choice == 1)
            {
                if (option == 0) power *= 1.25f;
                if (option == 1) HP = Mathf.Min(MaxHP, HP + 2);
                if (option == 2) bellPeriod -= 4;
            }
            else if (Choice == 2) WolfFirst = option == 1;
            else if (option == 0) HP = Mathf.Min(MaxHP, HP + 3);
            else power *= 1.15f;
            Choice = 0;
        }

        bool Paused => Choice != 0 || Lost || Won;
        public enum Route { Road, Forest, South }
        const float ForestSpeed=102;
        public bool CrossesRiver(Vector2 target) =>
            (Lead.x<757*WorldScale && target.x>1008*WorldScale) ||
            (target.x<757*WorldScale && Lead.x>1008*WorldScale);
        public bool ForestRoute { get; private set; }
        public bool Ambushed { get; private set; }
        public bool AmbushWarning => Minute && !Ambushed && Lead.y<420*WorldScale && Lead.y>220*WorldScale && Lead.x>=575*WorldScale && Lead.x<=1195*WorldScale;
        List<Vector2> crossing;
        int leg;

        public List<Vector2> PreviewVia(Vector2 target,Route route)
        {
            if(!CrossesRiver(target))return Grid.Path(Lead,target);
            var points=new List<Vector2>{Lead};
            void Append(Vector2 point)
            {
                var segment=Grid.Path(points[points.Count-1],point);
                for(int i=1;i<segment.Count;i++)points.Add(segment[i]);
            }
            bool east=target.x>Lead.x;
            if(route!=Route.Road)
            {
                var line=route==Route.Forest?TerrainGrid.Forest:TerrainGrid.South;
                // Enter through the forest gate unless already on the shortcut.
                int start=east?0:line.Length-1;
                int step=east?1:-1;
                if(route==Route.Forest?Lead.y<405*WorldScale:Lead.y>640*WorldScale)
                    while(start+step>=0 && start+step<line.Length &&
                        (Lead.x-line[start].x*WorldScale)*step>0 && Grid.Clear(Lead,line[start+step]*WorldScale))start+=step;
                for(int i=start;i>=0 && i<line.Length;i+=step)
                {
                    if((line[i].x*WorldScale-target.x)*step>0 && Grid.Clear(points[points.Count-1],target))break;
                    Append(line[i]*WorldScale);
                }
            }
            else
            {
                Vector2 bridge=new(885,590);
                if(east)Append(CampPos);
                Append(bridge*WorldScale);
                if(!east)Append(CampPos);
            }
            Append(target);
            return points;
        }

        public float SecondsVia(Vector2 target,Route route)
        {
            var path=PreviewVia(target,route);
            float length=0;
            for(int i=1;i<path.Count;i++)length+=Vector2.Distance(path[i-1],path[i]);
            return length/(route==Route.Forest && CrossesRiver(target)?ForestSpeed:65);
        }

        public void TravelVia(Vector2 target,Route route)
        {
            if(!Minute || Paused || Boss || !Grid.Walkable(target))return;
            Travel(target);
            if(!CrossesRiver(target))return;
            crossing=PreviewVia(target,route);
            leg=1;
            ForestRoute=route==Route.Forest;
        }

        void CheckAmbush()
        {
            if(Ambushed || Lead.y<298*WorldScale || Lead.y>342*WorldScale || Lead.x<757*WorldScale || Lead.x>1008*WorldScale)return;
            Ambushed=true;
            Spawn(1,Lead+Vector2.right*116);
            Spawn(1,Lead+Vector2.left*116);
            Spawn(0,Lead-Direction*172);
        }

        public void Travel(Vector2 point)
        {
            if (Paused || Boss || Rescuing || (Minute&&!Grid.Walkable(point))) return;
            if(Deployed)PackCamp();
            crossing=null;
            ForestRoute=false;
            Destination = Grid.Snap(point);
            Manual = true;
            returning = false;
        }

        public void Follow()
        {
            crossing=null;
            ForestRoute=false;
            Manual = false;
            if (Minute)
            {
                Destination = Lead;
                return;
            }
            returning = true;
            Destination = Grid.Snap(WorldScale*TerrainGrid.Road(ClassicRoute(Time)));
        }

        // Follow the leader's actual footprints, including off-road detours. A small
        // sample distance keeps curves smooth without storing a frame-by-frame history.
        void Trail()
        {
            // Keep the exact turn when downsampling the trail would cut a blocked corner.
            if (!Grid.Clear(trail[trail.Count-1],Lead)) trail.Add(carts[0]);
            carts[0] = Lead;
            if ((Lead - trail[trail.Count-1]).sqrMagnitude >= 4) trail.Add(Lead);
            Vector2 last=Lead;
            float behind=0;
            int cart=1;
            for (int i=trail.Count-1; i>=0; --i)
            {
                Vector2 p=trail[i];
                float length=Vector2.Distance(last,p);
                if (length < .00001f) continue;
                while (behind+length >= cart*CartSpacing)
                {
                    carts[cart]=Vector2.Lerp(last,p,(cart*CartSpacing-behind)/length);
                    if (++cart>3)
                    {
                        if(i>0)trail.RemoveRange(0,i);
                        return;
                    }
                }
                behind+=length;
                last=p;
            }
            for(;cart<4;cart++)carts[cart]=last;
        }

        void MoveCaravan(float dt)
        {
            Speed = 0;
            if(Boss)return;
            if(Minute && !Manual)
            {
                MoveHorse(dt);
                return;
            }
            if (!Manual && !returning)
                Destination=Grid.Snap(WorldScale*TerrainGrid.Road(ClassicRoute(Time)));
            bool via=crossing!=null && leg<crossing.Count;
            Vector2 next=via?crossing[leg]:Grid.Step(Lead,Destination);
            float speed=ForestRoute ? ForestSpeed : Manual || returning ? 65 : 18;
            Vector2 previous=Lead;
            Lead=Vector2.MoveTowards(Lead,next,speed*dt);
            float delta=Vector2.Distance(previous,Lead);
            if(delta>.00001f)
            {
                Speed=delta/dt;
                Travelled+=delta;
                HorseGait+=Mathf.Clamp(delta*.21f,dt*6,dt*12);
                if(delta>.0001f)
                {
                    Vector2 tangent=(Lead-previous)/delta;
                    float turn=Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg;
                    float angle=Mathf.Atan2(Direction.y,Direction.x)*Mathf.Rad2Deg;
                    angle=Mathf.MoveTowardsAngle(angle,turn,dt*320)*Mathf.Deg2Rad;
                    Direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                }
                Trail();
            }
            MoveHorse(dt);
            if(Minute)CheckAmbush();
            if(via)
            {
                if(Lead==next)leg++;
                if(leg<crossing.Count)return;
            }
            if((Lead-Destination).sqrMagnitude<.25f)
            {
                if (Manual) Follow();
                else returning=false;
            }
        }

        void MoveHorse(float dt)
        {
            Vector2 hitch=Lead+Direction*51;
            if(Minute)
            {
                for(int length=45; length>=0 && !Grid.Clear(Lead,hitch); length-=5)
                    hitch=Lead+Direction*length;
                if(!Grid.Clear(Horse,hitch)) hitch=Lead;
            }
            else hitch=Grid.Snap(hitch);
            Horse=Vector2.MoveTowards(Horse,Grid.Step(Horse,hitch),dt*208);
        }

        public void Tap(Vector2 point)
        {
            if (Paused) return;
            if (Cage>0 && (point-CagePos).sqrMagnitude<34*34)
            {
                if (Manual) Follow();
                Rescuing=true;
                Knight.Focus=null;
                Knight.Ordered=false;
                return;
            }
            Unit hit=Closest(point,42);
            if(hit==null) Travel(point);
            else
            {
                Knight.Focus=hit;
                Knight.Ordered=false;
            }
        }

        public enum Order { Defend, Attack, Regroup }
        public Order Command { get; private set; }

        bool Member(Unit h) => h != null && h.Active && (h==Knight || h==Wolf || h==Archer || h==Healer || h==Mage || Recruits.Contains(h));

        public void SetOrder(Order order)
        {
            if (!Minute || Paused) return;
            Command=order;
            ResetOrder(Knight);
            ResetOrder(Wolf);
            ResetOrder(Archer);
            ResetOrder(Healer);
            ResetOrder(Mage);
            foreach(var recruit in Recruits) ResetOrder(recruit);
        }

        void ResetOrder(Unit h)
        {
            h.Focus=null;
            if(Command==Order.Regroup) h.Posted=h.Ordered=false;
        }

        public void Post(Unit h,Vector2 point)
        {
            if(!Minute || Paused || !Member(h)) return;
            h.Home=Grid.Snap(point);
            h.Posted=h.Ordered=true;
            h.Focus=null;
        }

        public void Focus(Unit h,Unit enemy)
        {
            if(!Minute || Paused || !Member(h) || enemy==null || !enemy.Active || !Enemies.Contains(enemy))return;
            h.Focus=enemy;
            h.Ordered=false;
        }

        public void Guard(int hero,Vector2 point)
        {
            Unit h=hero==0 ? Knight : Wolf;
            if (Paused || !h.Active) return;
            if(Minute){Post(h,point);return;}
            h.Home=Grid.Snap(point);
            h.Offset=h.Home-Lead;
            h.Ordered=h.CustomHome=true;
            h.Focus=null;
        }

        public void Rally()
        {
            if (Paused || Cooldown > 0 || Rescued == 0) return;
            Shield = 3;
            Cooldown = bellPeriod;
            Perfect = false;
        }

        public void Revive()
        {
            if (!Lost || Revived) return;
            Revived = true;
            Lost = false;
            HP = MaxHP * .5f;
            Shield = 5;
            Cooldown = 5;
            Perfect = false;
        }

        public void Tick(float dt)
        {
            // Substep so movement, shield timing and spawn events stay consistent at low frame rates.
            while (dt > 0 && !Paused)
            {
                float step = Mathf.Min(dt, 1f / 60);
                Step(step);
                dt -= step;
            }
        }

        void Explore()
        {
            for (int i=0; i<Sites.Length; i++)
            {
                if (Claimed[i]) continue;
                float distance = Vector2.Distance(Lead,Sites[i]);
                if (distance > 42 || !Grid.Clear(Lead,Sites[i])) continue;
                Claimed[i] = true;
                CagePos = Sites[i];
                Cage = i switch { 0=>1, 1=>2, 2=>4, 3=>3, 4=>5, _=>1 };
                Board(i>=4);
                Spawn(0, Lead + Direction * 150);
            }
        }

        void Step(float dt)
        {
            // A detour cannot skip a cage or start a boss fight off-screen.
            if (Minute) Time += dt;
            else if (!Manual && !returning && Cage == 0) Time += dt;
            MoveCaravan(dt);
            if (Minute)
            {
                if(!Boss)
                {
                    Explore();
                    if(Deployed) Gather(dt);
                    if(CastleUnlocked && Vector2.Distance(Lead,Castle)<=35)
                    {
                        Follow();
                        Speed=0;
                        SetOrder(Order.Regroup);
                        foreach(var enemy in Enemies)enemy.Active=false;
                        Enemies.Clear();
                        if(Deployed)PackCamp();
                        Boss=true;
                        BossHP=BossMax=2200+Hired*130;
                        bossStart=Time;
                        nextFire=Time+6;
                        Cooldown=0;
                    }
                }
            }
            else if (eventIndex < Events.Length && Time >= Events[eventIndex])
            {
                switch (eventIndex++)
                {
                    case 0: Rescue(1); break;
                    case 1: Rescue(2); break;
                    case 2: Choice = 1; return;
                    case 3: Choice = 2; return;
                    case 4: Rescue(WolfFirst ? 4 : 3); break;
                    case 5: Rescue(WolfFirst ? 3 : 4); break;
                    case 6: Choice = 3; return;
                    case 7:
                        Boss = true;
                        BossHP = BossMax;
                        bossStart = Time;
                        nextFire = Time + 6;
                        Cooldown = 0;
                        break;
                }
            }

            Shield = Mathf.Max(0, Shield - dt);
            Cooldown = Mathf.Max(0, Cooldown - dt);
            Fire = Mathf.Max(0, Fire - dt);
            BossFlash = Mathf.Max(0, BossFlash - dt);
            impactDelay -= dt;
            for (int i = Effects.Count - 1; i >= 0; i--)
            {
                FX fx = Effects[i];
                fx.Life -= dt;
                if (fx.Life <= 0) Effects.RemoveAt(i);
                else Effects[i] = fx;
            }

            if (Time >= nextWave && (Minute ? !Boss : Time < 202) && Cage == 0)
            {
                SpawnWave();
                nextWave = Time + (Minute ? Mathf.Max(8,14-wave*.65f) : Time < 75 ? 8 : Time < 150 ? 7 : 6);
            }
            Fighter(Knight, dt);
            if (Wolf.Active) Fighter(Wolf, dt);
            for (int i=1; i<=passengerCount; i++) Passenger(PassengerAt(i), i, dt);
            foreach(var recruit in Recruits)
            {
                if(recruit.Ranged) Passenger(recruit,0,dt);
                else Fighter(recruit,dt);
            }
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                Unit enemy = Enemies[i];
                if (!enemy.Active) Enemies.RemoveAt(i);
                else if (Cage == 0 || (Rescuing && !returning)) AttackCart(enemy, dt);
            }

            if (Boss)
            {
                Warning = nextFire - Time;
                if (Warning > 2.5f) Warning = 0;
                else if (Warning <= 0)
                {
                    Fire = .95f;
                    Perfect = Shield >= 2.3f && Shield <= 3 && Cooldown > 10;
                    if (Perfect) HurtBoss(115);
                    if (Shield <= 0 && BossHP > 0) HP -= Minute ? 5 : 4;
                    nextFire = Time + 22;
                    Warning = 0;
                }
                if (BossHP <= 0) { Won = true; Gold += 80; }
            }
            HP = Mathf.Max(0, HP);
            Lost = HP <= 0 && !Won;
        }

        void Rescue(int type)
        {
            Cage = type;
            Rescuing = false;
            CagePos=Grid.Snap(WorldScale*TerrainGrid.Road(RescuePoint(Rescued)));
            Spawn(0,CagePos+new Vector2(-54,-14));
            Spawn(type==1?0:2,CagePos+new Vector2(56,18));
        }

        void Board(bool escort=false)
        {
            if(escort)AddEscort(Cage==1,CagePos,true);
            else
            {
                Unit ally = Cage == 1 ? Archer : Cage == 2 ? Healer : Cage == 3 ? Mage : Wolf;
                ally.Activate(CagePos, 4);
                if (ally != Wolf) passengers[passengerCount++] = ally;
            }
            Effect(4, CagePos, CagePos + Vector2.down * 86, .8f);
            Gold += 10;
            Rescued++;
            Cage = 0;
            Rescuing = false;
            if (!Minute && Rescued == 1) Spawn(0, Lead+new Vector2(222,-36));
        }

        void SpawnWave()
        {
            int count = Time < 45 ? 2 : Time < 115 ? 3 : 4;
            if (Minute)
            {
                count=Mathf.Min(7,3+wave);
            }
            for (int i = 0; i < count; i++)
            {
                bool rear = !Minute && Time > 72 && wave % 3 == 1 && i == 0;
                int kind = Time < 22 ? 0 : Time < 52 ? (i + wave) % 2 : (wave + i) % 3;
                float angle=Minute ? RaidAngle+(i==0?0:i%2==1?.38f*i:-.38f*i) : wave*.83f+i*1.55f;
                Vector2 radial=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var where=rear?Rear-Direction*128:Lead+radial*(221+i*16);
                // A spawn near a map edge should not materialize on a passenger.
                for(int retry=0;retry<6;retry++)
                {
                    where=Grid.Snap(where);
                    if(Vector2.Distance(where,NearestCart(where))>95)break;
                    radial=new Vector2(-radial.y,radial.x);
                    where=Lead+radial*250;
                }
                Spawn(kind,where);
            }
            wave++;
        }

        int LastCart => passengerCount;
        Vector2 Rear => Cart(LastCart);
        Vector2 NearestCart(Vector2 p)
        {
            Vector2 best=Horse;
            for(int i=0;i<=LastCart;i++)
                if ((p-Cart(i)).sqrMagnitude<(p-best).sqrMagnitude)best=Cart(i);
            return best;
        }

        void Spawn(int type,Vector2 p)
        {
            var enemy=new Unit { Kind=type,Facing=p.x<Lead.x?1:-1 };
            enemy.Activate(Grid.Snap(p),type==2?46:type==1?16:20);
            Enemies.Add(enemy);
        }

        Unit RaidTarget(Unit enemy)
        {
            Unit victim=Archer.Active ? Archer : Healer.Active ? Healer : null;
            if (Healer.Active && Vector2.Distance(enemy.Pos,Healer.Pos)<Vector2.Distance(enemy.Pos,victim.Pos))
                victim=Healer;
            Unit guard=Knight;
            if(Wolf.Active && Vector2.Distance(Wolf.Pos,enemy.Pos)<Vector2.Distance(Knight.Pos,enemy.Pos)) guard=Wolf;
            foreach(var recruit in Recruits)
            {
                float distance=Vector2.Distance(enemy.Pos,recruit.Pos);
                if(recruit.Ranged)
                {
                    if(victim==null || distance<Vector2.Distance(enemy.Pos,victim.Pos))victim=recruit;
                }
                else if(distance<Vector2.Distance(enemy.Pos,guard.Pos)) guard=recruit;
            }
            if(victim==null && Recruits.Count==0)return null;
            if(Vector2.Distance(enemy.Pos,guard.Pos)<66 && Grid.Clear(enemy.Pos,guard.Pos))return guard;
            return victim;
        }

        void AttackCart(Unit enemy,float dt)
        {
            enemy.Advance(dt);
            if(Minute) enemy.Focus=RaidTarget(enemy);
            Vector2 aim=enemy.Target!=null?enemy.Target.Pos:NearestCart(enemy.Pos);
            float dist=Vector2.Distance(enemy.Pos,aim);
            if(enemy.Pending && enemy.Attack<.20f)
            {
                enemy.Pending=false;
                if(dist<49 && Shield<=0 && impactDelay<=0)
                {
                    if(Minute && enemy.Target!=null) enemy.Target.Flash=.23f;
                    if(Minute && (enemy.Target==Knight || enemy.Target==Wolf || (enemy.Target!=null && !enemy.Target.Ranged && Recruits.Contains(enemy.Target)))) return;
                    float damage=Minute && enemy.Target!=null ? 2f : enemy.Kind==2?1:.5f;
                    float blocked=Mathf.Min(BarricadeHP,damage);
                    BarricadeHP-=blocked;
                    HP-=damage-blocked;
                    impactDelay=1;
                }
            }
            if(enemy.Attack>0)return;
            if(dist>36 || !Grid.Clear(enemy.Pos,aim))
                enemy.Walk(Grid.Step(enemy.Pos,aim),(enemy.Kind==1?58:enemy.Kind==2?29:41)*dt*(Minute?1.65f:1));
            else if(enemy.Reload<=0)
            {
                enemy.Attack=.36f;
                enemy.Pending=true;
                enemy.Facing=aim.x<enemy.Pos.x?-1:1;
                enemy.Reload=2.4f;
            }
        }

        Unit Closest(Vector2 point,float radius)
        {
            Unit best=null;
            foreach(Unit e in Enemies)
            {
                if(!e.Active)continue;
                float distance=Vector2.Distance(e.Pos,point);
                if(distance>=radius)continue;
                best=e;
                radius=distance;
            }
            return best;
        }

        void Fighter(Unit h,float dt)
        {
            h.Advance(dt);
            bool knight=h!=Wolf;
            float speed=knight?137:156;
            Vector2 normal=new Vector2(-Direction.y,Direction.x);
            Vector2 post=knight ? Horse+Direction*41+normal*44 : Rear-normal*54;
            if(Minute && !knight)post=Lead-normal*80;
            if(knight && h!=Knight)post=Formation(h);
            if(!h.Posted) h.Home=Grid.Snap(h.CustomHome?Lead+h.Offset:post);
            if(!Minute && Shield>0)
            {
                h.Pending=false;
                h.Attack=0;
                var rally=Grid.Snap(Lead+new Vector2(knight?36:-30,56));
                h.Walk(Grid.Step(h.Pos,rally),dt*325);
                return;
            }

            if(h.Pending && h.Attack<.20f)
            {
                h.Pending=false;
                Unit hit=h.SwingTarget;
                if(hit==null ? Boss && Vector2.Distance(h.Pos,BossPos)<105 :
                   hit.Active && Vector2.Distance(h.Pos,hit.Pos)<60)
                    Damage(hit,knight?11:9);
            }
            if(h.Attack>0)return;
            bool rescue=Rescuing && knight && !returning;
            if(h.Ordered && !rescue)
            {
                h.Walk(Grid.Step(h.Pos,h.Home),dt*speed);
                h.Ordered=Vector2.Distance(h.Pos,h.Home)>1;
                return;
            }

            Unit target=h.Focus!=null && h.Focus.Active ? h.Focus :
                Minute ? Command==Order.Attack ? Closest(h.Pos,420) : Closest(h.Home,h.Posted?104:75) :
                rescue ? Closest(CagePos,120) : Cage!=0 && (!Rescuing || returning) ?
                null : Closest(h.Pos,139);
            if(target==null && rescue)
            {
                h.Walk(Grid.Step(h.Pos,CagePos),dt*speed);
                if(Vector2.Distance(h.Pos,CagePos)<18)Board();
                return;
            }
            if(target==null && (!Boss || Time<bossStart+1))
            {
                h.Walk(Grid.Step(h.Pos,h.Home),dt*speed);
                if(!h.Moving)h.Facing=Direction.x>=0?1:-1;
                return;
            }
            Vector2 aim=target==null ? BossPos : target.Pos;
            if(Vector2.Distance(h.Pos,aim)>(target==null?86:41) ||
                (target!=null&&!Grid.Clear(h.Pos,aim)))
            {
                h.Walk(Grid.Step(h.Pos,aim),speed*dt);
                return;
            }
            h.Facing=aim.x>=h.Pos.x?1:-1;
            if(h.Reload>0)return;
            h.SwingTarget=target;
            h.Pending=true;
            h.Attack=.36f;
            h.Reload=knight?.78f:.67f;
        }

        void Passenger(Unit h,int index,float dt)
        {
            if(!h.Active)return;
            h.Advance(dt);
            if(!h.Posted) h.Home=h.Ranged?Grid.Snap(Formation(h)):Cart(index);
            if(Vector2.Distance(h.Pos,h.Home)>3)
            {
                h.Walk(Grid.Step(h.Pos,h.Home),dt*210);
                if(!h.Ranged)return;
            }
            else h.Pos=h.Home;
            bool bow=h==Archer || h.Ranged;
            if(Cage!=0 && (!Rescuing || returning)){h.Facing=1;return;}
            float range=h.Ranged && Command==Order.Attack ? 420 : 358;
            Unit target=h.Target!=null && Vector2.Distance(h.Pos,h.Target.Pos)<range?h.Target:Closest(h.Pos,range);
            if(target==null && !Boss){h.Facing=1;return;}
            Vector2 aim=target==null?BossPos+Vector2.down*82:target.Pos+Vector2.down*25;
            h.Facing=aim.x>h.Pos.x?1:-1;
            if(h.Reload>0)return;
            if(h==Healer)
            {
                if(HP<MaxHP && HP>0)HP=Mathf.Min(MaxHP,HP+.5f);
                h.Reload=8;
                aim=Knight.Pos+Vector2.down*36;
            }
            else
            {
                h.Reload=(bow?1:1.45f)*(Shield>0?.55f:1);
                Damage(target,bow?10:14);
                if(h==Mage && target!=null)
                    foreach(Unit e in Enemies)
                        if(e!=target && e.Active && Vector2.Distance(e.Pos,target.Pos)<63)Damage(e,8);
            }
            h.Attack=.36f;
            Effect(bow?0:h==Healer?1:2,h.Pos+Vector2.down*53,aim,.25f);
        }

        void Damage(Unit target, float amount)
        {
            if (target == null) { HurtBoss(amount * power); return; }
            target.HP -= amount * power;
            target.Flash = .15f;
            if (target.HP > 0) return;
            target.Active = false;
            Gold += 3;
            Effect(3, target.Pos + Vector2.down * 28, new Vector2(1480, 50), .5f);
        }

        void HurtBoss(float amount)
        {
            BossHP = Mathf.Max(0, BossHP - amount);
            BossFlash = .13f;
        }

        void Effect(int kind, Vector2 from, Vector2 to, float duration)
        {
            Effects.Add(new FX { Kind = kind, Recruit = Cage, From = from, To = to, Duration = duration, Life = duration });
        }
    }
}
