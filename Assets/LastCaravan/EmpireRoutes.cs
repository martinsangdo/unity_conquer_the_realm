using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    // Shared by all units on one immutable terrain grid.
    internal sealed class EmpireRoutes
    {
        readonly bool[] open;
        readonly int cols,rows,size;
        readonly int[] heap,index,cost,score,parent,seen;
        int count,stamp;
        // Keep recently used corridors for groups and repeated movement ticks.
        // Each path runs backwards from the destination to the search origin.
        const int Slots=16,Capacity=1024;
        readonly int[] paths=new int[Slots*Capacity],length=new int[Slots];
        int slot;

        public EmpireRoutes(bool[] open,int cols,int rows,int cellSize)
        {
            this.open=open;
            this.cols=cols;
            this.rows=rows;
            size=cellSize;
            int n=open.Length;
            heap=new int[n];
            index=new int[n];
            cost=new int[n];
            score=new int[n];
            parent=new int[n];
            seen=new int[n];
        }

        int Cell(Vector2 p)=>(int)(p.x/size)+(int)(p.y/size)*cols;
        Vector2 Center(int id)=>new((id%cols+.5f)*size,(id/cols+.5f)*size);

        // Compare distances to the next grid lines without division. When the
        // segment passes through a corner, both side cells must also be open.
        bool Clear(Vector2 a,Vector2 b)
        {
            int x=(int)(a.x/size),y=(int)(a.y/size);
            int tx=(int)(b.x/size),ty=(int)(b.y/size);
            int sx=x<tx?1:-1,sy=y<ty?1:-1;
            double dx=Abs(b.x-a.x),dy=Abs(b.y-a.y);
            while(x!=tx||y!=ty)
            {
                double horizontal=x==tx?double.PositiveInfinity:((sx>0?x+1:x)*size-(double)a.x)*sx*dy;
                double vertical=y==ty?double.PositiveInfinity:((sy>0?y+1:y)*size-(double)a.y)*sy*dx;
                if(horizontal==vertical&&(!open[x+sx+y*cols]||!open[x+(y+sy)*cols]))return false;
                if(horizontal<=vertical)x+=sx;
                if(vertical<=horizontal)y+=sy;
                if(!open[x+y*cols])return false;
            }
            return true;
        }

        public Vector2 Step(Vector2 from,Vector2 goal)
        {
            if(Clear(from,goal))return goal;
            int start=Cell(from),end=Cell(goal);
            for(int k=0;k<Slots;k++)
            {
                int s=(slot-k+Slots)%Slots,offset=s*Capacity;
                if(length[s]==0||paths[offset]!=end)continue;
                for(int i=1;i<length[s];i++)
                {
                    int id=paths[offset+i];
                    if(Abs(id%cols-start%cols)>1||Abs(id/cols-start/cols)>1)continue;
                    if(Clear(from,Center(paths[offset+i-1])))
                        return Smooth(from,offset,i-1);
                }
            }
            if(!Search(start,end))return from;
            slot=(slot+1)%Slots;
            int first=slot*Capacity,n=0;
            for(int id=end;id!=start;id=parent[id])
            {
                if(n==Capacity)
                {
                    // Exceptionally long mazes still get a valid first step.
                    length[slot]=0;
                    while(parent[id]!=start)id=parent[id];
                    return Center(id);
                }
                paths[first+n++]=id;
            }
            length[slot]=n;
            return Smooth(from,first,n-1);
        }

        Vector2 Smooth(Vector2 from,int offset,int i)
        {
            // Bound lookahead to avoid quadratic visibility work on long roads.
            int stop=Max(0,i-20);
            while(i>stop&&Clear(from,Center(paths[offset+i-1])))i--;
            return Center(paths[offset+i]);
        }

        bool Search(int start,int end)
        {
            if(++stamp==int.MaxValue){System.Array.Clear(seen,0,seen.Length);stamp=1;}
            count=1;
            heap[0]=start;
            seen[start]=stamp;
            cost[start]=0;
            int tx=end%cols,ty=end/cols;
            while(count>0)
            {
                int id=Pop();
                if(id==end)return true;
                int x=id%cols,y=id/cols;
                for(int dy=-1;dy<=1;dy++)
                for(int dx=-1;dx<=1;dx++)
                {
                    int nx=x+dx,ny=y+dy;
                    if(nx<0||nx>=cols||ny<0||ny>=rows||(dx==0&&dy==0))continue;
                    int next=nx+ny*cols;
                    if(!open[next]||!open[id+dx]||!open[id+dy*cols])continue;
                    bool known=seen[next]==stamp;
                    int g=cost[id]+(dx==0||dy==0?10:14);
                    if(known&&g>=cost[next])continue;
                    int ax=Abs(tx-nx),ay=Abs(ty-ny);
                    seen[next]=stamp;
                    cost[next]=g;
                    score[next]=g+10*Max(ax,ay)+4*Min(ax,ay);
                    parent[next]=id;
                    // Consistent octile heuristic means settled nodes never reopen.
                    int i=known?index[next]:count++;
                    while(i>0&&Before(next,heap[(i-1)/2]))
                    {
                        Put(i,heap[(i-1)/2]);
                        i=(i-1)/2;
                    }
                    Put(i,next);
                }
            }
            return false;
        }

        bool Before(int a,int b)=>score[a]<score[b]||score[a]==score[b]&&cost[a]>cost[b];
        void Put(int i,int id){heap[i]=id;index[id]=i;}
        int Pop()
        {
            int result=heap[0],last=heap[--count],i=0;
            while(2*i+1<count)
            {
                int child=2*i+1;
                if(child+1<count&&Before(heap[child+1],heap[child]))child++;
                if(!Before(heap[child],last))break;
                Put(i,heap[child]);
                i=child;
            }
            Put(i,last);
            return result;
        }
    }
}
