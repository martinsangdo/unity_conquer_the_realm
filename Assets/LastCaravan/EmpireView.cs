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
        readonly List<(Vector2 feet,Empire.Entity entity,Scenery tree,float size)> visible=new(216);
        static readonly Color32 shadowInk=new(35,27,12,155);
        // Shared resource art stays consistent in the HUD, cargo and overview.
        static readonly Rect[] resourceIcons={Cell(315,944,310,308),Cell(628,982,307,250),Cell(942,988,310,254)};
        static Rect Cell(float x,float y,float w,float h)=>new(x/1254,1-(y+h)/1254,w/1254,h/1254);
        void StartEmpire(bool restore=false,int level=0)
        {
            if(field==null)
            {
                map=new CaravanMap();
                town=EmpireTexture.Load("Convoy/empire");
                hud=new Sheet("hud");
                field=new EmpireBatch(town);
            }
            readyAd?.Destroy();
            readyAd=null;
            nextChanceLoad=double.PositiveInfinity;
            EmpireRun=new Empire(level);
            levelPicker=false;
            pendingLevel=-1;
            assigned=false;
            healthPreview=null;tracking=null;markedTarget=null;markerUntil=0;
            SeedWoodland();
            t=messageUntil=nextSiegeHintUntil=0;revealAt=.15f;
            atlasOpen=pressing=multi=buildingMenu=panning=boxSelect=false;
            ClearOrder();
            map.SetEmpire(EmpireRun.Capital.Pos,true);
            FitEmpire();
            cameraAnchor=EmpireRun.Capital.Pos;
            field.ClearFog();field.Reveal(EmpireRun);
            if(restore)
            {
                RestoreEmpire();
                levelPicker=!atlasOpen;
#if UNITY_EDITOR
                if(Testing)levelPicker=false;
#endif
            }
            field.SetTerrain(EmpireRun);
            EmpireRun.DeathVisible=field.Visible;
            if(studioSplash==null)BeginAudio();
        }

        static float SizeOf(Site s)=>s switch{
            Site.Hall=>206,Site.Monument=>213,Site.Castle=>235,Site.Tower=>104,Site.House=>127,_=>157};
        bool InView(Vector2 p)=>p.x>map.View.xMin-380&&p.y>map.View.yMin-340
            &&p.x<map.View.xMax+380&&p.y<map.View.yMax+400;
        void BuildingProp(Site kind,Vector2 p,float size,Color tint,bool enemy=false)
        {
            Rect uv=enemy?stronghold[(int)kind]:BuildingUV(kind);
            DrawProp(p,size,size*(enemy?uv.height/uv.width:Min(1.45f,uv.height/uv.width)),enemy?9:16,uv,tint);
        }
        void DrawProp(Vector2 p,float size,float h,int layer,Rect uv,Color tint)
        {
            field.Quad(p.x,p.y,size*1.15f,size*.38f,4,EmpireBatch.Tile,shadowInk);
            field.Quad(p.x,p.y-h*.4f,size,h,layer,uv,tint);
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
            float size=width*(.55f+.45f*b.Progress);
            if(b.Enemy&&b.Capital)
                DrawProp(p,size,size*FortressAspect,14,FortressUV,tint);
            else BuildingProp(b.Kind,p,size,tint,b.Enemy);
            BuildingLife(b,p,width);
            bool showProgress=!b.Complete||b.Training.HasValue;
            if(showProgress)
                Meter(p.x,p.y+27,111,b.Complete?b.TrainProgress:b.Progress,gold);
            if(b==healthPreview&&Time.unscaledTime<healthPreviewUntil)
                Meter(p.x,p.y+(showProgress?13:27),111,b.HP/b.MaxHP,b.Enemy?scarlet:jade);
            if(!b.Enemy&&b.Complete&&!b.Connected)Halo(p,98,scarlet);
        }

        float ActorHeight(Empire.Unit u,bool hero)=>Zoom*(u==EmpireRun.Boss?106:u.Kind==Role.Beast?36:u.Kind==Role.Worker?42:hero?62:u.Kind==Role.Elite?55:48);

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
            // Leave space for crests, crowns and tall caster hats.
            float top=p.y-h*(u.Enemy||u.Kind==Role.Beast?1:1.24f);
            if(u.Task==Empire.Job.Idle&&worker&&!u.Enemy&&!assigned)
                field.Quad(p.x,top-8,12,12,4,EmpireBatch.Tile,cream);
            if(worker&&u.Task==Empire.Job.Gather&&!u.Moving&&u.Source!=null&&u.Source.Wildlife!=Empire.Catch.None)
                CatchEffect(u,p);
            if(u.Load>0)field.Quad(p.x,top-14-(u.HP<u.MaxHP?20:0),32,30,1,resourceIcons[(int)u.Cargo],Color.white);
            if(u!=EmpireRun.Boss&&(u.HP<u.MaxHP||u.Enemy))Meter(p.x,top-9,47,u.HP/u.MaxHP,u.Enemy?scarlet:jade);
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
                field.Quad(p.x,p.y,size,size,1,resourceIcons[(int)n.Kind],Color.white);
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

        void TownBoundary(Vector2 center)
        {
            float radius=Empire.TownRadius*Zoom;
            if(!map.View.Overlaps(new Rect(center.x-radius,center.y-radius,2*radius,2*radius)))return;
            var prev=center+Vector2.right*radius;
            for(int i=1;i<=128;i++)
            {
                float angle=i*(2*PI/128);
                var next=center+new Vector2(Cos(angle),Sin(angle))*radius;
                field.Stroke(prev,next,4,jade);
                prev=next;
            }
        }

        void OnPostRender()
        {
            if(studioSplash!=null||EmpireRun==null||empireScale<=0)return;
            field.SetWeather(EmpireRun);
            var viewport=map.View;
            if(atlasOpen&&!EmpireEnded){DrawOverview();field.Flush(viewport);return;}
            var r=EmpireRun;
            var org=map.Origin;
            float w=viewport.width/Zoom,h=viewport.height/Zoom;
            field.Quad(map.View.center.x,map.View.center.y,map.View.width,map.View.height,0,new Rect(org.x,org.y+h,w,-h),Color.white);
            visible.Clear();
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
                    SceneryProp(Scenery.Ore,p,128);
                }
                else if(n.Fruit&&n.farm==null)SceneryProp(Scenery.Fruit,p,110);
                else
                {
                    var icon=resourceIcons[(int)n.Kind];
                    DrawProp(p,112*Zoom,112*Zoom*icon.height/icon.width,1,icon,Color.white);
                }
            }
            DrawBossWarning();
            foreach(var b in r.Buildings)
                if(InView(ScreenPoint(b.Pos))&&(!b.Enemy||field.Visible(b.Pos)))visible.Add((ScreenPoint(b.Pos),b,default,0));
            foreach(var u in r.Units)
            {
                if(u.Sheltered||(u.Enemy&&!field.Visible(u.Pos)))continue;
                var feet=ScreenPoint(r.RenderPosition(u));
                if(InView(feet))visible.Add((feet,u,default,0));
            }
            foreach(var death in r.Deaths)
            {
                var u=death.Unit;
                var p=ScreenPoint(u.Pos);
                if(!InView(p)||((u.Enemy||u.Kind==Role.Beast)&&!field.Visible(u.Pos)))continue;
                bool hero=Empire.Hero(u.Kind)||u==r.Warlord;
                DrawBody(u,p,ActorHeight(u,hero),hero,death.Life);
            }
            // Screen Y increases toward the viewer. Draw trees first at equal depth.
            visible.Sort((a,b)=>{
                int depth=a.feet.y.CompareTo(b.feet.y);
                return depth!=0?depth:(a.entity!=null).CompareTo(b.entity!=null);
            });
            foreach(var (feet,entity,tree,size) in visible)
            {
                if(entity is Empire.Unit unit)Actor(unit,feet);
                else if(entity is Empire.Building building)Structure(building,feet);
                else SceneryProp(tree,feet,size);
            }
            foreach(var fx in r.Effects)
            {
                var p=ScreenPoint(Vector2.Lerp(fx.From,fx.To,1-fx.Life/fx.Duration));
                if(InView(p))field.Quad(p.x,p.y-34,27,27,4,EmpireBatch.Tile,fx.Kind==1?jade:gold);
            }
            field.Quad(map.View.center.x,map.View.center.y,map.View.width,map.View.height,7,new Rect(org.x/16000,(org.y+h)/10000,w/16000,-h/10000),Color.white);
            DrawOrderMarker();
            if(placing.HasValue&&Empire.NeedsTown(placing.Value))
                foreach(var hall in r.Buildings)
                    if(hall.Kind==Site.Hall&&!hall.Enemy&&hall.Active&&hall.Complete)
                        TownBoundary(ScreenPoint(hall.Pos));
            if(placing.HasValue&&(!HudFrame.Contains(pointer)||(pointer.y>=HudTopEdge&&pointer.y<OrderBarTop)))
            {
                var world=map.Unproject(pointer);
                var kind=placing.Value;
                if(kind==Site.Hall)TownBoundary(pointer);
                bool valid=field.Visible(world)&&r.CanPlace(kind,world);
                Color tint=!valid?new Color(1,.3f,.16f,.75f):
                    Empire.NeedsTown(kind)&&r.NearestTown(world)==null?
                    new Color(1,.67f,.13f,.8f):new Color(.62f,1,.6f,.74f);
                BuildingProp(kind,pointer,SizeOf(kind)*Zoom,tint);
            }
            field.Flush(viewport);
        }
    }
}
