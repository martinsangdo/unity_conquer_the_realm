using UnityEngine;
using static UnityEngine.Mathf;
using Unit = LastCaravan.Journey.Unit;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        public Unit Selected {get; private set;}
        static readonly string[] roles={"Knight","Archer","Healer","Wolf","Mage"};
        static readonly string[] commands={"Defend","Attack","Regroup"};
        static readonly string[] hints={"Hold posts and block attackers","Pursue nearby enemies","Return to the caravan"};
        float messageUntil;
        string message;
        int HeroCount=>5+Run.Recruits.Count;
        enum Tray { None, Orders, Camp }
        Tray tray;
        static Vector2 PortraitCenter(int slot)=>new Vector2(470+110*(slot%7),352+109*(slot/7));
        Unit Hero(int i)=>i>=5?Run.Recruits[i-5]:i==0?Run.Knight:i==1?Run.Archer:i==2?Run.Healer:i==3?Run.Wolf:Run.Mage;
        void Notice(string text){message=text;messageUntil=t+1.8f;}

        int HitHero(Vector2 p)
        {
            float closest=48;
            int index=-1;
            for(int i=0;i<HeroCount;i++)
            {
                var h=Hero(i);
                if(!h.Active)continue;
                float d=Vector2.Distance(p,ScreenPoint(h.Pos)+Vector2.down*23*Zoom);
                if(d>=closest)continue;
                index=i;
                closest=d;
            }
            return index;
        }

        void Deploy(Unit h,Vector2 point)
        {
            if(!Run.Grid.Walkable(point)){Notice("Choose open ground");return;}
            Run.Post(h,point);
            Selected=null;
            messageUntil=0;
        }

        void TrayTap(Vector2 p)
        {
            var open=tray;
            tray=Tray.None;
            if(open==Tray.Camp)
            {
                if(Near(p,540,470,235,110))OpenCamp();
                else if(Near(p,800,470,235,110))
                {
                    if(Run.BuildBarricade())Notice("Barricade built");
                    else Notice(Run.BarricadeHP>0?"Barricade standing":"Gather "+Journey.BarricadeCost+" wood first");
                }
                else if(Near(p,1060,470,235,110)){Run.ToggleCamp();Notice("Camp packed");}
                return;
            }
            for(int i=0;i<3;i++)
                if(Near(p,540+260*i,590,235,110))
                {
                    Run.SetOrder((Journey.Order)i);
                    Selected=null;
                    Notice(hints[i]);
                    return;
                }
            int slot=0;
            for(int i=0;i<HeroCount;i++)
            {
                if(!Hero(i).Active)continue;
                var pos=PortraitCenter(slot++);
                if(!Near(p,pos.x,pos.y,100,100))continue;
                Selected=Selected==Hero(i)?null:Hero(i);
                messageUntil=0;
                return;
            }
        }

        void DrawTray()
        {
            Box(800,450,1600,900,new Color(.01f,.035f,.09f,.48f));
            bool camp=tray==Tray.Camp;
            Plate(800,450,900,camp?364:560,false,54);
            Text(camp?"Caravan camp":"Squad orders",800,camp?330:233,52,gold);
            if(camp)
            {
                Text("Wood "+Run.Wood+"     Food "+Run.Food+"     Gold "+Run.Gold,800,386,33);
                Plate(540,470,235,104);
                Text("Hire",540,469,42);
                bool wall=Run.BarricadeHP>0;
                Plate(800,470,235,104,!wall&&Run.Wood>=Journey.BarricadeCost);
                Text(wall?"Wall built":"Build wall",800,452,35);
                Text(wall?CeilToInt(Run.BarricadeHP)+" HP":Journey.BarricadeCost+" wood",800,490,29,gold);
                Plate(1060,470,235,104);
                Text("Pack up",1060,469,40);
                Text("Moving packs camp and removes the wall",800,571,31);
                return;
            }
            int slot=0;
            for(int i=0;i<HeroCount;i++)
            {
                var h=Hero(i);
                if(!h.Active)continue;
                var pos=PortraitCenter(slot++);
                int role=i<5?i:h.Ranged?1:0;
                Plate(pos.x,pos.y,96,92,Selected==h,44);
                if(role==0)Sprite(cast,4,pos.x,pos.y-4,66,74);
                else Person(role==3?4:role==4?3:role,pos.x,pos.y+32,74);
                if(h.Posted)Box(pos.x+41,pos.y-31,17,17,Color.cyan,9);
            }
            for(int i=0;i<3;i++)
            {
                float x=540+260*i;
                Plate(x,590,235,98,(int)Run.Command==i,36);
                Text(commands[i],x,589,40);
            }
            Text("Choose a hero or give the whole squad an order",800,675,31);
        }

        bool TacticalTap(Vector2 p)
        {
            if(drag>=0 && (p-down).sqrMagnitude>144)
            {
                Deploy(Hero(drag),map.Unproject(p));
                return true;
            }
            if(Selected!=null)
            {
                if(Selected!=Run.Healer)
                    foreach(var e in Run.Enemies)
                    {
                        if(!e.Active||Vector2.Distance(p,ScreenPoint(e.Pos)+Vector2.down*17*Zoom)>42)continue;
                        Run.Focus(Selected,e);
                        Selected=null;
                        Notice("Target marked");
                        return true;
                    }
                Deploy(Selected,map.Unproject(p));
                return true;
            }
            if(!Run.Boss&&Run.Deployed&&ResourceTap(p))return true;
            if(!Run.Boss && (CastleTap(p,false)||Visit(p,false)))return true;
            int hit=HitHero(p);
            if(hit>=0){Selected=Hero(hit);messageUntil=0;return true;}
            if(!Run.Boss && SelectSite(p,false))return true;
            if(!Run.Boss&&!Run.Deployed&&ResourceTap(p))return true;
            if(Near(p,ScreenPoint(Run.Lead).x,ScreenPoint(Run.Lead).y-26,70,72))
            {
                Run.SetOrder(Journey.Order.Regroup);
                Notice(hints[2]);
                return true;
            }
            return false;
        }

        // Dashed lines show which passengers need an interceptor.
        void OrdersOnGround()
        {
            foreach(var e in Run.Enemies)
            {
                if(!e.Active||e.Target==null||e.Target!=Run.Archer&&e.Target!=Run.Healer&&!e.Target.Ranged)continue;
                var a=ScreenPoint(e.Pos);
                var b=ScreenPoint(e.Target.Pos);
                float length=Vector2.Distance(a,b);
                for(float d=8;d+10<length;d+=21)
                    Line(Vector2.Lerp(a,b,d/length),Vector2.Lerp(a,b,(d+10)/length),4,new Color(1,.17f,.04f,.85f));
            }
            for(int i=0;i<HeroCount;i++)
            {
                var h=Hero(i);
                if(!h.Active)continue;
                var p=ScreenPoint(h.Pos);
                if(h==Selected)Shine(p.x,p.y,165,70,Color.cyan);
                if(h.Posted)
                {
                    var home=ScreenPoint(h.Home);
                    if(Vector2.Distance(p,home)>45)Line(p,home,3,Color.cyan);
                    Box(home.x,home.y,26,26,navy,13);
                    Box(home.x,home.y,16,16,Color.cyan,8);
                }
                if(h.Target!=null)
                {
                    var mark=ScreenPoint(h.Target.Pos);
                    Shine(mark.x,mark.y,125,48,Color.red);
                }
            }
        }

        void TacticsHud()
        {
            Plate(343,820,205,88,Selected!=null,36);
            Text("Orders",343,819,40);
            if(tray!=Tray.None)return;
            string cue=null;
            if(Selected!=null)
            {
                for(int i=0;i<HeroCount;i++)if(Hero(i)==Selected)
                    cue=roles[i<5?i:Selected.Ranged?1:0]+(Selected==Run.Healer?"   •   Tap a guard position":"   •   Tap ground or an enemy");
            }
            else if(!Run.Boss)
            {
                if(Run.Time<6&&!Run.Deployed&&!Run.Manual)cue="Tap Camp to send out two workers";
                else if(Run.RaidIn<4)cue="Raid from the "+RaidSide()+"! Position guards";
                else if(Run.AmbushWarning&&Run.ForestRoute)cue="Ambush ahead! Cover both flanks";
            }
            if(t<messageUntil)cue=message;
            if(Run.Boss && Run.Warning>0)
            {
                Plate(800,711,660,68,true,30);
                Text(Run.Shield>0?"Shield raised!":"Dragon fire!  Tap Rally now!",800,710,40);
                return;
            }
            if(cue==null)return;
            Box(800,713,680,62,new Color(.025f,.06f,.14f,.88f),26);
            Text(cue,800,712,34);
        }
    }
}
