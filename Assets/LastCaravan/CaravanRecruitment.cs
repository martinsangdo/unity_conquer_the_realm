using UnityEngine;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        public bool Recruiting {get; private set;}
        bool visitingCamp;
        string purchase;

        float SignHeight=>Run.AtCamp&&!Overview?205:128;

        internal void CampMarker(Vector2 p)
        {
            // Keep the sign above the wagon so it remains available after a visit.
            if(!Run.AtCamp||p!=ScreenPoint(Run.NearestCamp))
            {
                Shine(p.x,p.y-35,190,110,gold);
                Sprite(hud,6,p.x,p.y-42,99,99);
                Sprite(cast,4,p.x-56,p.y-32,56,66);
                Person(1,p.x+56,p.y,65,true);
            }
            Plate(p.x,p.y-SignHeight,244,62,Run.Gold>=Journey.HireCost,26);
            Text("Recruit camp",p.x,p.y-SignHeight-1,33);
        }

        bool Visit(Vector2 p,bool overview)
        {
            if(!Run.Minute)return false;
            foreach(var camp in Run.Camps)
            {
                var point=overview?map.Mini(camp):ScreenPoint(camp);
                if(overview)
                {
                    if(!Near(p,point.x,point.y,110,86)&&!Near(p,point.x,CampLabelY(point),132,46))continue;
                }
                else
                {
                    bool sign=Near(p,point.x,point.y-SignHeight,250,68);
                    bool marker=Near(p,point.x,point.y-40,170,115);
                    if(!sign&&!marker)continue;
                }
                Selected=null;
                map.Follow();
                continueAfterCamp=false;
                if(Run.AtCamp && Run.NearestCamp==camp)
                {
                    Run.Follow();
                    OpenCamp();
                }
                else if(Run.CrossesRiver(camp))ChooseCrossing(camp);
                else
                {
                    MoveTo(camp);
                    visitingCamp=Run.Manual;
                }
                return true;
            }
            return false;
        }

        void OpenCamp()
        {
            visitingCamp=false;
            Recruiting=true;
            Selected=null;
            pressing=false;
            purchase=null;
        }

        void ShopTap(Vector2 p)
        {
            if(Near(p,800,719,420,116)){LeaveCamp();return;}
            bool archer=Near(p,1040,535,365,102);
            if(!archer&&!Near(p,560,535,365,102))return;
            if(Run.Hire(archer))
                purchase=archer?"Archer joined":"Knight joined";
        }

        void RecruitmentPanel()
        {
            Box(800,450,1600,900,new Color(.01f,.035f,.09f,.75f));
            Plate(800,410,1010,770,false,55);
            Text("Recruitment camp",800,106,69,gold);
            Sprite(hud,4,532,180,52,52);
            Text(Run.Gold+" gold    "+Run.Food+" food",678,179,32);
            Text(Run.Hired+" / "+Journey.HireLimit+" hired this run",1010,179,34);
            bool full=Run.Hired>=Journey.HireLimit;
            bool affordable=Run.Gold>=Journey.HireCost&&Run.Food>=Journey.FoodCost;
            for(int i=0;i<2;i++)
            {
                float x=560+i*480;
                Box(x,415,442,385,blue,32);
                Shine(x,324,290,206,gold);
                if(i==0)Sprite(cast,4,x,314,142,157);
                else Person(1,x,391,155,true);
                Text(i==0?"Knight":"Archer",x,411,47,gold);
                Text(i==0?"Blocks incoming attacks":"Shoots from a distance",x,460,32);
                Plate(x,535,360,92,!full&&affordable,38);
                Text(full?"Full":$"{Journey.HireCost} gold + {Journey.FoodCost} food",x,535,36);
            }
            string info=full?"All slots filled":affordable?"Time paused while you recruit":
                Run.Food<Journey.FoodCost?"Gather more food at a camp":"Need "+(Journey.HireCost-Run.Gold)+" more gold";
            Text(purchase==null?info:purchase+"   •   "+info,800,634,32,cream);
            Button(continueAfterCamp?"Continue":"Back to battle",800,719,415);
        }
    }
}
