using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        Texture2D forestTexture;
        public bool ChoosingRoute {get; private set;}
        Vector2 routeGoal;
        bool continueAfterCamp;
        readonly int[] seconds=new int[3];
        static readonly string[] routeTitles={"Camp road","Forest shortcut","River farms"};
        static readonly string[] bridgeNames={"Stone bridge","Timber bridge","South bridge"};

        void ChooseCrossing(Vector2 destination)
        {
            routeGoal=destination;
            for(int i=0;i<3;i++)
                seconds[i]=CeilToInt(Run.SecondsVia(destination,(Journey.Route)i));
            ChoosingRoute=true;
            Selected=null;
        }

        bool BridgeSign(Vector2 p)
        {
            if(!Run.Minute)return false;
            bool east=Run.Lead.x<885*Run.WorldScale;
            if(Near(p,849,205,291,64))
            {
                routeGoal=east?Run.Sites[5]:Run.Sites[0];
                TakeRoute(Journey.Route.Forest);
            }
            else if(Near(p,855,635,231,58))
            {
                routeGoal=east?Run.Sites[2]:Run.CampPos;
                TakeRoute(Journey.Route.Road);
            }
            else if(Near(p,776,823,277,64))
            {
                routeGoal=east?Run.Sites[4]:Run.Camps[1];
                TakeRoute(Journey.Route.South);
            }
            else return false;
            return true;
        }

        void CrossingTap(Vector2 p)
        {
            if(Near(p,800,739,400,90)){ChoosingRoute=false;return;}
            for(int i=0;i<3;i++)
                if(Near(p,340+i*460,540,410,112))TakeRoute((Journey.Route)i);
        }

        void TakeRoute(Journey.Route route)
        {
            ChoosingRoute=false;
            map.Follow();
            visitingCamp=continueAfterCamp=false;
            if(route!=Journey.Route.Road)
            {
                visitingCamp=System.Array.IndexOf(Run.Camps,routeGoal)>=0;
                StartCrossing(routeGoal,route);
                return;
            }
            continueAfterCamp=routeGoal!=Run.CampPos;
            if(Run.AtCamp&&Run.NearestCamp==Run.CampPos)
            {
                Run.Follow();
                OpenCamp();
            }
            else
            {
                visitingCamp=true;
                StartCrossing(Run.CampPos,Journey.Route.Road);
            }
        }

        void StartCrossing(Vector2 destination,Journey.Route route)
        {
            preview=Run.PreviewVia(destination,route);
            Run.TravelVia(destination,route);
        }

        void LeaveCamp()
        {
            Recruiting=false;
            if(!continueAfterCamp)return;
            continueAfterCamp=false;
            visitingCamp=System.Array.IndexOf(Run.Camps,routeGoal)>=0;
            StartCrossing(routeGoal,Journey.Route.Road);
        }

        void RoutePanel()
        {
            Box(800,450,1600,900,new Color(.01f,.035f,.09f,.76f));
            Text("Choose a crossing",800,111,73,gold);
            Text("Journey paused",800,177,37);
            for(int i=0;i<3;i++)
            {
                float x=340+i*460;
                Plate(x,436,426,422,false,48);
                if(i==1)Sprite(foes,0,x,304,111,107);
                else if(i==0)Sprite(hud,6,x,304,115,111);
                else Sprite(cast,4,x,304,96,105);
                Text(routeTitles[i],x,382,46,gold);
                Text(i==1?(Run.Ambushed?"No new ambush":"Ambush at the bridge"):
                    i==0?"Stop to hire troops":"Pass the farm rescue",x,440,32);
                Button(bridgeNames[i],x,540,385,i==0);
                Text("About "+seconds[i]+"s",x,615,32);
            }
            Button("Cancel",800,739,365);
        }

        // Both projections use the same positions as the navigation grid.
        void ForestPass(Vector2 origin,float scale)
        {
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(scale,scale,1));
            GUI.DrawTexture(ForestTrail.Bounds,forestTexture);
            DrawBridge();
            GUI.matrix=old*Matrix4x4.TRS(origin+new Vector2(-79,456)*scale,Quaternion.identity,new Vector3(scale,scale,1));
            DrawBridge();
            GUI.matrix=old;
        }

        void DrawBridge()
        {
            // Timber deck and rope rails above the northern rapids.
            const float y=320;
            Box(879,y+9,210,64,new Color(.13f,.06f,.01f,.6f),6);
            Box(879,y,208,56,ink,3);
            for(int i=0;i<17;i++)
            {
                float x=783+i*12;
                var wood=Color.Lerp(new Color32(159,81,34,255),new Color32(231,154,73,255),.5f+.42f*Sin(4*i));
                Box(x,y,11,54+Sin(i)*3,wood,2);
                Box(x-4,y,1.5f,47,new Color32(255,198,113,255));
                Box(x+2,y+Sin(i)*8,1.5f,21,bronze);
                Box(x,y-19,3,3,ink,1);
                Box(x,y+19,3,3,ink,1);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                float rail=y+sign*26;
                for(int i=0;i<4;i++)
                {
                    float x=777+68*i;
                    if(i<3)
                    {
                        var left=new Vector2(x,rail-9);
                        var center=left+new Vector2(34,5);
                        var right=left+Vector2.right*68;
                        Line(left,center,6,ink);Line(center,right,6,ink);
                        Line(left,center,3,gold);Line(center,right,3,gold);
                    }
                    Box(x,rail-4,12,21,ink,3);
                    Box(x,rail-5,8,17,bronze,2);
                    Box(x,rail-12,10,7,gold,3);
                }
            }
        }

        internal void OverviewPass()
        {
            ForestPass(Vector2.zero,1600f/1672);
            Plate(849,205,291,62,false,27);
            Text(Run.Ambushed?"Forest shortcut":"Forest  •  Ambush",849,204,31,gold);
            Line(new Vector2(849,241),new Vector2(849,271),4,gold);
            Plate(855,635,231,58,false,26);
            Text("Camp road",855,634,32);
            Plate(776,823,277,60,false,27);
            Text("River farms",776,822,33);
        }
    }
}
