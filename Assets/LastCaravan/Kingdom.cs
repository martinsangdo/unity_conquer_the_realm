using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    // World positions and distances are independent of the camera.
    public sealed partial class Kingdom
    {
        public sealed class Unit
        {
            public Vector2 Pos, Home;
            public int Kind;
            public float HP, MaxHP, Gait, Facing=1, Attack, Flash;
            public bool Moving, King, Enemy;
            public bool Active => HP>0;
            public Unit Target;
            internal float reload, rethink;
            internal Vector2 waypoint;
        }

        public readonly TerrainGrid Grid=new TerrainGrid(true,4);
        public readonly List<Unit> Units=new(), Enemies=new();
        public readonly List<Journey.FX> Effects=new();
        public readonly Unit King;
        public Vector2 Lead => King.Pos;
        public Vector2 Destination {get;private set;}
        public bool Moving {get;private set;}
        public float Time {get;private set;}
        public bool Lost, Won, Revived;
        public int Stars => !Won?0:1+(Restores==Buildings.Length?1:0)+(Revived?0:1);
        public readonly Vector2[] Sites={new(266,455),new(218,230),new(380,601),new(656,294),new(1008,320),new(1064,590),new(1056,745),new(1170,269)};
        public readonly bool[] Claimed=new bool[8];
        public readonly int[][] Squads={
            new[]{1,1},new[]{0,0,2},new[]{3,1,0},new[]{4,4,1},
            new[]{2,0,1},new[]{0,0,3},new[]{4,1,1},new[]{2,4,0}
        };
        public readonly Vector2[] Buildings={new(465,278),new(681,493),new(480,755),new(1210,470),new(1250,674)};
        public readonly bool[] Restored=new bool[5];
        public readonly int[] Costs={2,2,2,2,2};
        public int Rescued, Restores, Building=-1;
        public readonly Vector2 Castle;
        int ignored=-1,trained,counterattack;
        float training, towerReload, retreat, recover;
        Unit focus;

        public Kingdom()
        {
            Vector2 World(Vector2 p)=>Grid.Snap(p*Grid.Scale);
            for(int i=0;i<Sites.Length;i++)Sites[i]=World(Sites[i]);
            for(int i=0;i<Buildings.Length;i++)Buildings[i]=World(Buildings[i]);
            Castle=World(new Vector2(1415,404));
            BossPos=World(new Vector2(1478,358));
            Destination=World(new Vector2(231,485));
            King=Spawn(0,Destination);
            King.King=true;
            King.MaxHP=King.HP=5;
        }

        Unit Spawn(int kind,Vector2 point,bool hostile=false)
        {
            float hp=hostile ? kind==2?98:kind==1?29:42 : kind==0?86:kind==4?70:54;
            var u=new Unit{Pos=Grid.Snap(point), Kind=kind, Enemy=hostile, HP=hp, MaxHP=hp};
            u.Home=u.Pos;
            (hostile?Enemies:Units).Add(u);
            return u;
        }

        bool Paused=>Lost || Won || Building>=0;
        public void Stop()
        {
            Moving=false;
            Destination=Lead;
            King.Moving=false;
            focus=null;
        }
        public void Travel(Vector2 point)
        {
            if(Paused || !Grid.Walkable(point))return;
            if(Boss && Vector2.Distance(point,Castle)>535)return;
            if(ignored>=0 && Vector2.Distance(Buildings[ignored],point)<78)ignored=-1;
            Destination=point;
            focus=null;
            Moving=true;
        }
        public void Focus(Unit enemy)
        {
            if(Paused || enemy==null || !enemy.Active || !Enemies.Contains(enemy))return;
            Stop();
            focus=enemy;
        }
        public void Skip()
        {
            if(Building<0)return;
            ignored=Building;
            Building=-1;
        }
        public bool Restore()
        {
            if(Building<0 || Units.Count<=Costs[Building])return false;
            for(int n=0;n<Costs[Building];n++)
            {
                // Leave healthy volunteers, preferring duplicate roles.
                int pick=1;
                float best=-1;
                for(int i=1;i<Units.Count;i++)
                {
                    var u=Units[i];
                    float score=u.HP/u.MaxHP;
                    for(int k=1;k<Units.Count;k++)
                        if(Units[k].Kind==u.Kind && k!=i)score+=2;
                    if(score>best){best=score;pick=i;}
                }
                Units[pick].HP=0;
                Units.RemoveAt(pick);
            }
            Restored[Building]=true;
            if(Building==2)training=Time+35;
            Restores++;
            counterattack=Min(9,Units.Count);
            AttackWave(counterattack);
            Building=-1;
            return true;
        }

        public void Revive()
        {
            if(!Lost || Revived)return;
            Lost=false;
            Revived=true;
            King.HP=King.MaxHP;
            recover=4;
            foreach(var u in Units)u.HP=u.MaxHP;
        }

        readonly bool[] ambushed=new bool[3];
        readonly Vector2[] crossings={new(885,590),new(885,320),new(805,776)};
        public int BridgeStrength(int i)=>ambushed[i]?0:i==0?4:i==1?9:6;
        public Vector2 Bridge(int i)=>crossings[i]*Grid.Scale;

        void Explore()
        {
            if(Vector2.Distance(Lead,Castle)<=85)
            {
                Stop();
                Boss=true;
                nextStrike=Time+3;
                return;
            }
            for(int i=0;i<Sites.Length;i++)
            {
                if(Claimed[i] || Vector2.Distance(Lead,Sites[i])>68 || !Grid.Clear(Lead,Sites[i]))continue;
                Claimed[i]=true;
                Rescued++;
                Stop();
                int slot=0;
                foreach(int kind in Squads[i])
                {
                    Spawn(kind,Sites[i]+Vector2.right*(slot++*36-22));
                }
                int first=Squads[i][0];
                Fx(4,Sites[i],Sites[i]+Vector2.down*105,.95f,first==0?5:first==1?1:first==2?3:first==3?2:4);
                AttackWave(Rescued==1?2:2+Rescued);
                return;
            }
            for(int i=0;i<crossings.Length;i++)
            {
                if(ambushed[i] || Vector2.Distance(Lead,crossings[i]*Grid.Scale)>132)continue;
                Stop();
                AttackWave(BridgeStrength(i));
                ambushed[i]=true;
                return;
            }
            if(ignored>=0 && Vector2.Distance(Lead,Buildings[ignored])>125)ignored=-1;
            if(Enemies.Count>0)return;
            for(int i=0;i<Buildings.Length;i++)
            {
                if(i==ignored || Restored[i] || Vector2.Distance(Lead,Buildings[i])>78 || !Grid.Clear(Lead,Buildings[i]))continue;
                Stop();
                Building=i;
                return;
            }
        }

        public void Tick(float dt)
        {
            while(dt>0 && !Paused)
            {
                float step=Min(1f/30,dt);
                dt-=step;
                Time+=step;
                recover=Max(0,recover-step);
                if(Moving)
                {
                    Walk(King,Destination,Boss?166:70,step);
                    if(Vector2.Distance(Lead,Destination)<1)Stop();
                }
                if(!Boss)Explore();
                if(Building>=0)return;
                if(Restored[2] && trained<4 && Time>=training)
                {
                    Spawn(0,Lead);
                    training=Time+35;
                    trained++;
                }
                Fight(step);
                if(!King.Active){Lost=true;Stop();}
                else if(Boss && BossHP<=0){Won=true;Stop();}
            }
        }
    }
}
