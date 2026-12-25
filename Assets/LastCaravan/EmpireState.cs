using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastCaravan
{
    public sealed partial class Empire
    {
        // Version 1. Allocate all objects first so links can point in either direction.
        // The spatial index and short-lived visual effects are rebuilt during play.
        internal void WriteState(BinaryWriter w)
        {
            w.Write(Units.Count);
            w.Write(Buildings.Count);
            w.Write(Nodes.Count);
            void Point(Vector2 p){w.Write(p.x);w.Write(p.y);}
            int Target(Entity e)=>e is Building b ? -2-Buildings.IndexOf(b) : Units.IndexOf(e as Unit);
            w.Write(Time);
            w.Write(MonumentTime);
            w.Write(Upgrades);
            w.Write(Towns);
            w.Write(ProsperousTowns);
            w.Write(accumulated);
            w.Write(supplyCheck);
            w.Write(nextRaid);
            w.Write(nextThink);
            w.Write(raids);
            w.Write(built);
            w.Write(nextFemaleWorker);
            w.Write(Buildings.IndexOf(Capital));
            w.Write(Buildings.IndexOf(Rival));
            w.Write(Units.IndexOf(Scout));
            w.Write(Units.IndexOf(Warlord));
            foreach(var stock in new[]{own,rival})
            {
                w.Write(stock.population);
                w.Write(stock.queued);
                w.Write(stock.limit);
                w.Write(stock.age);
                w.Write(stock.wood);
                w.Write(stock.food);
                w.Write(stock.gold);
            }
            foreach(var u in Units)
            {
                Point(u.Pos);
                w.Write(u.HP);
                w.Write(u.MaxHP);
                w.Write(u.Flash);
                w.Write(u.Enemy);
                w.Write((int)u.Kind);
                w.Write((int)u.Task);
                w.Write(u.Moving);
                w.Write(u.FemaleWorker);
                w.Write(u.Facing);
                w.Write(u.Attack);
                w.Write(u.Gait);
                Point(u.Destination);
                w.Write(Target(u.Target));
                w.Write(Nodes.IndexOf(u.Source));
                w.Write((int)u.Cargo);
                w.Write(u.carryingFruit);
                w.Write(u.Load);
                Point(u.waypoint);
                Point(u.home);
                w.Write(u.reroute);
                w.Write(u.reload);
                w.Write(u.work);
                w.Write(u.raider);
                w.Write(u.Fleeing);
                w.Write(u.Sheltered);
                w.Write(Buildings.IndexOf(u.refuge));
                w.Write(u.safeAt);
                w.Write(u.searchAt);
                Point(u.dangerOrigin);
            }
            foreach(var b in Buildings)
            {
                Point(b.Pos);
                w.Write(b.HP);
                w.Write(b.MaxHP);
                w.Write(b.Flash);
                w.Write(b.Enemy);
                w.Write((int)b.Kind);
                w.Write(b.Capital);
                w.Write(b.Connected);
                w.Write(b.Prosperous);
                w.Write(b.Progress);
                w.Write(b.TrainProgress);
                w.Write(b.Training.HasValue?(int)b.Training.Value:-1);
                w.Write(Buildings.IndexOf(b.Parent));
                w.Write(b.Occupants);
                w.Write(b.reload);
                w.Write(Nodes.IndexOf(b.crop));
            }
            foreach(var n in Nodes)
            {
                Point(n.Pos);
                w.Write((int)n.Kind);
                w.Write(n.Remaining);
                w.Write(Buildings.IndexOf(n.farm));
                w.Write(n.isMeat);
                w.Write((int)n.Wildlife);
                w.Write(n.phase);
                w.Write(n.pondWidth);
            }
            // Optional tail keeps existing first-kingdom saves readable.
            w.Write(Freed);
            w.Write(rival.upgrades);
            // Presence of this extension distinguishes a defeated boss from an old save.
            if(Freed==KingdomCount-1)
            {
                w.Write(castEnd);
                w.Write(shieldEnd);
                w.Write(nextCast);
                Point(BossOrigin);
                Point(BossAim);
            }

        }

        static void Allocate<T>(List<T> list,int count) where T:new()
        {
            if(count<0||count>100000)throw new InvalidDataException();
            for(int i=0;i<count;i++)list.Add(new T());
        }

        internal Empire(BinaryReader r,int level=0,bool legacy=false,bool regional=false)
        {
            Level=level;
            Allocate(Units,r.ReadInt32());
            Allocate(Buildings,r.ReadInt32());
            Allocate(Nodes,r.ReadInt32());
            Vector2 Point()=>new Vector2(r.ReadSingle(),r.ReadSingle());
            T Link<T>(List<T> list,int id) where T:class=>id==-1?null:list[id];
            Entity Target(int id)=>id < -1 ? (Entity)Buildings[-2-id] : Link(Units,id);
            Time=r.ReadSingle();
            MonumentTime=r.ReadSingle();
            own.upgrades=r.ReadInt32();
            Towns=r.ReadInt32();
            ProsperousTowns=r.ReadInt32();
            accumulated=r.ReadSingle();
            supplyCheck=r.ReadSingle();
            nextRaid=r.ReadSingle();
            nextThink=r.ReadSingle();
            raids=r.ReadInt32();
            built=r.ReadInt32();
            nextFemaleWorker=r.ReadBoolean();
            Capital=Link(Buildings,r.ReadInt32());
            Rival=Link(Buildings,r.ReadInt32());
            Scout=Link(Units,r.ReadInt32());
            Warlord=Link(Units,r.ReadInt32());
            foreach(var stock in new[]{own,rival})
            {
                stock.population=r.ReadInt32();
                stock.queued=r.ReadInt32();
                stock.limit=r.ReadInt32();
                stock.age=r.ReadInt32();
                stock.wood=r.ReadInt32();
                stock.food=r.ReadInt32();
                stock.gold=r.ReadInt32();
            }
            foreach(var u in Units)
            {
                u.Pos=Point();
                u.HP=r.ReadSingle();
                u.MaxHP=r.ReadSingle();
                u.Flash=r.ReadSingle();
                u.Enemy=r.ReadBoolean();
                u.Kind=(Role)r.ReadInt32();
                u.Task=(Job)r.ReadInt32();
                u.Moving=r.ReadBoolean();
                u.FemaleWorker=r.ReadBoolean();
                u.Facing=r.ReadSingle();
                u.Attack=r.ReadSingle();
                u.Gait=r.ReadSingle();
                u.Destination=Point();
                u.Target=Target(r.ReadInt32());
                u.Source=Link(Nodes,r.ReadInt32());
                u.Cargo=(Resource)r.ReadInt32();
                u.carryingFruit=r.ReadBoolean();
                u.Load=r.ReadInt32();
                u.waypoint=Point();
                u.home=Point();
                u.reroute=r.ReadSingle();
                u.reload=r.ReadSingle();
                u.work=r.ReadSingle();
                u.raider=r.ReadBoolean();
                u.Fleeing=r.ReadBoolean();
                u.Sheltered=r.ReadBoolean();
                u.refuge=Link(Buildings,r.ReadInt32());
                u.safeAt=r.ReadSingle();
                u.searchAt=r.ReadSingle();
                u.dangerOrigin=Point();
            }
            foreach(var b in Buildings)
            {
                b.Pos=Point();
                b.HP=r.ReadSingle();
                b.MaxHP=r.ReadSingle();
                b.Flash=r.ReadSingle();
                b.Enemy=r.ReadBoolean();
                b.Kind=(Site)r.ReadInt32();
                b.Capital=r.ReadBoolean();
                b.Connected=r.ReadBoolean();
                b.Prosperous=r.ReadBoolean();
                b.Progress=r.ReadSingle();
                b.TrainProgress=r.ReadSingle();
                int training=r.ReadInt32();
                b.Training=training<0?(Role?)null:(Role)training;
                b.Parent=Link(Buildings,r.ReadInt32());
                b.Occupants=r.ReadInt32();
                b.reload=r.ReadSingle();
                b.crop=Link(Nodes,r.ReadInt32());
                NormalizeFarmHealth(b);
            }
            foreach(var n in Nodes)
            {
                n.Pos=Point();
                n.Kind=(Resource)r.ReadInt32();
                n.Remaining=r.ReadInt32();
                n.farm=Link(Buildings,r.ReadInt32());
                n.isMeat=r.ReadBoolean();
                n.Wildlife=(Catch)r.ReadInt32();
                n.phase=r.ReadSingle();
                n.pondWidth=r.ReadSingle();
            }
            if(r.BaseStream.Position<r.BaseStream.Length)
            {
                Freed=r.ReadInt32();
                if(Freed<0||Freed>=KingdomCount)throw new InvalidDataException("Invalid campaign progress");
            }
            if(r.BaseStream.Position<r.BaseStream.Length)
            {
                rival.upgrades=r.ReadInt32();
                if(rival.upgrades<0||rival.upgrades>3)throw new InvalidDataException("Invalid rival upgrades");
            }
            if(Capital==null||Rival==null||Capital==Rival||!Capital.Active||!Rival.Active)
                throw new InvalidDataException("Missing capital");
            Map=new EmpireMap(level,legacy,level!=0&&Capital.Pos==EmpireMap.Home,regional);
            if(Freed==KingdomCount-1)
            {
                if(r.BaseStream.Position==r.BaseStream.Length)SpawnBoss();
                else
                {
                    Boss=Warlord;
                    castEnd=r.ReadSingle();
                    shieldEnd=r.ReadSingle();
                    nextCast=r.ReadSingle();
                    BossOrigin=Point();
                    BossAim=Point();
                }
            }
            Supply(); // Rebuild town membership for saves made with supply routes.
        }
    }
}
