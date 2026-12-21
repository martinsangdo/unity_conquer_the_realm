using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public sealed partial class Kingdom
    {
        public enum Strike { Cone, Slam, Adds, Dive, Storm }
        public Strike Pattern;
        public Vector2 BossPos, DangerPos, DangerDir;
        public readonly Vector2[] Storm=new Vector2[3];
        public float DangerRadius, DangerLength, Warning, Telegraph=2.6f, Fire;
        public bool Boss;
        public float BossHP=8500, BossMax=8500;
        float nextStrike, immunity;
        int strikes;

        void Fx(int kind,Vector2 a,Vector2 b,float duration=.26f,int recruit=0)
        {
            Effects.Add(new Journey.FX{From=a,To=b,Life=duration,Duration=duration,Kind=kind,Recruit=recruit});
        }

        Vector2 encounter;
        public bool Retreating=>!Boss&&Enemies.Count>0&&Vector2.Distance(Lead,encounter)>270;
        // Spread soldiers across the road without pushing the king or crossing obstacles.
        void Separate(float dt)
        {
            for(int i=1;i<Units.Count;i++)
            {
                var u=Units[i];
                if(!u.Active)continue;
                Vector2 push=Vector2.zero;
                for(int j=0;j<Units.Count;j++)
                {
                    if(i==j||!Units[j].Active)continue;
                    var delta=u.Pos-Units[j].Pos;
                    if(delta.sqrMagnitude>=48*48)continue;
                    float d=delta.magnitude;
                    var dir=d<.01f?(i>j?Vector2.right:Vector2.left):delta/d;
                    push+=dir*(48-d);
                }
                var next=u.Pos+Vector2.ClampMagnitude(push*6,105)*dt;
                if(push!=Vector2.zero&&Grid.Clear(u.Pos,next))u.Pos=next;
            }
        }

        void AttackWave(int count)
        {
            encounter=Lead;
            retreat=0;
            for(int i=0;i<count;i++)
            {
                float angle=i*2.4f;
                var p=Lead+new Vector2(Cos(angle),Sin(angle))*(220+12*i);
                p=Grid.Snap(p);
                if(Vector2.Distance(p,Lead)<125)p=Grid.Snap(Lead-(p-Lead).normalized*195);
                Spawn(Rescued<=1?0:i%3,p,true);
            }
        }

        void Walk(Unit u,Vector2 point,float speed,float dt)
        {
            if(u==King || u.rethink<=0 || Vector2.Distance(u.Pos,u.waypoint)<1)
            {
                u.waypoint=Grid.Step(u.Pos,point);
                u.rethink=.14f;
            }
            u.rethink-=dt;
            var next=Vector2.MoveTowards(u.Pos,u.waypoint,speed*dt);
            if(Abs(u.waypoint.x-u.Pos.x)>2)u.Facing=Sign(u.waypoint.x-u.Pos.x);
            u.Moving=next!=u.Pos;
            if(u.Moving)u.Gait+=dt*Clamp(speed*.086f,5,13);
            u.Pos=next;
        }

        void Hit(Unit u,float damage)
        {
            if(u.King)
            {
                if(immunity>0 || recover>0)return;
                immunity=Boss?1.4f:2.3f;
                damage=damage>=1.5f?damage:.5f;
            }
            u.HP=Max(0,u.HP-damage);
            u.Flash=.2f;
        }

        Unit Find(Unit u)
        {
            if(!u.Enemy && focus!=null && focus.Active)return focus;
            Unit best=null;
            float near=float.MaxValue;
            foreach(var other in u.Enemy?Units:Enemies)
            {
                if(!other.Active)continue;
                float d=(u.Pos-other.Pos).sqrMagnitude;
                if(other.King && Units.Count>1)d*=1.6f;
                if(d>=near)continue;
                near=d;
                best=other;
            }
            return best;
        }

        void Act(Unit u,int index,float dt)
        {
            if(!u.Active)return;
            u.Flash=Max(0,u.Flash-dt);
            u.Attack=Max(0,u.Attack-dt);
            u.reload-=dt;
            if(!u.King || !Moving)u.Moving=false;
            bool healer=!u.Enemy && u.Kind==3;
            bool ranged=!u.Enemy && (u.Kind==1 || u.Kind==2);
            if(!u.Enemy && !u.King)
            {
                float angle=index*2.4f;
                u.Home=Lead+new Vector2(Cos(angle),Sin(angle))*(52+19*Sqrt(index));
                if(!Grid.Walkable(u.Home))
                {
                    var axis=(u.Home-Lead).normalized;
                    u.Home=Lead+new Vector2(-axis.y,axis.x)*(58+index*3);
                    if(!Grid.Walkable(u.Home))u.Home=Lead;
                }
            }
            // Defenders leash to the encounter, so moving away can end a battle.
            if(u.Enemy && !Boss && Vector2.Distance(Lead,encounter)>365)
            {
                u.Target=null;
                if(Vector2.Distance(u.Pos,u.Home)>5)Walk(u,u.Home,82,dt);
                return;
            }
            u.Target=Find(u);
            if(healer && u.reload<=0 && (Boss || Enemies.Count>0))
            {
                Unit wounded=null;
                foreach(var ally in Units)
                    if(!ally.King && ally.Active && ally.HP<ally.MaxHP &&
                        (wounded==null || ally.HP<wounded.HP))wounded=ally;
                if(wounded!=null)
                {
                    wounded.HP=Min(wounded.MaxHP,wounded.HP+6);
                    Fx(1,u.Pos,wounded.Pos);
                    u.reload=3;
                    u.Attack=.36f;
                }
            }
            bool retreating=!u.Enemy && Moving && !Boss && (u.Pos-Lead).sqrMagnitude>140*140;
            if(healer || retreating || (u.Target==null && !Boss))
            {
                if(!u.King && Vector2.Distance(u.Pos,u.Home)>4)Walk(u,u.Home,157,dt);
                return;
            }
            Vector2 aim=u.Target!=null?u.Target.Pos:BossPos;
            float range=(ranged?365:54)+(u.Target==null?55:0);
            if(Vector2.Distance(u.Pos,aim)>range || (!ranged&&!Grid.Clear(u.Pos,aim)))
            {
                if(u.King)return;
                // Approach the dragon from separate points along its front arc.
                if(!ranged && u.Target==null)
                {
                    float a=(index*2.4f)%PI+.08f;
                    var flank=aim+new Vector2(Cos(a),Sin(a))*89;
                    if(Grid.Walkable(flank))aim=flank;
                }
                Walk(u,aim,u.Enemy?82:165,dt);
                return;
            }
            u.Facing=Sign(aim.x-u.Pos.x);
            if(u.reload>0)return;
            u.reload=u.Enemy?1.45f:u.Kind==2?1.8f:u.Kind==4?.75f:1.1f;
            u.Attack=.36f;
            if(u.Enemy)
            {
                Hit(u.Target,u.Target.King?.5f:u.Kind==2?7:4);
                return;
            }
            float damage=(u.Kind==4?6:u.Kind==2?9:7)*(Restored[4]?1.25f:1);
            if(ranged || (u.King&&Restored[3]))Fx(u.Kind==1?0:2,u.Pos+Vector2.down*40,aim+Vector2.down*45);
            if(u.King && Restored[3])damage+=10;
            if(u.Target==null)BossHP=Max(0,BossHP-damage);
            else
            {
                Hit(u.Target,damage);
                if(u.Kind==2 || (u.King&&Restored[3]))
                    foreach(var other in Enemies)
                        if(other!=u.Target && (other.Pos-aim).sqrMagnitude<110*110)Hit(other,damage*.65f);
            }
        }

        void Fight(float dt)
        {
            immunity-=dt;
            for(int i=Effects.Count-1;i>=0;i--)
            {
                var f=Effects[i];
                f.Life-=dt;
                if(f.Life<=0)Effects.RemoveAt(i);
                else Effects[i]=f;
            }
            bool battle=Enemies.Count>0;
            if(Boss)Dragon(dt);
            for(int i=0;i<Units.Count;i++)Act(Units[i],i,dt);
            foreach(var e in Enemies)
            {
                Act(e,0,dt);
                if(Restored[1] && towerReload<=Time && Vector2.Distance(e.Pos,Buildings[1])<650)
                {
                    towerReload=Time+.75f;
                    Hit(e,25);
                    Fx(2,Buildings[1],e.Pos);
                }
            }
            Separate(dt);
            for(int i=Enemies.Count-1;i>=0;i--)
                if(!Enemies[i].Active)Enemies.RemoveAt(i);
            if(!battle || Boss || !King.Active)return;
            if(Enemies.Count==0)
            {
                if(counterattack>0)
                {
                    AttackWave(counterattack);
                    counterattack=0;
                }
                foreach(var u in Units)
                    u.HP=Min(u.MaxHP,u.HP+(u.King?.5f:12)+(Restored[0]?1:0));
            }
            else
            {
                retreat=Vector2.Distance(Lead,encounter)>365?retreat+dt:0;
                if(retreat>1.2f)
                {
                    for(int i=Units.Count-1;i>0;i--)
                        if(Units[i].HP<Units[i].MaxHP*.5f)Units.RemoveAt(i);
                    focus=null;
                    Enemies.Clear();
                    counterattack=0;
                    retreat=0;
                }
            }
        }

        public bool Threatened(Vector2 point)
        {
            var delta=point-DangerPos;
            switch(Pattern)
            {
                case Strike.Cone:return delta.magnitude<=DangerLength &&
                    Vector2.Dot(delta,DangerDir)>=Cos(19*Deg2Rad)*delta.magnitude;
                case Strike.Dive:return (delta-DangerDir*Clamp(Vector2.Dot(delta,DangerDir),0,DangerLength)).magnitude<=DangerRadius;
                case Strike.Storm:
                    foreach(var p in Storm)if(Vector2.Distance(point,p)<=DangerRadius)return true;
                    return false;
                case Strike.Slam:return delta.magnitude<=DangerRadius;
                default:return false;
            }
        }

        void Dragon(float dt)
        {
            Fire=Max(0,Fire-dt);
            if(Warning<=0)
            {
                if(Time<nextStrike)return;
                Pattern=(Strike)(strikes++%5);
                DangerDir=(Lead-BossPos).normalized;
                DangerPos=Pattern==Strike.Cone || Pattern==Strike.Dive?BossPos:Lead;
                if(Pattern==Strike.Adds)DangerPos=Grid.Snap(Lead+Vector2.left*180);
                DangerRadius=Pattern==Strike.Dive?83:Pattern==Strike.Slam?154:114;
                DangerLength=Pattern==Strike.Cone?640:850;
                Storm[0]=Lead;
                Storm[1]=Lead+Vector2.right*240;
                Storm[2]=Lead-Vector2.right*240;
                Warning=Telegraph;
                return;
            }
            Warning=Max(0,Warning-dt);
            if(Warning>0)return;
            Fire=.65f;
            nextStrike=Time+4;
            if(Pattern==Strike.Adds)
            {
                for(int i=0;i<3;i++)Spawn(i,DangerPos+Vector2.right*(i*35),true);
            }
            else
                foreach(var u in Units)
                    if(Threatened(u.Pos))Hit(u,u.King?2:5);
        }
    }
}
