using UnityEngine;

namespace LastCaravan
{
    public sealed partial class Journey
    {
        public enum Resource { Wood, Food, Gold }

        public sealed class Node
        {
            public Vector2 Pos;
            public Resource Kind;
            public int Remaining;
        }

        public sealed class Worker
        {
            public Vector2 Pos;
            public Node Target;
            public bool Carrying => load>0;
            public bool Moving;
            public float Gait, Facing=1;
            internal Node source;
            internal int load;
            internal float harvesting;
        }

        public const int FoodCost=2, BarricadeCost=5, BarricadeMax=8;
        public const float GatherRange=350;
        public int Wood, Food;
        public bool Deployed {get; private set;}
        public Vector2 BarricadePos {get; private set;}
        public float BarricadeHP {get; private set;}
        public Node[] Nodes {get; private set;}=System.Array.Empty<Node>();
        public Worker[] Workers {get; private set;}=System.Array.Empty<Worker>();
        public float RaidIn => Mathf.Max(0,nextWave-Time);
        public int RaidNumber => wave+1;
        float RaidAngle => wave*2.4f;
        public Vector2 RaidDirection => new Vector2(Mathf.Cos(RaidAngle),Mathf.Sin(RaidAngle));
        int nextWorker;

        void InitSurvival()
        {
            Food=2;
            nextWave=14;
            Workers=new[]{new Worker(),new Worker()};
            Node Deposit(Resource kind,int x,int y) => new Node {
                Kind=kind, Pos=Grid.Snap(new Vector2(x,y)*WorldScale), Remaining=kind==Resource.Gold?30:18
            };
            Nodes=new[]{
                Deposit(Resource.Wood,252,472),Deposit(Resource.Food,307,443),Deposit(Resource.Gold,145,525),
                Deposit(Resource.Wood,289,299),Deposit(Resource.Food,390,340),Deposit(Resource.Gold,481,285),
                Deposit(Resource.Wood,417,702),Deposit(Resource.Food,526,751),Deposit(Resource.Gold,437,565),
                Deposit(Resource.Wood,610,372),Deposit(Resource.Food,725,555),Deposit(Resource.Gold,777,320),
                Deposit(Resource.Wood,1020,604),Deposit(Resource.Food,1116,700),Deposit(Resource.Gold,1187,594),
                Deposit(Resource.Wood,1245,329),Deposit(Resource.Food,1258,460),Deposit(Resource.Gold,1376,421)
            };
        }

        public void ToggleCamp()
        {
            if(!Minute || Boss || Paused)return;
            if(Deployed){PackCamp();return;}
            Follow();
            Deployed=true;
            nextWorker=0;
            for(int i=0;i<Workers.Length;i++)
            {
                Worker worker=Workers[i];
                worker.Pos=Lead;
                float best=float.MaxValue;
                foreach(var node in Nodes)
                {
                    if(!CanGather(node) || (i==1 && Workers[0].Target==node))continue;
                    float cost=Vector2.Distance(node.Pos,Lead)+(node.Kind==(Resource)i?0:GatherRange);
                    if(cost<best){best=cost;worker.Target=node;}
                }
            }
        }

        void PackCamp()
        {
            Deployed=false;
            BarricadeHP=0;
            foreach(var worker in Workers)
            {
                // Unreturned materials stay at their source, never credited on pack.
                if(worker.Carrying)worker.source.Remaining+=worker.load;
                worker.load=0;
                worker.harvesting=0;
                worker.source=worker.Target=null;
                worker.Moving=false;
            }
        }

        public bool CanGather(Node node) => Deployed && !Paused && node!=null &&
            node.Remaining>0 && Vector2.Distance(node.Pos,Lead)<=GatherRange &&
            System.Array.IndexOf(Nodes,node)>=0;

        public bool Assign(Node node)
        {
            if(!CanGather(node))return false;
            for(int i=0;i<Workers.Length;i++)
                if(Workers[i].Target==null){nextWorker=i;break;}
            Worker worker=Workers[nextWorker];
            worker.Target=node;
            worker.harvesting=0;
            nextWorker=(nextWorker+1)%Workers.Length;
            return true;
        }

        public bool BuildBarricade()
        {
            if(!Deployed || Paused || Wood<BarricadeCost || BarricadeHP>0)return false;
            BarricadePos=Grid.Snap(Lead+RaidDirection*90);
            BarricadeHP=BarricadeMax;
            Wood-=BarricadeCost;
            return true;
        }

        void Gather(float dt)
        {
            foreach(var worker in Workers)
            {
                Node node=worker.Target;
                if(node!=null && node.Remaining<=0)node=worker.Target=null;
                Vector2 goal=worker.Carrying ? Lead : node!=null ? node.Pos :
                    Grid.Snap(Lead+new Vector2(worker==Workers[0]?-36:36,40));
                worker.Moving=Vector2.Distance(worker.Pos,goal)>9 || !Grid.Clear(worker.Pos,goal);
                if(worker.Moving)
                {
                    var next=Grid.Step(worker.Pos,goal);
                    if(Mathf.Abs(next.x-worker.Pos.x)>1)worker.Facing=Mathf.Sign(next.x-worker.Pos.x);
                    worker.Pos=Vector2.MoveTowards(worker.Pos,next,dt*140);
                    worker.Gait+=dt*10;
                }
                else if(worker.Carrying)
                {
                    switch(worker.source.Kind)
                    {
                        case Resource.Wood: Wood+=worker.load; break;
                        case Resource.Food: Food+=worker.load; break;
                        case Resource.Gold: Gold+=worker.load; break;
                    }
                    worker.source=null;
                    worker.load=0;
                }
                else if(node!=null && (worker.harvesting+=dt)>=.75f)
                {
                    worker.harvesting=0;
                    worker.source=node;
                    worker.load=Mathf.Min(node.Remaining,node.Kind==Resource.Gold?5:3);
                    node.Remaining-=worker.load;
                }
            }
        }
    }
}
