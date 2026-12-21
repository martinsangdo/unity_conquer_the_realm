using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    // World positions are pixels in the original map. Zoom affects only projection.
    sealed class CaravanMap
    {
        Texture2D background;
        Texture2D art=>background??=Resources.Load<Texture2D>("Convoy/overland");
        const float DefaultZoom=1.85f;
        static readonly Vector2 Half=new(800,450);
        Vector2 Size=>empireWorld?new Vector2(EmpireMap.Width,EmpireMap.Height):new Vector2(1672,940)*worldScale;
        bool empireWorld;
        public void SetEmpire(Vector2 pos,bool reset)
        {
            empireWorld=true;
            if(reset)desired=Zoom=1.42f;
            center=pan=Bound(pos);
            Detached=false;
        }
        public void RestoreEmpireView(Vector2 pos,float zoom)
        {
            desired=Zoom=Clamp(zoom,1.08f,2.6f);
            SetEmpire(pos,false);
        }
        public void ScrollEmpire(Vector2 pos,float dt)
        {
            float a=1-Exp(-dt*7);
            Zoom=Lerp(Zoom,desired,a);
            center=Bound(Vector2.Lerp(center,Detached?pan:pos,a));
        }
        float worldScale;
        float desired;
        Vector2 center,pan;
        Journey run;
        public float Zoom {get;private set;}
        public bool Detached {get;private set;}
        public Rect View {get;private set;}=new(0,0,1600,900);
        public Vector2 Origin=>Unproject(View.min);
        public void ResizeEmpire(Rect view)
        {
            if(View==view)return;
            View=view;
            center=Bound(center);
            pan=Bound(pan);
        }
        public Vector2 Project(Vector2 world)=>(world-center)*Zoom+Half;
        public Vector2 Unproject(Vector2 screen)=>(screen-Half)/Zoom+center;
        public void Adjust(float ratio)=>desired=Clamp(desired*ratio,1.08f,2.6f);
        Vector2 Bound(Vector2 p)=>Vector2.Max((Half-View.min)/Zoom,Vector2.Min(Size-(View.max-Half)/Zoom,p));
        public void Pan(Vector2 delta)
        {
            if(!Detached)pan=center;
            Detached=true;
            pan=Bound(pan-delta/Zoom);
        }
        public void Follow()=>Detached=false;
        public void Track(Journey j,float dt=0)
        {
            worldScale=j.WorldScale;
            bool reset=j!=run;
            run=j;
            if(reset){Zoom=desired=j.Minute?1.42f:DefaultZoom;Follow();}
            float k=1-Exp(-7*dt);
            Zoom=Lerp(Zoom,desired,k);
            Vector2 goal=j.Lead+Vector2.down*25;
            if(j.Boss)goal=Vector2.Lerp(j.Lead,j.BossPos,.39f)+Vector2.down*64;
            else if(j.Cage!=0&&!j.Manual)goal=Vector2.Lerp(j.Lead,j.CagePos,.38f)+Vector2.down*38;
            else goal+=j.Direction*44;
            goal=Bound(Detached?pan:goal);
            center=reset?goal:Bound(Vector2.Lerp(center,goal,k));
        }
        public void TrackKingdom(Kingdom realm,float dt,bool reset=false)
        {
            worldScale=realm.Grid.Scale;
            if(reset){Zoom=desired=1.42f;Follow();}
            float k=1-Exp(-7*dt);
            Zoom=Lerp(Zoom,desired,k);
            Vector2 goal=realm.Lead+Vector2.down*25;
            if(realm.Boss) goal+=Vector2.ClampMagnitude((realm.BossPos-realm.Lead)*.39f,190)+Vector2.down*39;
            else if(realm.Moving)goal+=(realm.Destination-realm.Lead).normalized*44;
            if(Detached)goal=pan;
            center=reset?Bound(goal):Bound(Vector2.Lerp(center,goal,k));
        }
        public void WorldView()=>GUI.DrawTexture(new Rect(0,0,1600,900),art);

        public void DrawAt(Vector2 origin,float scale)=>GUI.DrawTexture(new Rect(origin,new Vector2(1672,940)*scale),art);
        public void Draw()
        {
            var offset=Project(Vector2.zero);
            GUI.DrawTexture(new Rect(offset,Size*Zoom),art);
        }
        internal Vector2 Mini(Vector2 p)=>Vector2.Scale(p,new Vector2(1600/Size.x,900/Size.y));
        public Vector2 FromMini(Vector2 p)=>Vector2.Scale(p,new Vector2(Size.x/1600,Size.y/900));
        public void Overview(CaravanGame g)
        {
            GUI.DrawTexture(new Rect(0,0,1600,900),art);
            if(run.Minute)
            {
                g.OverviewPass();
                for(int i=0;i<run.Sites.Length;i++)g.SiteMarker(Mini(run.Sites[i]),i);
                foreach(var camp in run.Camps)g.MapCamp(Mini(camp));
                g.MapWagon(Mini(run.Lead));
                g.CastleMarker(Mini(run.Castle),true);
                return;
            }
            for(int i=0;i<=72;i++)
                g.Dot(Mini(TerrainGrid.Road(i/72f)),i/72f<=run.Progress);
            for(int i=0;i<4;i++)
                g.Marker(Mini(TerrainGrid.Road(Journey.RescuePoint(i))),i<run.Rescued);
            g.MapWagon(Mini(run.Lead));
        }
    }

    public partial class CaravanGame
    {
        readonly Color trail=new Color(.12f,.06f,.03f,.8f);
        CaravanMap map;
        public bool Overview {get;private set;}
        public float Zoom=>map.Zoom;
        public Vector2 CameraOrigin=>map.Origin;
        public Vector2 ScreenPoint(Vector2 feet)=>map.Project(feet);
        internal void Dot(Vector2 p,bool visited)
        {
            Box(p.x,p.y,13,13,trail,7);
            Box(p.x,p.y,9,9,visited?gold:cream,5);
        }
        internal void SiteMarker(Vector2 p,int index)
        {
            if(Run.Claimed[index]){Sprite(hud,8,p.x,p.y,52,54);return;}
            Plate(p.x,p.y,68,68,false,34);
            Sprite(hud,0,p.x,p.y,41,46);
            Plate(p.x,p.y-57,147,43,false,18);
            Text(SiteNames[index],p.x,p.y-57,29,gold);
        }
        static float CampLabelY(Vector2 p)=>p.y+(p.x>1200?63:-58);

        internal void MapCamp(Vector2 p)
        {
            Plate(p.x,p.y,82,68,true,28);
            Sprite(hud,6,p.x,p.y,60,57);
            Plate(p.x,CampLabelY(p),130,43,false,20);
            Text("Recruit",p.x,CampLabelY(p),29,gold);
        }
        internal void Marker(Vector2 p,bool visited)
        {
            Line(p,p+Vector2.down*68,6,bronze);
            Plate(p.x,p.y-72,74,74,false,37);
            Sprite(hud,visited?8:0,p.x,p.y-72,46,49);
        }
        internal void MapWagon(Vector2 p)
        {
            Shine(p.x,p.y,155,133,gold);
            Sprite(hud,6,p.x,p.y,85,84);
        }
        static Vector2 CastleSign(Vector2 gate,bool overview)=>
            gate+(overview?new Vector2(82,-158):new Vector2(46,-139));

        internal void CastleMarker(Vector2 gate,bool overview)
        {
            var sign=CastleSign(gate,overview);
            bool open=Run.CastleUnlocked;
            Line(gate,sign,6,bronze);
            if(open)Shine(gate.x,gate.y,140,73,gold);
            Box(gate.x,gate.y,28,28,ink,14);
            Box(gate.x,gate.y,20,20,open?gold:cream,10);
            Plate(sign.x,sign.y,overview?285:307,82,open,30);
            Sprite(boss,1,sign.x-91,sign.y,75,56);
            Text(open?"Fight dragon":"Castle locked",sign.x+34,sign.y,32);
        }

        bool CastleTap(Vector2 p,bool overview)
        {
            if(!Run.Minute || Run.Boss)return false;
            var gate=overview?map.Mini(Run.Castle):ScreenPoint(Run.Castle);
            var sign=CastleSign(gate,overview);
            if(!Near(p,gate.x,gate.y,106,108) && !Near(p,sign.x,sign.y,310,98)
                && !Near(p,gate.x+65,gate.y-79,145,105))return false;
            if(!Run.CastleUnlocked)
            {
                int needed=Journey.RequiredRescues-Run.Rescued;
                Notice(needed==1?"Rescue 1 more ally to enter":$"Rescue {needed} more allies to enter");
                return true;
            }
            Travel(Run.Castle);
            return true;
        }

        void MapButton()
        {
            if(!(Run.Minute&&Run.Boss))
            {
                Plate(123,820,193,88);
                Text("Map",123,819,47);
            }
            if(map.Detached||Run.Manual)
            {
                float x=Run.Minute?565:343;
                Plate(x,820,209,88);
                Text(map.Detached?"Center":Run.Minute?"Stop":"Follow",x,819,40);
            }
        }
        void OverviewScreen()
        {
            map.Overview(this);
            Plate(800,63,625,85);
            Text(Run.Minute?"Level 1    •    "+Run.Rescued+" / 6 rescued":"Emerald Road   •   "+Run.Rescued+" / 4 saved",800,63,41);
            Button("Back to convoy",1338,819,412,true);
            Plate(321,828,565,65);
            Text(Run.CastleUnlocked?"Tap Fight dragon to finish":"Rescue 4 allies to open the castle",321,828,32);
        }
    }
}
