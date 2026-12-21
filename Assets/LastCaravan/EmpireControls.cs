using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Role=LastCaravan.Empire.Role;
using Site=LastCaravan.Empire.Site;
using Resource=LastCaravan.Empire.Resource;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        bool atlasOpen,buildingMenu,boxSelect;
        enum SettingsPage { Closed, Main, ConfirmReset, ResetFailed }
        SettingsPage settings;

        void SettingsBack()
        {
            settings=settings==SettingsPage.Main?SettingsPage.Closed:SettingsPage.Main;
            pressing=false;
        }

        void SettingsTap(Vector2 p)
        {
            if(settings==SettingsPage.Main)
            {
                if(Near(p,800,420,540,104))settings=SettingsPage.ConfirmReset;
                else if(Near(p,800,568,360,104))SettingsBack();
                return;
            }
            if(Near(p,570,568,360,104))SettingsBack();
            else if(Near(down,1030,568,360,104)&&Near(p,1030,568,360,104))ResetEmpire();
        }

        const double SelectionDelay=.4;
        double selectionReadyAt;
        bool HoldReady=>Time.realtimeSinceStartupAsDouble>=selectionReadyAt;
        bool EmpireEnded=>EmpireRun.Lost||EmpireRun.Won;
        Site? placing;
        Vector2 cameraAnchor,boxStart;
        readonly List<Empire.Unit> selection=new(60);
        Empire.Building estate;
        Empire.Building healthPreview;
        float healthPreviewUntil;
        Empire.Unit tracking;
        Empire.Unit Labor=>selection.Count>0&&selection[0].Kind==Role.Worker?selection[0]:null;
        bool assigned;
        float nextSiegeHintUntil;
        public void CenterEmpire(Vector2 p)
        {
            cameraAnchor=p;
            map.SetEmpire(p,false);
            tracking=null;
        }
        void ClearOrder()
        {
            lastSoldier=null;armyPanel=false;armyFilter=null;
            selection.Clear();estate=null;trading=false;buildingMenu=false;placing=null;
        }
        void EmpireUpdate()
        {
            FitEmpire();
            var r=EmpireRun;
            if(settings!=SettingsPage.Closed)
            {
                if(Input.GetKeyDown(KeyCode.Escape))SettingsBack();
                return;
            }
            if(levelPicker)
            {
                if(Input.GetKeyDown(KeyCode.Escape))CloseLevelPicker();
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)&&!EmpireEnded)
            {
                SaveEmpire();
                if(atlasOpen)atlasOpen=false;
                else if(placing.HasValue||buildingMenu||estate!=null||selection.Count>0)ClearOrder();
                else atlasOpen=true;
            }
            if(r.Lost)UpdateChanceLoad();
            if(EmpireEnded||atlasOpen||empireScale<=0)return;
            t+=Time.deltaTime;
            if(buildingMenu)return;
            if(Input.touchCount>=2)
            {
                var a=Input.GetTouch(0).position;
                var b=Input.GetTouch(1).position;
                float dist=Vector2.Distance(a,b);
                var mid=(a+b)*.5f;
                if(multi&&pinch>0)
                {
                    map.Adjust(dist/pinch);
                    var delta=mid-touchCenter;
                    map.Pan(new Vector2(delta.x,-delta.y)/empireScale);
                    tracking=null;
                }
                lastSoldier=null;multi=true;pinch=dist;touchCenter=mid;pressing=boxSelect=panning=false;
            }
            else if(Input.touchCount==0)multi=false;
            if(!multi)
            {
                Vector2 keys=new((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                    (Input.GetKey(KeyCode.S)?1:0)-(Input.GetKey(KeyCode.W)?1:0));
                if(keys!=Vector2.zero){tracking=null;map.Pan(-keys.normalized*(920*Time.unscaledDeltaTime));}
            }
            bool guarded=r.BossAlive;
            int previous=r.Freed;
            r.Tick(Time.deltaTime);
            if(guarded&&!r.BossAlive&&!EmpireEnded)Notice("Boss defeated! Destroy the final capital");
            if(previous!=r.Freed&&!EmpireEnded)
            {
                Notice("Castle secured!  +100 wood, food and gold");
                messageUntil=t+5;
                nextSiegeHintUntil=t+11;
                field.Reveal(r);
                SaveEmpire();
            }
            if(EmpireEnded)
            {
                RecordOutcome();
                SaveEmpire();
            }
            for(int i=selection.Count-1;i>=0;i--)if(!selection[i].Active||selection[i].Sheltered)selection.RemoveAt(i);
            if(armyPanel&&selection.Count==0)ClearOrder();
            if((estate!=null&&!estate.Active)||(placing.HasValue&&Labor==null))ClearOrder();
            if(tracking!=null&&tracking.Active)cameraAnchor=r.RenderPosition(tracking);
            map.ScrollEmpire(cameraAnchor,Time.unscaledDeltaTime);
            if(r.Time>=revealAt)
            {
                revealAt=r.Time+.2f;
                field.Reveal(r);
            }
        }
        void EmpireGUI(Event e,float fit,Vector2 origin)
        {
            bool allowPan=!levelPicker&&!EmpireEnded&&!atlasOpen&&!buildingMenu;
            if(allowPan&&e.type==EventType.ScrollWheel)
            {
                map.Adjust(Exp(-e.delta.y*.065f));e.Use();
            }
            if(!multi&&e.isMouse)
            {
                pointer=(e.mousePosition-origin)/fit;
                if(e.type==EventType.MouseDown)
                {
                    pressing=map.View.Contains(pointer);
                    selectionReadyAt=allowPan&&e.button==0&&!placing.HasValue&&!e.alt
                        ?Time.realtimeSinceStartupAsDouble+SelectionDelay:double.PositiveInfinity;
                    down=pointer;previous=down;boxStart=map.Unproject(down);
                    panning=boxSelect=false;
                }
                if(pressing&&allowPan&&e.type==EventType.MouseDrag&&(panning||boxSelect||(pointer-down).sqrMagnitude>196))
                {
                    if(!boxSelect&&!panning)
                    {
                        lastSoldier=null;
                        boxSelect=HoldReady&&!e.alt;
                        panning=!boxSelect;
                    }
                    if(panning){map.Pan(pointer-previous);tracking=null;}
                    previous=pointer;
                }
                if(pressing&&e.type==EventType.MouseUp)
                {
                    pressing=false;
                    if(boxSelect&&allowPan)
                    {
                        ClearOrder();
                        var a=Vector2.Min(boxStart,map.Unproject(pointer));
                        var b=Vector2.Max(boxStart,map.Unproject(pointer));
                        foreach(var u in EmpireRun.Units)
                        {
                            if(u.Sheltered||u.Enemy||u.Kind==Role.Beast)continue;
                            var feet=EmpireRun.RenderPosition(u);
                            if(feet.x>=a.x&&feet.y>=a.y&&feet.x<=b.x&&feet.y<=b.y)selection.Add(u);
                        }
                        if(selection.Count==0)Notice("Hold, then drag around friendly units");
                    }
                    else if(!panning&&!HoldReady&&e.button==0)EmpireTap(pointer);
                    boxSelect=panning=false;
                }
            }
            if(e.type!=EventType.Repaint)return;
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(fit,fit,1));
            EmpireHud();
        }

        Empire.Unit FreeWorker(Vector2 p)
        {
            Empire.Unit best=null;
            float distance=float.MaxValue;
            foreach(var u in EmpireRun.Units)
            {
                if(u.Sheltered||u.Fleeing||u.Enemy||u.Kind!=Role.Worker||u.Task!=Empire.Job.Idle)continue;
                float d=(u.Pos-p).sqrMagnitude;
                if(d<distance){best=u;distance=d;}
            }
            return best;
        }

        bool ShowSiegeOrder=>!atlasOpen&&!buildingMenu&&!placing.HasValue&&estate==null&&
            selection.Count==0&&t>=messageUntil;

        void SelectUnit(Empire.Unit u)
        {
            bool deselect=selection.Count==1&&selection[0]==u;
            ClearOrder();if(!deselect)selection.Add(u);
        }
        void March(Vector2 p,Empire.Entity target=null)
        {
            if(selection.Count==0){Notice("Select an army first");return;}
            var r=EmpireRun;
            int row=CeilToInt(Sqrt(selection.Count));
            int count=0;
            foreach(var u in selection)
            {
                var offset=new Vector2(count%row-(row-1)*.5f,count/row-(row-1)*.5f)*54;
                if(target!=null?r.Attack(u,target):r.Move(u,r.Map.Snap(p+offset)))count++;
            }
            if(count>0)
            {
                markedPoint=p;markedTarget=target;markerUntil=t+1.4f;
                tracking=selection[0];map.Follow();ClearOrder();
                messageUntil=0;
            }
            else Notice(r.Error);
        }

        void EmpireTap(Vector2 p)
        {
            var r=EmpireRun;
            if(settings!=SettingsPage.Closed){SettingsTap(p);return;}
            if(levelPicker){LevelTap(p);return;}
            if(EmpireEnded)
            {
                if(Near(p,600,680,374,104))PlayLevel(EndLevel);
                else if(Near(p,1010,680,330,104))levelPicker=true;
                else if(Near(down,800,556,570,88)&&Near(p,800,556,570,88))ShowChance();
                return;
            }
            bool onHud=HudFrame.Contains(p);
            if(onHud&&p.x<117&&p.y<112){lastSoldier=null;atlasOpen=!atlasOpen;buildingMenu=false;return;}
            if(atlasOpen)
            {
                if(Near(p,1346,78,310,87)){settings=SettingsPage.Main;return;}
                if(Near(p,942,78,310,87)){levelPicker=true;return;}
                if(Near(p,SoundX,SoundY,SoundWidth,108)){ToggleSound();return;}
                if(overviewRect.Contains(p))
                {
                    var target=Vector2.Scale(p-overviewRect.position,new Vector2(16000/overviewRect.width,10000/overviewRect.height));
                    if(selection.Count>0&&!placing.HasValue&&Labor==null)
                    {
                        bool assault=Vector2.Distance(target,r.Rival.Pos)<550;
                        March(target,assault?r.Rival:null);
                    }
                    else CenterEmpire(target);
                    atlasOpen=false;
                }
                else if(Near(p,1360,767,350,91)){CenterEmpire(r.Capital.Pos);atlasOpen=false;}
                return;
            }
            if(buildingMenu)
            {
                for(int i=0;i<Empire.BuildPlans.Length;i++)
                {
                    Site kind=Empire.BuildPlans[i];
                    if(r.Age<Empire.Cost(kind).Age||!Near(p,PlanPos(i).x,PlanPos(i).y,PlanWidth,PlanHeight))continue;
                    if(!r.Afford(Empire.Cost(kind))){Notice("Check age and supplies");return;}
                    buildingMenu=false;placing=kind;messageUntil=0;return;
                }
                buildingMenu=false;return;
            }
            if(onHud&&p.y<HudTopEdge)return;
            if(ShowBossBar&&Near(p,800,147,968,100))return;
            if(ShowSiegeOrder&&Near(p,1380,OrderBarY,310,OrderBarHeight)&&r.SiegeReady(selection))
            {
                March(r.Rival.Pos,r.Rival);
                return;
            }
            if(placing.HasValue)
            {
                if(Near(p,1450,OrderBarY,235,OrderBarHeight)){ClearOrder();return;}
                Vector2 site=map.Unproject(p);
                if(!field.Visible(site)){Notice("Scout this location first");return;}
                if(r.Build(Labor,placing.Value,site)==null)Notice(r.Error);
                else {ClearOrder();messageUntil=0;}
                return;
            }
            if(onHud&&ArmyTap(p))return;
            if(onHud&&(estate!=null||selection.Count!=0)&&p.y>=OrderBarTop)
            {
                if(p.x>1325){if(trading)trading=false;else ClearOrder();return;}
                int slot=RoundToInt((p.x-200)/313f);
                if(slot>=0&&slot<4)ContextOrder(slot);
                return;
            }
            var world=map.Unproject(p);
            Empire.Unit hit=null;
            float best=53;
            foreach(var u in r.Units)
            {
                if(u.Sheltered)continue;
                if((u.Enemy||u.Kind==Role.Beast)&&!field.Visible(u.Pos))continue;
                var feet=ScreenPoint(r.RenderPosition(u));
                float d=Vector2.Distance(p,feet+Vector2.down*22);
                if(u==r.Boss)
                {
                    float height=ActorHeight(u,true);
                    d=Vector2.Distance(p,feet+Vector2.down*(height*.46f))*53/Max(53,height*.5f);
                }
                if(d<best){hit=u;best=d;}
            }
            if(hit!=null)
            {
                if(hit.Enemy||hit.Kind==Role.Beast)
                {
                    if(selection.Count==0)Notice("Select soldiers or hunters first");
                    else March(hit.Pos,hit);
                }
                else TapFriendly(hit,Time.realtimeSinceStartupAsDouble);
                return;
            }
            foreach(var b in r.Buildings)
            {
                if(b.Enemy&&!field.Visible(b.Pos))continue;
                var q=ScreenPoint(b.Pos);
                float size=SizeOf(b.Kind)*Zoom;
                if(!Near(p,q.x,q.y-size*.26f,size,size))continue;
                healthPreview=b;
                healthPreviewUntil=Time.unscaledTime+3f;
                if(b.Enemy){March(b.Pos,b);return;}
                if(Labor!=null&&b.HP<b.MaxHP&&r.Repair(Labor,b))
                {ClearOrder();messageUntil=0;return;}
                if(b.Kind==Site.Farm&&b.Complete&&Labor!=null)
                {
                    GatherResource(b.crop,true);
                    return;
                }
                ClearOrder();estate=b;return;
            }
            if((selection.Count==0||Labor!=null)&&OrderWildlife(world))return;
            foreach(var n in r.Nodes)
            {
                if(n.Wildlife!=Empire.Catch.None||n.Remaining<=0)continue;
                Vector2 offset=world-n.Pos;
                bool grove=n.Kind==Resource.Wood&&Abs(offset.x)<117&&offset.y> -179&&offset.y<52;
                if(!grove&&(offset+Vector2.up*25).sqrMagnitude>85*85)continue;
                GatherResource(n);
                return;
            }
            if(selection.Count>0)March(world);
            else if(estate!=null)ClearOrder();
            else {cameraAnchor=world;tracking=null;map.Follow();}
        }

        void GatherResource(Empire.Node n,bool farm=false)
        {
            if(n==null||n.Remaining<=0){Notice("No food ready to harvest");return;}
            var r=EmpireRun;
            int count=0;
            foreach(var u in selection)if(u.Kind==Role.Worker&&r.Gather(u,n))count++;
            if(count==0&&selection.Count==0)
            {
                var worker=FreeWorker(n.Pos);
                if(worker!=null&&r.Gather(worker,n))count++;
            }
            if(count>0)
            {
                assigned=true;ClearOrder();messageUntil=0;
                if(r.RegionalBonus(n))Notice(WorkPerks[r.Level]+"   •   10% faster here");
                else if(farm)Notice(count==1?"Worker assigned to farm":count+" workers assigned to farm");
            }
            else if(farm&&selection.Count==0)Notice("No idle worker. Select a worker, then tap the farm");
            else Notice("Choose a worker to gather here");
        }
    }
}
