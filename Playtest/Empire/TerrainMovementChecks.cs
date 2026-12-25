using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace LastCaravan
{
    // Compile in the simulation assembly as the console entry point. The partial
    // class exercises real dispatch, combat movement, spacing and collision code.
    public sealed partial class Empire
    {
        static void RequirePosition(EmpireMap map,Vector2 point,string context)
        {
            if(!float.IsFinite(point.x)||!float.IsFinite(point.y)||!map.Walkable(point))
                throw new Exception($"{context}: forbidden position {point.x},{point.y}");
        }

        void CheckSpawns()
        {
            string context=$"L{Level+1} rival {Freed+1}";
            foreach(var b in Buildings)RequirePosition(Map,b.Pos,context+" "+b.Kind);
            foreach(var u in Units)RequirePosition(Map,u.Pos,context+" "+u.Kind);
            foreach(var n in Nodes)RequirePosition(Map,n.Pos,context+" "+n.Kind);
        }

        void CheckConnectivity()
        {
            // Four-neighbor flood fill catches isolated slivers and diagonal-only links.
            const int cols=EmpireMap.Cols,cell=EmpireMap.Cell;
            var remaining=new HashSet<int>();
            for(int i=0;i<cols*EmpireMap.Rows;i++)
                if(Map.Walkable(new Vector2((i%cols+.5f)*cell,(i/cols+.5f)*cell)))remaining.Add(i);
            var queue=new Queue<int>();
            queue.Enqueue((int)Capital.Pos.x/cell+(int)Capital.Pos.y/cell*cols);
            while(queue.Count>0)
            {
                int i=queue.Dequeue();
                if(!remaining.Remove(i))continue;
                queue.Enqueue(i-cols);queue.Enqueue(i+cols);
                if(i%cols>0)queue.Enqueue(i-1);
                if(i%cols<cols-1)queue.Enqueue(i+1);
            }
            if(remaining.Count>0)throw new Exception($"L{Level+1}: {remaining.Count} unreachable cells");
        }

        void CheckDelivery()
        {
            var worker=Units.First(u=>!u.Enemy&&u.Kind==Role.Worker);
            Units.RemoveAll(u=>u!=worker);
            Rival.reload=nextThink=float.PositiveInfinity;
            var ore=Nodes.Where(n=>n.Kind==Resource.Gold&&n.Remaining==1800)
                .OrderByDescending(n=>Dist(Capital.Pos,n.Pos)).First();
            int initial=Gold;
            if(!Gather(worker,ore))throw new Exception(Error);
            for(int i=0;i<8000&&Gold==initial;i++)
            {
                Tick(Fixed);
                RequirePosition(Map,worker.Pos,"Gold delivery");
            }
            if(Gold<=initial)throw new Exception($"L{Level+1}: worker stalled at {worker.Pos.x},{worker.Pos.y}");
        }

        void CheckRoute(Vector2 from,Vector2 goal)
        {
            string context=$"L{Level+1} {from.x},{from.y} -> {goal.x},{goal.y}";
            RequirePosition(Map,from,context);
            RequirePosition(Map,goal,context);
            var p=from;
            for(int i=0;i<8000;i++)
            {
                if(Vector2.Distance(p,goal)<1)return;
                var waypoint=Map.Step(p,goal);
                for(int j=0;j<6;j++)
                {
                    p=Vector2.MoveTowards(p,waypoint,142*Fixed);
                    RequirePosition(Map,p,context);
                    if(p==waypoint)break;
                }
            }
            throw new Exception($"{context}: stalled at {p.x},{p.y}");
        }

        void March(int stage,bool raid)
        {
            for(int i=0;i<stage;i++){Rival.HP=0;Tick(Fixed);}
            CheckSpawns();
            string context=$"L{Level+1} rival {stage+1} {(raid?"raid":"attack")}";
            // Keep the actual resource field. Isolate traversal from defenders,
            // production and captured castles which would divert a raid.
            Units.Clear();
            Buildings.RemoveAll(b=>b!=Capital&&b!=Rival);
            Boss=null;
            nextThink=float.PositiveInfinity;
            var origin=raid?Rival:Capital;
            var target=raid?Capital:Rival;
            target.HP=target.MaxHP=100000;
            target.reload=float.PositiveInfinity;
            var roles=new[]{Role.Knight,Role.Archer,raid?SpecialRole:Role.Elite};
            for(int i=0;i<roles.Length;i++)
            {
                var u=SpawnUnit(roles[i],origin.Pos+new Vector2(raid?-215:215,80*(i-1)),raid);
                if(!raid&&!Attack(u,target))throw new Exception(context+": order rejected");
            }
            if(raid)DispatchRaid();
            if(raid&&Units.Any(u=>!u.raider))throw new Exception(context+": dispatch failed");
            var squad=Units.ToArray();
            Building obstacle=null;
            for(int i=0;i<6000;i++)
            {
                // Add a friendly footprint mid-march, on the knight's approach
                // when legal, to exercise detours after route selection.
                if(i>=20&&i%10==0&&obstacle==null)
                {
                    var p=squad[0].Pos;
                    var waypoint=Map.Step(p,target.Pos);
                    for(int ahead=260;ahead<=660&&obstacle==null;ahead+=100)
                    {
                        var point=Vector2.MoveTowards(p,waypoint,ahead);
                        if(CanPlace(Site.House,point)&&squad.All(u=>Dist(u.Pos,point)>140))
                            obstacle=Place(Site.House,point,raid);
                    }
                }
                Tick(Fixed);
                foreach(var u in squad)RequirePosition(Map,u.Pos,context);
                if(squad.All(u=>u.reload>0&&u.Target==target)&&target.HP<target.MaxHP)
                {
                    if(obstacle==null)throw new Exception(context+": missing obstacle");
                    return;
                }
            }
            foreach(var u in squad)
                if(u.reload==0)Console.WriteLine($"{context}: {u.Kind} stalled at {u.Pos.x},{u.Pos.y}");
            throw new Exception(context+": squad failed to reach target within 300s");
        }

        public static void Main()
        {
            int failures=0;
            void Run(Action test)
            {
                try{test();}
                catch(Exception e){Console.WriteLine(e.Message);failures++;}
            }
            for(int level=0;level<5;level++)
            {
                var game=new Empire(level);
                Run(game.CheckConnectivity);
                Run(game.CheckDelivery);
                foreach(var crossing in game.Map.Crossings)
                {
                    Run(()=>game.CheckRoute(game.Capital.Pos,crossing));
                    Run(()=>game.CheckRoute(crossing,game.Capital.Pos));
                }
                for(int stage=0;stage<KingdomCount;stage++)
                    foreach(bool raid in new[]{false,true})
                        Run(()=>new Empire(level).March(stage,raid));
                Console.WriteLine($"L{level+1}: {game.Map.Crossings.Length*2} crossing routes, 6 marches, {failures} cumulative failures");
            }
            if(failures>0)throw new Exception($"{failures} movement checks failed");
        }
    }
}
