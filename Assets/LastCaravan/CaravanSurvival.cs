using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        bool ResourceTap(Vector2 p)
        {
            foreach(var n in Run.Nodes)
            {
                var pos=ScreenPoint(n.Pos);
                if(n.Remaining<=0||!Near(p,pos.x,pos.y-12,122,99))continue;
                if(!Run.Deployed)Notice("Set up camp nearby to gather");
                else if(!Run.CanGather(n))Notice("Move camp closer");
                else Notice(Run.Assign(n)?"Gathering "+n.Kind:"Workers already assigned");
                return true;
            }
            return false;
        }

        string RaidSide()
        {
            var d=Run.RaidDirection;
            return Abs(d.x)>Abs(d.y)?(d.x>0?"East":"West"):(d.y>0?"South":"North");
        }

        void SurvivalHud()
        {
            Plate(1358,55,446,74,false,34);
            Text("Wood "+Run.Wood,1215,54,32);
            Text("Food "+Run.Food,1355,54,32);
            Text("Gold "+Run.Gold,1498,54,32,gold);
            Plate(1250,817,184,94,!Run.Deployed,36);
            Text(Run.Deployed?"Camp +":"Camp",1250,816,40);
            Box(383,133,404,56,navy,25);
            Text($"Raid {Run.RaidNumber}   •   {RaidSide()}   •   {Max(0,CeilToInt(Run.RaidIn))}s",383,132,33,Run.RaidIn<6?gold:cream);
        }

        void Supply(Journey.Resource kind,Vector2 p,float s)
        {
            if(kind==Journey.Resource.Gold){Sprite(hud,4,p.x,p.y,s,s);return;}
            bool wood=kind==Journey.Resource.Wood;
            for(int i=0;i<3;i++)
            {
                float x=p.x+(i==2?0:i==0?-.21f:.21f)*s,y=p.y+(i==2?-.2f:.13f)*s;
                float w=wood?.78f*s:.54f*s;
                Box(x,y,w,.52f*s,ink,.26f*s);
                Box(x,y,w*.84f,.4f*s,wood?bronze:new Color32(207,53,42,255),.21f*s);
                if(wood)Box(x-.16f*s,y,.31f*s,.33f*s,gold,.16f*s);
                else Box(x+.07f*s,y-.2f*s,.25f*s,.14f*s,new Color32(135,212,56,255),.07f*s);
            }
        }

        void SurvivalField()
        {
            foreach(var n in Run.Nodes)
            {
                if(n.Remaining<=0)continue;
                var p=ScreenPoint(n.Pos);
                if(p.x< -80||p.y<0||p.x>1680||p.y>970)continue;
                bool nearby=Run.Deployed&&Run.CanGather(n);
                if(nearby)Shine(p.x,p.y-13,135,110,gold);
                Shadow(p.x,p.y,66);
                Supply(n.Kind,p+Vector2.down*23,50);
                if(!Run.Deployed)continue;
                Box(p.x,p.y+15,123,39,navy,17);
                Text(n.Kind+" "+n.Remaining,p.x,p.y+14,24,nearby?gold:Color.gray);
            }
            if(!Run.Deployed)return;
            var home=ScreenPoint(Run.Lead);
            Shine(home.x,home.y,230*Zoom,90*Zoom,gold);
            // Keep the fire just below the lead wagon, clear of the horse.
            var fire=home+Vector2.up*23*Zoom;
            Shine(fire.x,fire.y,90*Zoom,70*Zoom,new Color(1,.46f,.04f));
            Supply(Journey.Resource.Wood,fire,27*Zoom);
            for(int i=-1;i<=1;i++)
            {
                float h=(22-Abs(i)*6+Sin(9*t+i*2)*4)*Zoom;
                float x=fire.x+i*6*Zoom;
                Box(x,fire.y-h*.65f,11*Zoom,h,new Color(1,.29f,.025f),6*Zoom);
                Box(x,fire.y-h*.52f,8*Zoom,h*.68f,gold,5*Zoom);
            }
            if(Run.BarricadeHP>0)
            {
                var center=ScreenPoint(Run.BarricadePos);
                var side=(Run.BarricadePos-Run.Lead).normalized;
                side=new Vector2(-side.y,side.x);
                for(int i=-4;i<=4;i++)
                {
                    var p=center+side*i*10*Zoom;
                    Box(p.x,p.y-12*Zoom,12*Zoom,26*Zoom,ink,5);
                    Box(p.x,p.y-12*Zoom,10*Zoom,24*Zoom,bronze,5);
                    Box(p.x,p.y-21*Zoom,9*Zoom,6*Zoom,gold,4);
                }
                Box(center.x,center.y,100,12,ink,6);
                Box(center.x,center.y,96*Run.BarricadeHP/Journey.BarricadeMax,8,gold,4);
            }
            foreach(var w in Run.Workers)
            {
                var p=ScreenPoint(w.Pos);
                Shadow(p.x,p.y,30*Zoom);
                float step=w.Moving?Abs(Sin(w.Gait*PI*.5f))*4:0;
                Person(2,p.x,p.y-step,37*Zoom,w.Facing<0,!w.Moving&&Sin(t*7)>0?.2f:0);
                var job=w.Carrying?w.source:w.Target;
                if(job!=null)
                {
                    var pack=p+Vector2.down*(39*Zoom+step);
                    Box(pack.x,pack.y,37,37,w.Carrying?gold:navy,19);
                    Supply(job.Kind,pack,w.Carrying?31:22);
                }
            }
        }
    }
}
