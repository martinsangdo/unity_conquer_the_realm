using UnityEngine;
using static UnityEngine.Mathf;
using Role=LastCaravan.Empire.Role;
using Site=LastCaravan.Empire.Site;
using Resource=LastCaravan.Empire.Resource;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly Rect HudFrame=new(0,0,1600,900);
        const float HudTopEdge=88, OrderBarHeight=100, OrderBarY=891-OrderBarHeight/2;
        const float OrderBarTop=OrderBarY-OrderBarHeight/2, ArmyActionsY=OrderBarTop-54;
        static readonly Rect overviewRect=new(50,175,1040,650);
        static readonly string[] siteNames={"Town Hall","House","Farm","Lumber mill","Gold mine","Barracks","Archery","Watchtower","Blacksmith","Castle","Academy","Market","Monument"};
        static readonly string[] siteUse={"Trade + expand town","6 more people","Produce food","+4 wood per delivery","+4 gold per delivery","Train + upgrade","Archers","Defend","Weapons","Elites + heroes","Mages + healers","Exchange","Hold for 120s"};
        static readonly string[] ageNames={"","Village","Fortress","Kingdom"};
        const float PlanWidth=296,PlanHeight=205;
        static Vector2 PlanPos(int i)=>new(176+i%5*312,389+231*(i/5));
        bool trading;
        static string CostText(Empire.Price c)=>(c.Wood>0?c.Wood+"W  ":"")+(c.Food>0?c.Food+"F  ":"")+(c.Gold>0?c.Gold+"G":"");
        void TownIcon(int index,float x,float y,float w)
        {
            bool resource=index>=siteNames.Length;
            var rect=resource?resourceIcons[index-siteNames.Length]:BuildingUV((Site)index);
            float h=w*Min(1.2f,rect.height/rect.width);
            GUI.DrawTextureWithTexCoords(new Rect(x-w/2,y-h/2,w,h),resource?town:field.Buildings,rect);
        }
        void EmpireHud()
        {
            var r=EmpireRun;
            if(settings!=SettingsPage.Closed){DrawSettings();return;}
            if(levelPicker){DrawLevels();return;}
            if(EmpireEnded)
            {
                Box(map.View.center.x,map.View.center.y,map.View.width,map.View.height,new Color(.02f,.04f,.09f,.54f));
                Plate(800,453,838,633,false,55);
                Text(r.Won?"Empire victorious!":"Your kingdom fell",800,253,69,gold);
                Text(r.Result,800,348,42);
                Text($"{r.ProsperousTowns} prosperous towns     •     {FloorToInt(r.Time/60):00}:{FloorToInt(r.Time%60):00}",800,450,37);
                if(ChanceAvailable)
                {
                    Text("Second Chance  •  +30 wood and +20 food",800,492,31,jade);
                    Plate(800,556,570,88);
                    Text("Watch ad & retry",800,556,40);
                }
                else Text(r.Won?LevelNames[r.Level]:"Train soldiers and defend the Town Hall",800,554,35,jade);
                Button(!r.Won?"Free Retry":EndLevel==r.Level?"Play again":"Next level",600,680,374,true);
                Button("Levels",1010,680,330,true);
                return;
            }
            if(atlasOpen){EmpireAtlas();return;}
            foreach(var b in r.Buildings)
            {
                if(b.Occupants==0)continue;
                var p=ScreenPoint(b.Pos);
                if(!InView(p))continue;
                Box(p.x,p.y+54,160,36,navy,16);
                Text($"{b.Occupants} sheltered",p.x,p.y+54,25,jade);
            }
            if(pressing&&!boxSelect&&!panning&&HoldReady)
            {
                float x=Clamp(down.x,175,1425),y=Clamp(down.y<180?down.y+90:down.y-90,130,760);
                Plate(x,y,335,65,false,28);
                Text("Drag to select",x,y,34,gold);
            }
            if(boxSelect)
            {
                Vector2 center=(pointer+down)/2;
                Box(center.x,center.y,Abs(pointer.x-down.x),Abs(pointer.y-down.y),new Color(.1f,.9f,.83f,.33f));
            }
            Sprite(hud,5,65,51,76,76);
            Plate(512,49,745,64,false,29);
            for(int i=0;i<3;i++)
            {
                float x=186+i*245;
                TownIcon(siteNames.Length+i,x,48,49);
                Text(i==0?"Wood "+r.Wood:i==1?"Food "+r.Food:"Gold "+r.Gold,x+112,49,30,i==2?gold:cream);
            }
            Plate(1245,45,651,80,false,29);
            int workers=r.Workers+r.QueuedWorkers;
            int reserved=r.Population+r.QueuedPopulation;
            Text($"{ageNames[r.Age]}   •   Housing {reserved}/{r.Limit}   •   {r.ProsperousTowns}/5 towns",1245,28,27);
            Text($"Workers {workers}/{Empire.WorkerCap}     •     Army {reserved-workers}/{Empire.MilitaryCap}",1245,61,28,gold);
            if(buildingMenu){Plans();return;}
            if(!armyPanel&&(estate!=null||selection.Count>0||placing.HasValue))OrdersHud();
            if(!placing.HasValue)DrawArmy();
            string cue=null;
            if(t<messageUntil)cue=message;
            else if(placing.HasValue)cue="Tap open ground for "+siteNames[(int)placing.Value];
            else if(r.Capital.Flash>0)cue="Capital under attack!";
            else if(r.MonumentTime>0)cue="Defend the monument    "+CeilToInt(Empire.MonumentGoal-r.MonumentTime)+"s";
            else if(r.WeatherActive&&field.Visible(r.WeatherCenter)&&
                map.View.Overlaps(WeatherBounds(r)))
                cue=Squalls[r.Level]+"  •  Both sides move 10% slower in ring  •  "+CeilToInt(r.WeatherLeft)+"s";
            else if(armyPanel)cue="Tap ground to move   •   Tap an enemy to attack";
            else if(estate!=null&&estate.Kind==Site.Castle&&estate.Complete)
                cue="King: melee   •   Ranger: long range   •   One each";
            else if(selection.Count==1&&selection[0].Kind==Role.Scout)
                cue="Tap the fog to explore   •   Scout has wider vision";
            else if(selection.Count==1&&Soldier(selection[0]))
                cue="Double-tap for nearby troops of this type";
            else if(Labor!=null&&Labor.Task==Empire.Job.Idle)
                cue="Tap a gold deposit to mine   •   Workers can share it";
            else if(selection.Count==0&&estate==null)
            {
                if(r.Time<6&&!assigned)cue="Tap the Scout with the shield to explore";
                else if(r.Time<12)cue=HuntHints[r.Level];
                else if(!r.Map.Legacy&&r.Time<18)cue=TerrainHints[r.Level]+"   •   "+WorkPerks[r.Level]+" 10% faster";
                else if(!assigned&&r.Time<40)cue="Tap a group of trees to gather wood";
                else if(assigned&&r.Time<30)cue="Tap a worker to build   •   Tap the hall to train";
                else if(r.RaidIn<12)cue="Enemy raid gathering";
                else if(r.Freed>0&&t<nextSiegeHintUntil)cue=r.BossAlive
                    ?$"{BossNames[r.Level]} guards Rival {Empire.KingdomCount}   •   Select Army"
                    :"Select Army, then tap Rival on the map";
            }
            if(cue==null&&selection.Count==0&&estate==null&&r.Time>=30&&r.Time<46)
                cue="Drag to pan   •   Hold, then drag to select troops";
            bool bossBar=ShowBossBar;
            if(bossBar)
            {
                DrawBossBar();
                if(r.BossCastRemaining>0&&t>=messageUntil&&r.Capital.Flash<=0&&!armyPanel)
                    cue=BossTips[r.Level];
            }
            if(cue!=null)
            {
                bool control=selection.Count>0||estate!=null;
                float y=control?(bossBar?231:133):842;
                Box(800,y,armyPanel?900:720,54,navy,23);
                Text(cue,800,y,30,gold);
            }
            if(ShowSiegeOrder&&r.SiegeReady(out int guards))
            {
                Plate(1380,OrderBarY,274,76,true,30);
                Text(r.BossAlive?"Attack Boss":"Attack Rival",1380,OrderBarY-16,31);
                Text(guards==2?"2 stay home":guards==1?"1 stays home":"No home guard",1380,OrderBarY+16,24,cream);
            }
            EmpireWarnings();
        }
        Rect WeatherBounds(Empire r)
        {
            float radius=Empire.WeatherRadius*Zoom;
            return new Rect(ScreenPoint(r.WeatherCenter)-Vector2.one*radius,Vector2.one*(2*radius));
        }
        void Plans()
        {
            Box(map.View.center.x,(114+map.View.yMax)/2,map.View.width,map.View.yMax-114,new Color(.02f,.055f,.12f,.9f));
            Text("Choose a building",800,165,51,gold);
            Text(t<messageUntil?message:"W  Wood     F  Food     G  Gold     •     Tap outside a card to return",800,218,30);
            for(int i=0;i<Empire.BuildPlans.Length;i++)
            {
                Site kind=Empire.BuildPlans[i];
                var price=Empire.Cost(kind);
                if(EmpireRun.Age<price.Age)continue;
                int id=(int)kind;
                Vector2 p=PlanPos(i);
                Plate(p.x,p.y,PlanWidth,PlanHeight,false,27);
                TownIcon(id,p.x-97,p.y-35,80);
                Text(siteNames[id],p.x+40,p.y-51,28);
                Text(CostText(price),p.x+40,p.y-9,22,EmpireRun.Afford(price)?jade:Color.gray);
                Text(siteUse[id],p.x,p.y+53,25,gold);
            }
            if(EmpireRun.Age<3)
                Text(EmpireRun.Age==1?"Age 2 unlocks new Town Halls":"Age 3 unlocks Castles, Academies and Monuments",800,790,30,gold);
        }

        enum Action { None,Build,Stop,Train,Blocked,Advance,Smith,OpenTrade,Trade,Idle,Harvest }
        readonly struct Option
        {
            public readonly string label,info;
            public readonly Action action;
            public readonly Role role;
            public readonly Resource sell,buy;
            public Option(string label,string info,Action action,Role role=default,Resource sell=default,Resource buy=default)
            {this.label=label;this.info=info;this.action=action;this.role=role;this.sell=sell;this.buy=buy;}
        }
        Option ChoiceAt(int slot)
        {
            var r=EmpireRun;
            Option Train(Role role)
            {
                bool hero=role==Role.King||role==Role.Ranger;
                string reason=hero?r.HeroStatus(role):"";
                if(reason=="")reason=r.PopulationBlock(role);
                string label=(hero?"Recruit ":"Train ")+role;
                return reason==""?new(label,CostText(Empire.Cost(role)),Action.Train,role):
                    new(label,reason,Action.Blocked,role);
            }
            if(estate==null)
            {
                if(slot==0&&Labor!=null)return new("Build","Choose a site",Action.Build);
                if(slot==1)return new("Stop","Hold position",Action.Stop);
                if(slot==2&&Labor!=null)return new("Idle worker","Select next",Action.Idle);
                return default;
            }
            if(!estate.Complete)return default;
            switch(estate.Kind)
            {
                case Site.Farm:
                    if(slot==0)return new("Harvest","Use idle worker",Action.Harvest);
                    break;
                case Site.Hall:
                    if(trading)goto case Site.Market;
                    if(slot==0)return Train(Role.Worker);
                    if(slot==1&&r.Age<3)return new("Age "+(r.Age+1),CostText(r.AgeCost),Action.Advance);
                    if(slot==2)return new("Trade","Exchange goods",Action.OpenTrade);
                    if(slot==3)return new("Idle worker","Find one",Action.Idle);
                    break;
                case Site.Barracks:
                    if(slot==0)return Train(Role.Knight);
                    if(slot==1)return Train(Role.Scout);
                    if(slot==2)return Train(Role.Archer);
                    if(slot==3&&r.Upgrades<3)return r.Age<r.UpgradeCost.Age?
                        new("Attack +20%","Requires Age 2",Action.Blocked):
                        new("Attack +20%",CostText(r.UpgradeCost),Action.Smith);
                    break;
                case Site.Range:if(slot==0)return Train(Role.Archer);break;
                case Site.Castle:
                    if(slot==0)return Train(Role.Elite);
                    if(slot==1||slot==2)return Train(slot==1?Role.King:Role.Ranger);
                    break;
                case Site.Academy:if(slot<2)return Train(slot==0?Role.Mage:Role.Healer);break;
                case Site.Smith:if(slot==0&&r.Upgrades<3)return new("Attack +20%",CostText(r.UpgradeCost),Action.Smith);break;
                case Site.Market:
                    Resource sell=slot==0?Resource.Wood:slot==1?Resource.Food:Resource.Gold;
                    Resource buy=slot<2?Resource.Gold:slot==2?Resource.Food:Resource.Wood;
                    return new("Sell 50 "+sell,"Get 30 "+buy,Action.Trade,default,sell,buy);
            }
            return default;
        }
        void ContextOrder(int index)
        {
            var opt=ChoiceAt(index);
            var r=EmpireRun;
            bool ok=true;
            switch(opt.action)
            {
                case Action.Build:buildingMenu=true;messageUntil=0;return;
                case Action.Train:ok=r.Train(estate,opt.role);if(ok)messageUntil=0;break;
                case Action.Blocked:Notice(opt.info);return;
                case Action.Advance:ok=r.AgeUp();if(ok)Notice(ageNames[r.Age]+" age reached");break;
                case Action.Smith:ok=r.Upgrade();if(ok)Notice("Attack improved");break;
                case Action.OpenTrade:trading=true;messageUntil=0;return;
                case Action.Trade:ok=r.Trade(opt.sell,opt.buy);if(ok)messageUntil=0;break;
                case Action.Stop:foreach(var u in selection)r.Stop(u);tracking=null;ClearOrder();return;
                case Action.Harvest:GatherResource(estate.crop,true);return;
                case Action.Idle:
                    var worker=FreeWorker(r.Capital.Pos);
                    if(worker==null){Notice("All workers busy");return;}
                    CenterEmpire(worker.Pos);ClearOrder();selection.Add(worker);return;
            }
            if(!ok)Notice(r.Error);
        }

        void OrdersHud()
        {
            Box(800,OrderBarY,1580,OrderBarHeight,new Color(.04f,.09f,.18f,.94f),34);
            Plate(1450,OrderBarY,196,72);Text(trading?"Back":"Cancel",1450,OrderBarY,34);
            if(placing.HasValue)
            {
                var p=map.Unproject(pointer);
                string issue=!field.Visible(p)?"Send a scout to reveal this area":EmpireRun.PlacementError(placing.Value,p);
                if(issue.Length==0&&Empire.NeedsTown(placing.Value)&&EmpireRun.NearestTown(p)==null)
                    issue="Outside town range    •    Build a Town Hall nearby";
                Text(issue.Length==0?"Choose a location    •    Drag to pan":issue,663,OrderBarY,34);
                return;
            }
            string label;
            if(estate!=null)
            {
                label=trading?"Town Hall   •   Trade":siteNames[(int)estate.Kind]+"   •   "+(!estate.Complete?"Building "+FloorToInt(estate.Progress*100)+"%":
                    !estate.Connected?"Needs nearby Town Hall":
                    estate.Training.HasValue&&estate.TrainProgress>=1?"Waiting for space":
                    estate.Training.HasValue?"Training "+estate.Training+" "+FloorToInt(100*estate.TrainProgress)+"%":
                    estate.Kind==Site.Farm?(estate.crop?.Remaining??0)+" food available":
                    estate.Kind==Site.Hall?estate.Prosperous?"Prosperous":"Add house + farm nearby":siteUse[(int)estate.Kind]);
            }
            else if(selection.Count==1&&Labor!=null&&Labor.Source?.Kind==Resource.Gold)
                label="Mining   •   "+Labor.Source.Remaining+" gold left";
            else if(selection.Count==1&&Labor!=null&&Labor.Task==Empire.Job.Gather&&Labor.Source!=null&&Labor.Source.Wildlife!=Empire.Catch.None)
                label=Labor.Source.Wildlife==Empire.Catch.Fish?"Fishing   •   "+Labor.Source.Remaining+" food left":"Hunting   •   "+PreyName(Labor.Source.Wildlife);
            else label=selection.Count==1?selection[0].Kind+"    •    "+selection[0].Task:selection.Count+" units selected";
            Box(802,OrderBarTop-36,632,51,navy,22);Text(label,802,OrderBarTop-37,28);
            for(int i=0;i<4;i++)
            {
                var option=ChoiceAt(i);
                if(option.action==Action.None)continue;
                float x=200+i*313;
                bool blocked=option.action==Action.Blocked;
                Plate(x,OrderBarY,256,76,!blocked);
                Text(option.label,x,OrderBarY-16,30,blocked?Color.gray:cream);
                Text(option.info,x,OrderBarY+16,24,blocked?gold:cream);
            }
        }

        Vector2 AtlasPoint(Vector2 p)=>overviewRect.position+Vector2.Scale(p,new Vector2(overviewRect.width/16000,overviewRect.height/10000));
        void DrawSettings()
        {
            Box(800,450,map.View.width,map.View.height,new Color(.02f,.04f,.09f,.88f));
            Plate(800,450,1100,480,false,45);
            if(settings==SettingsPage.Main)
            {
                Text("Settings",800,290,56,gold);
                Button("Reset Game & Levels",800,420,540);
                Button("Back",800,568,360,true);
                return;
            }
            bool failed=settings==SettingsPage.ResetFailed;
            Text(failed?"Reset failed":"Reset game and levels?",800,300,52,gold);
            Text(failed?"Could not erase your save. Your game is still paused.":
                "This permanently erases your saved game.",800,395,36);
            Text("All five levels will be available to start fresh.",800,452,34,cream);
            Button("Cancel",570,568,360,true);
            Button(failed?"Retry":"Erase Save",1030,568,360);
        }

        void EmpireAtlas()
        {
            var r=EmpireRun;

            Plate(65,65,90,90);Text(">",65,64,50);
            Text(LevelNames[r.Level],292,56,35,gold);
            Plate(942,78,310,87,true);
            Text("Levels",942,78,39);
            Plate(1346,78,310,87);Text("Settings",1346,78,39);
            Text("Paused",292,100,31,cream);
            Plate(SoundX,SoundY,SoundWidth,87,soundEnabled);
            Text(soundEnabled?"Sound On":"Sound Off",SoundX,SoundY,39);
            foreach(var b in r.Buildings)
            {
                if(b.Enemy&&!b.Capital&&!field.Visible(b.Pos))continue;
                var p=AtlasPoint(b.Pos);
                if(b.Kind==Site.Hall)
                {
                    if(b.Prosperous)Box(p.x,p.y,57,57,jade,28);
                    if(b.Enemy&&b.Capital)
                    {
                        float h=55*FortressAspect;
                        GUI.DrawTextureWithTexCoords(new Rect(p.x-27.5f,p.y-h/2,55,h),field.Fortresses,FortressUV);
                    }
                    else TownIcon(0,p.x,p.y,51);
                }
                else if(!b.Enemy&&b.Kind==Site.Castle)
                {
                    Box(p.x,p.y,48,48,jade,24);
                    TownIcon((int)Site.Castle,p.x,p.y,42);
                }
                else Box(p.x,p.y,13,13,b.Connected?gold:scarlet,2);
                if(b.Capital)Text(b.Enemy?$"Rival {r.Freed+1}":"Home",p.x,p.y+39,29,b.Enemy?scarlet:cream);
            }
            foreach(var u in r.Units)
            {
                if(u.Sheltered||u.Kind==Role.Beast||u.Enemy&&!field.Visible(u.Pos))continue;
                var p=AtlasPoint(u.Pos);Box(p.x,p.y,9,9,u.Enemy?scarlet:Color.cyan,5);
            }
            var a=AtlasPoint(map.Origin);var btm=AtlasPoint(map.Unproject(map.View.max));
            Vector2 top=new(btm.x,a.y),bottom=new(a.x,btm.y);
            Line(a,top,3,cream);Line(top,btm,3,cream);Line(btm,bottom,3,cream);Line(bottom,a,3,cream);
            Text("Paths to victory",1346,188,43,gold);
            Text($"Liberated  {r.Freed}/{Empire.KingdomCount} kingdoms",1346,266,32);
            string siegeGoal=r.Freed<Empire.KingdomCount-1?$"Boss guards Rival {Empire.KingdomCount}":
                r.BossAlive?"Defeat "+BossNames[r.Level]+" first":"Destroy the final capital";
            Text(siegeGoal,1346,307,27,jade);
            Text("Grow 5 prosperous towns",1346,375,32);
            Text("Town radius 1,650",1346,414,28,jade);
            Text("Defend a monument",1346,505,32);
            Text("Hold for 120 seconds",1346,545,28,jade);
            Text("Halls at least 1,000 apart",1346,628,27);
            Text("House + farm within 750",1346,665,27);
            Button("Go home",1360,767,350,true);
            Text(selection.Count>0&&Labor==null?"Tap map to march or tap Rival to attack":"Tap map to explore   •   Tap > to resume",570,862,32);
        }

    }
}
