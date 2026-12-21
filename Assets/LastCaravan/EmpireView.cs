using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using Role=LastCaravan.Empire.Role;
using Site=LastCaravan.Empire.Site;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        public Empire EmpireRun {get;private set;}
        EmpireBatch field;
        Texture2D town;
        float revealAt;
        readonly List<Empire.Entity> visible=new(216);
        readonly Dictionary<Empire.Unit,Vector2> smoothed=new(150);
        static readonly Color32 shadowInk=new(35,27,12,155);
        // Hand-trimmed UV bounds for the shared 4 x 4 illustrated atlas.
        static readonly Rect[] sprites={
            Cell(7,1,302,308),Cell(333,73,270,228),Cell(632,42,298,267),Cell(945,40,307,269),
            Cell(0,332,307,279),Cell(323,321,293,290),Cell(632,366,301,244),Cell(994,311,215,302),
            Cell(0,618,305,313),Cell(312,617,313,310),Cell(633,615,302,317),Cell(941,621,311,308),
            Cell(8,935,290,316),Cell(315,944,310,308),Cell(628,982,307,250),Cell(942,988,310,254)
        };
        static Rect Cell(float x,float y,float w,float h)=>new(x/1254,1-(y+h)/1254,w/1254,h/1254);
        void StartEmpire(bool restore=false)
        {
            if(field==null)
            {
                map=new CaravanMap();
                town=Resources.Load<Texture2D>("Convoy/empire");
                hud=new Sheet("hud");
                field=new EmpireBatch(town);
            }
            EmpireRun=new Empire();
            healthPreview=null;tracking=null;markedTarget=null;markerUntil=0;
            SeedWoodland();
            t=messageUntil=nextSiegeHintUntil=0;revealAt=.15f;
            atlasOpen=pressing=multi=buildingMenu=false;
            ClearOrder();smoothed.Clear();
            map.SetEmpire(EmpireRun.Capital.Pos,true);
            FitEmpire();
            cameraAnchor=EmpireRun.Capital.Pos;
            field.ClearFog();field.Reveal(EmpireRun);
            if(restore)RestoreEmpire();
            EmpireRun.DeathVisible=field.Visible;
            if(studioSplash==null)BeginAudio();
        }

        static float SizeOf(Site s)=>s switch{
            Site.Hall=>206,Site.Monument=>213,Site.Castle=>235,Site.Tower=>104,Site.House=>127,_=>157};
        bool InView(Vector2 p)=>p.x>map.View.xMin-380&&p.y>map.View.yMin-340
            &&p.x<map.View.xMax+380&&p.y<map.View.yMax+400;
        void Prop(int id,Vector2 p,float size,Color tint,bool orcAtlas=false)
        {
            Rect uv=orcAtlas?stronghold[id]:sprites[id];
            float h=size*uv.height/uv.width;
            field.Quad(p.x,p.y,size*1.15f,size*.38f,4,EmpireBatch.Tile,shadowInk);
            field.Quad(p.x,p.y-h*.4f,size,h,orcAtlas?9:1,uv,tint);
        }
        void Meter(float x,float y,float w,float ratio,Color tint)
        {
            field.Quad(x,y,w+4,10,5,EmpireBatch.Tile,ink);
            field.Quad(x+w*(ratio-1)*.5f,y,w*ratio,6,5,EmpireBatch.Tile,tint);
        }
        void Halo(Vector2 pos,float w,Color tint)
        {
            field.Quad(pos.x,pos.y,w,w*.46f,6,EmpireBatch.Tile,tint);
        }
        void Structure(Empire.Building b,Vector2 p)
        {
            float width=SizeOf(b.Kind)*Zoom;
            if(b==estate)Halo(p,width*1.32f,gold);
            Color tint=Color.white;
            if(!b.Complete)tint=new Color(.76f,.66f,.54f,.78f);
            if(b.Flash>0)tint=scarlet;
            Prop((int)b.Kind,p,width*(.55f+.45f*b.Progress),tint,b.Enemy);
            BuildingLife(b,p,width);
            bool showProgress=!b.Complete||b.Training.HasValue;
            if(showProgress)
                Meter(p.x,p.y+27,111,b.Complete?b.TrainProgress:b.Progress,gold);
            if(b==healthPreview&&Time.unscaledTime<healthPreviewUntil)
                Meter(p.x,p.y+(showProgress?13:27),111,b.HP/b.MaxHP,b.Enemy?scarlet:jade);
            if(!b.Enemy&&b.Complete&&!b.Connected)Halo(p,98,scarlet);
        }

        float ActorHeight(Empire.Unit u,bool hero)=>Zoom*(u.Kind==Role.Beast?36:u.Kind==Role.Worker?42:hero?62:u.Kind==Role.Elite?55:48);

        void Actor(Empire.Unit u,Vector2 p)
        {
            bool worker=u.Kind==Role.Worker;
            bool hero=Empire.Hero(u.Kind)||u==EmpireRun.Warlord;
            float h=ActorHeight(u,hero);
            field.Quad(p.x,p.y,h,.33f*h,4,EmpireBatch.Tile,shadowInk);
            if(hero)Halo(p,h*1.23f,gold);
            if(u==EmpireRun.Scout&&EmpireRun.Time<6&&!assigned&&selection.Count==0&&!u.Moving)
                Halo(p,h*(1.38f+.12f*Sin(t*5)),jade);
            if(selection.Contains(u))Halo(p,h*1.55f,selectionGreen);
            else if(u.Enemy)Halo(p,h*(hero?1.56f:1),scarlet);
            DrawBody(u,p,h,hero);
            if(u.Task==Empire.Job.Idle&&worker&&!u.Enemy&&!assigned)
                field.Quad(p.x,p.y-h-8,12,12,4,EmpireBatch.Tile,cream);
            if(worker&&u.Task==Empire.Job.Gather&&!u.Moving&&u.Source!=null&&u.Source.Wildlife!=Empire.Catch.None)
                CatchEffect(u,p);
            if(u.Load>0)field.Quad(p.x,p.y-h-14,32,30,1,sprites[13+(int)u.Cargo],Color.white);
            if(u.HP<u.MaxHP||u.Enemy)Meter(p.x,p.y-h-9,47,u.HP/u.MaxHP,u.Enemy?scarlet:jade);
        }

        // Use the same terrain shader and sprite batch for the strategic view.
        void DrawOverview()
        {
            field.Quad(map.View.center.x,map.View.center.y,map.View.width,map.View.height,5,EmpireBatch.Tile,navy);
            field.Quad(570,500,1048,658,5,EmpireBatch.Tile,gold);
            field.Quad(570,500,1040,650,0,new Rect(0,10000,16000,-10000),Color.white);
            foreach(var n in EmpireRun.Nodes)
            {
                if(n.Wildlife!=Empire.Catch.None||n.Remaining==0)continue;
                Vector2 p=AtlasPoint(n.Pos);
                float size=n.Kind==Empire.Resource.Wood?31:21;
                if(n.Kind==Empire.Resource.Gold)
                {
                    size=32;
                    field.Quad(p.x,p.y,35,35,4,EmpireBatch.Tile,ink);
                }
                field.Quad(p.x,p.y,size,size,1,sprites[13+(int)n.Kind],Color.white);
            }
            field.Quad(570,500,1040,650,7,new Rect(0,1,1,-1),Color.white);
        }

        // Keep the HUD centered in the safe area. Express the entire display
        // in the same top-left coordinates, including asymmetric cutout margins.
        float empireScale;
        Vector2 empireOrigin;
        void FitEmpire()
        {
            var safe=Screen.safeArea;
            empireScale=Min(safe.width/1600,safe.height/900);
            if(empireScale<=0)return;
            empireOrigin=new Vector2(safe.center.x,Screen.height-safe.center.y)-new Vector2(800,450)*empireScale;
            map.ResizeEmpire(new Rect(-empireOrigin/empireScale,new Vector2(Screen.width,Screen.height)/empireScale));
        }

        void OnPostRender()
        {
            if(studioSplash!=null||EmpireRun==null||empireScale<=0)return;
            var viewport=map.View;
            if(atlasOpen&&!EmpireEnded){DrawOverview();field.Flush(viewport);return;}
            var r=EmpireRun;
            var org=map.Origin;
            float w=viewport.width/Zoom,h=viewport.height/Zoom;
            field.Quad(map.View.center.x,map.View.center.y,map.View.width,map.View.height,0,new Rect(org.x,org.y+h,w,-h),Color.white);
            DrawWoodland();
            foreach(var b in r.Buildings)
            {
                var p=ScreenPoint(b.Pos);
                if(!InView(p))continue;
                float size=Zoom*SizeOf(b.Kind);
                field.Quad(p.x,p.y,size*2.2f,size*1.21f,4,EmpireBatch.Tile,new Color32(218,157,74,167));
            }
            foreach(var n in r.Nodes)
            {
                if(n.Wildlife!=Empire.Catch.None||n.Remaining<=0)continue;
                var p=ScreenPoint(n.Pos);
                if(!InView(p))continue;
                if(n.Kind==Empire.Resource.Wood)Grove(p,n.Pos);
                else if(n.Kind==Empire.Resource.Gold)
                {
                    Halo(p,144*Zoom,new Color32(255,217,58,220));
                    Prop(15,p,128*Zoom,Color.white);
                }
                else Prop(13+(int)n.Kind,p,112*Zoom,Color.white);
            }
            visible.Clear();
            foreach(var b in r.Buildings)
                if(InView(ScreenPoint(b.Pos))&&(!b.Enemy||field.Visible(b.Pos)))visible.Add(b);
            foreach(var u in r.Units)
                if(!u.Sheltered&&InView(ScreenPoint(u.Pos))&&(!u.Enemy||field.Visible(u.Pos)))visible.Add(u);
            foreach(var death in r.Deaths)
            {
                var u=death.Unit;
                var p=ScreenPoint(u.Pos);
                if(!InView(p)||((u.Enemy||u.Kind==Role.Beast)&&!field.Visible(u.Pos)))continue;
                bool hero=Empire.Hero(u.Kind)||u==r.Warlord;
                DrawBody(u,p,ActorHeight(u,hero),hero,death.Life);
            }
            visible.Sort((a,b)=>a.Pos.y.CompareTo(b.Pos.y));
            foreach(var item in visible)
            {
                if(item is Empire.Unit u)
                {
                    Vector2 pos=u.Pos;
                    if(smoothed.TryGetValue(u,out var last)&&(pos-last).sqrMagnitude<14400)
                        pos=Vector2.Lerp(last,pos,1-Exp(-Time.unscaledDeltaTime*23));
                    smoothed[u]=pos;
                    Actor(u,ScreenPoint(pos));
                }
                else Structure((Empire.Building)item,ScreenPoint(item.Pos));
            }
            foreach(var fx in r.Effects)
            {
                var p=ScreenPoint(Vector2.Lerp(fx.From,fx.To,1-fx.Life/fx.Duration));
                if(InView(p))field.Quad(p.x,p.y-34,27,27,4,EmpireBatch.Tile,fx.Kind==1?jade:gold);
            }
            field.Quad(map.View.center.x,map.View.center.y,map.View.width,map.View.height,7,new Rect(org.x/16000,(org.y+h)/10000,w/16000,-h/10000),Color.white);
            DrawOrderMarker();
            if(placing.HasValue&&(!HudFrame.Contains(pointer)||(pointer.y>=HudTopEdge&&pointer.y<OrderBarTop)))
            {
                var world=map.Unproject(pointer);
                Prop((int)placing.Value,pointer,SizeOf(placing.Value)*Zoom,field.Visible(world)&&r.CanPlace(placing.Value,world)?
                    new Color(.62f,1,.6f,.74f):new Color(1,.3f,.16f,.75f));
            }
            field.Flush(viewport);
        }
    }
}
