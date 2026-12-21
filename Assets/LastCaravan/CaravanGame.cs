using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame : MonoBehaviour
    {
        [SerializeField] Font displayFont;
        [SerializeField] bool legacyCaravan;
        [SerializeField] bool legacyRescue;
        Texture2D studioSplash;
        double splashEndsAt;
        public Journey Run { get; private set; }
        public int Bank { get; private set; }
        public int Training { get; private set; }
        public int Armor { get; private set; }
#if UNITY_EDITOR
        public static bool Testing;
#endif
        const string SaveKey="LastCaravan.V1.";
        bool paused, paid, pressing;
        float t,road,pinch;
        bool panning, multi;
        Vector2 previous;
        System.Collections.Generic.List<Vector2> preview;
        int drag;
        Vector2 down,pointer;
        int TrainingPrice => 100+Training*50;
        int ArmorPrice => 150+Armor*75;
        bool End => Run.Won||Run.Lost;
        bool Modal => tray!=Tray.None||ChoosingRoute||Recruiting||Overview||Run==null||End||paused||Run.Choice!=0;

        void Awake()
        {
            Application.targetFrameRate=60;
            if(!legacyRescue&&!legacyCaravan)
            {
#if UNITY_EDITOR
                if(Testing){StartEmpire(true);return;}
#endif
                BeginChanceSession();
                studioSplash=Resources.Load<Texture2D>("Convoy/StudioSplash");
                if(studioSplash==null)StartEmpire(true);
                return;
            }
            LoadArt();
            map=new CaravanMap();
            if(!legacyCaravan){BeginKingdom();return;}
#if UNITY_EDITOR
            if(Testing)return;
#endif
            Bank=PlayerPrefs.GetInt(SaveKey+"gold");
            Training=PlayerPrefs.GetInt(SaveKey+"sword");
            Armor=PlayerPrefs.GetInt(SaveKey+"armor");
        }

        void Save()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            PlayerPrefs.SetInt(SaveKey+"gold",Bank);
            PlayerPrefs.SetInt(SaveKey+"sword",Training);
            PlayerPrefs.SetInt(SaveKey+"armor",Armor);
            PlayerPrefs.Save();
        }

        void BankGold()
        {
            if(paid || Run==null || !End)return;
            Bank+=Run.Gold;
            paid=true;
            Save();
        }

        void StartRun(bool minute)
        {
            BankGold();
            tray=Tray.None;
            Run=new Journey(Training,Armor,minute);
            ChoosingRoute=continueAfterCamp=visitingCamp=Recruiting=paid=paused=Overview=false;
            map.Track(Run);
            road=t=0;
            preview=null;
            Selected=null;
            messageUntil=0;
        }

        void OnApplicationFocus(bool focused)
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            if(EmpireRun!=null)
            {
                if(!focused)SuspendEmpire();
                return;
            }
            if(Realm!=null)
            {
                if(!focused && !KingdomBlocked){Atlas=true; pressing=false;}
                return;
            }
            if(!focused && !Modal) { paused=true; pressing=false; }
        }

        void Update()
        {
            if(showingAd!=null)
            {
                if(Application.isFocused&&Time.realtimeSinceStartupAsDouble>=showDeadline)
                    FinishChance(showingAd,true);
                return;
            }
            if(studioSplash!=null)
            {
                if(splashEndsAt==0)return;
                // Prepare the map behind the splash without ticking the simulation.
                if(EmpireRun==null)StartEmpire(true);
                if(Time.realtimeSinceStartupAsDouble<splashEndsAt)return;
                Resources.UnloadAsset(studioSplash);
                studioSplash=null;
                BeginAudio();
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(settings!=SettingsPage.Closed){SettingsBack();return;}
                if(levelPicker&&(pendingLevel>=0||atlasOpen||EmpireEnded)){CloseLevelPicker();return;}
                SaveEmpire();
                Application.Quit();
                return;
            }
#endif
            if(EmpireRun!=null){EmpireUpdate();return;}
            if(Realm!=null){UpdateKingdom();return;}
            if(Input.GetKeyDown(KeyCode.Escape)&&Run!=null&&!End&&Run.Choice==0)
            {
                if(tray!=Tray.None)tray=Tray.None;
                else if(ChoosingRoute)ChoosingRoute=false;
                else if(Recruiting)LeaveCamp();
                else if(Overview) Overview=false;
                else paused=!paused;
            }
            if(Run==null){ t+=Time.deltaTime; return; }
            if(Modal)return;
            if(Input.touchCount>=2)
            {
                var distance=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);
                if(multi&&pinch>1)map.Adjust(distance/pinch);
                pinch=distance;
                multi=true;
                pressing=false;
            }
            else if(Input.touchCount==0)multi=false;
            float dt=Time.deltaTime;
            t+=dt;
            bool unlocked=Run.CastleUnlocked, fighting=Run.Boss;
            bool ambushed=Run.Ambushed;
            Run.Tick(dt);
            if(!ambushed&&Run.Ambushed)Notice("Forest ambush! Guard the wagons");
            if(!unlocked && Run.CastleUnlocked)
            {
                Notice("Castle unlocked! Find it on Map");
                messageUntil=t+4;
            }
            if(Run.Minute && Run.Boss && !fighting)
            {
                Selected=null;
                pressing=false;
                visitingCamp=continueAfterCamp=false;
                messageUntil=0;
                map.Follow();
            }
            map.Track(Run,dt);
            road=Run.Travelled;
            if(visitingCamp&&!Run.Manual)
            {
                visitingCamp=false;
                if(!End&&Run.AtCamp)OpenCamp();
            }
            if(End&&(Run.Won||Run.Revived))BankGold();
        }

        static bool Near(Vector2 p,float x,float y,float w,float h) =>
            Abs(p.x-x)<w*.5f && Abs(p.y-y)<h*.5f;

        void Travel(Vector2 pos)
        {
            if(Run.Minute&&!Run.Grid.Walkable(pos)){Notice("Choose open ground");return;}
            if(Run.Minute&&Run.CrossesRiver(pos))
            {
                ChooseCrossing(pos);
                return;
            }
            continueAfterCamp=visitingCamp=false;
            MoveTo(pos);
        }

        void MoveTo(Vector2 pos)
        {
            map.Follow();
            Run.Travel(pos);
            if(Run.Manual)preview=Run.Grid.Path(Run.Lead,Run.Destination);
        }

        bool SelectSite(Vector2 p,bool overview)
        {
            if(!Run.Minute)return false;
            for(int i=0;i<Run.Sites.Length;i++)
            {
                if(Run.Claimed[i]||!Run.Seen[i])continue;
                var point=overview?map.Mini(Run.Sites[i]):ScreenPoint(Run.Sites[i]);
                if(overview){if(!Near(p,point.x,point.y-20,122,128))continue;Travel(Run.Sites[i]);return true;}
                float height=SiteHeight;
                var label=SiteLabel(i,point);
                if(!Near(p,point.x,point.y-height/2,120,height+46)
                    &&!Near(p,label.x,label.y,170,60))continue;
                Travel(Run.Sites[i]);
                return true;
            }
            return false;
        }

        void Click(Vector2 p)
        {
            if(Run==null)
            {
                if(Near(p,800,710,380,135)) StartRun(true);
                else if(Near(p,800,833,490,83))StartRun(false);
                else if(Near(p,400,700,340,150)&&Training<8&&Bank>=TrainingPrice)
                {Bank-=TrainingPrice; Training++;Save();}
                else if(Near(p,1200,700,340,150)&&Armor<4&&Bank>=ArmorPrice)
                {Bank-=ArmorPrice; Armor++;Save();}
                return;
            }
            if(End)
            {
                if(Near(p,800,540,490,100))
                {
                    if(Run.Lost&&!Run.Revived)Run.Revive();
                    else {BankGold();Run=null;}
                }
                else if(Near(p,800,680,490,100))StartRun(Run.Minute);
                else if(Near(p,800,793,400,74)){BankGold();Run=null;}
                return;
            }
            if(paused)
            {
                if(Near(p,800,450,450,104))paused=false;
                else if(Near(p,800,590,450,104))StartRun(Run.Minute);
                else if(Near(p,800,730,450,104)){Run=null;paused=false;}
                return;
            }
            if(Run.Choice>0)
            {
                int count=Run.Choice==1?3:2;
                for(int i=0;i<count;i++)
                    if(Near(p,800+(i-(count-1)*.5f)*350,500,326,330))
                    { Run.Choose(i);break; }
                return;
            }
            if(tray!=Tray.None){TrayTap(p);return;}
            if(ChoosingRoute){CrossingTap(p);return;}
            if(Recruiting){ShopTap(p);return;}
            if(Overview)
            {
                Overview=false;
                if(Near(p,1338,819,428,115))map.Follow();
                else if(!CastleTap(p,true)&&!BridgeSign(p)&&!Visit(p,true)&&!SelectSite(p,true))Travel(map.FromMini(p));
                return;
            }
            if((map.Detached||Run.Manual)&&Near(p,Run.Minute?565:343,820,220,110))
            {
                if(map.Detached)map.Follow();else {continueAfterCamp=visitingCamp=false;Run.Follow();}
                return;
            }
            if(!(Run.Minute&&Run.Boss)&&Near(p,123,820,220,110)){Selected=null;Overview=true;return;}
            if(p.x<115&&p.y<115){paused=true;return;}
            if(p.x>1360&&p.y>635&&Run.Rescued>0){Run.Rally();return;}
            if(Run.Minute&&Near(p,343,820,210,106)){tray=Tray.Orders;return;}
            if(Run.Minute&&!Run.Boss&&Near(p,1250,817,190,104))
            {
                Selected=null;
                if(Run.Deployed){tray=Tray.Camp;return;}
                visitingCamp=continueAfterCamp=false;
                map.Follow();
                Run.ToggleCamp();
                Notice("Tap supplies to redirect workers");
                return;
            }
            if(Run.Minute&&TacticalTap(p))return;
            if(p.y<105||Run.Minute&&Run.Boss)return;
            if(drag>=0&&(p-down).sqrMagnitude>144)
            {
                Run.Guard(drag,map.Unproject(p));
                return;
            }

            var cage=ScreenPoint(Run.CagePos);
            if(Run.Cage!=0&&(Near(p,800,800,480,140)||Near(p,cage.x,cage.y-69,213,248)))
            {map.Follow();Run.Tap(Run.CagePos);}
            else
            {
                foreach(var enemy in Run.Enemies)
                {
                    if(!Near(p,ScreenPoint(enemy.Pos).x,ScreenPoint(enemy.Pos).y-46, 90,116))continue;
                    Run.Tap(enemy.Pos);
                    return;
                }
                Travel(map.Unproject(p));
            }
        }

        void OnGUI()
        {
            if(showingAd!=null)return;
            if(studioSplash!=null)
            {
                if(Event.current.type!=EventType.Repaint)return;
                float side=Min(Screen.width,Screen.height)*.55f;
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect((Screen.width-side)/2,(Screen.height-side)/2,side,side),studioSplash);
                // Count from the first painted frame, excluding initial scene loading.
                if(splashEndsAt==0)splashEndsAt=Time.realtimeSinceStartupAsDouble+1.0;
                return;
            }
            if(EmpireRun!=null)
            {
                if(empireScale>0)EmpireGUI(Event.current,empireScale,empireOrigin);
                return;
            }
            var safe=Screen.safeArea;
            float scale=Min(safe.width/1600f,safe.height/900f);
            if(scale<=0)return;
            Vector2 origin=new Vector2(safe.center.x,Screen.height-safe.center.y)-new Vector2(800,450)*scale;
            var e=Event.current;
            if(Realm!=null){KingdomGUI(e,scale,origin);return;}
            if(!Modal&&e.type==EventType.ScrollWheel)
            {
                map.Adjust(Exp(-e.delta.y*.065f));
                e.Use();
            }
            if(e.isMouse && e.button==0 && !multi)
            {
                pointer=(e.mousePosition-origin)/scale;
                if(e.type==EventType.MouseDown)
                {
                    pressing=new Rect(0,0,1600,900).Contains(pointer);
                    down=previous=pointer;
                    panning=false;
                    drag=-1;
                    if(!Modal)
                    {
                        if(Run.Minute)drag=HitHero(down);
                        else if(Vector2.Distance(down,ScreenPoint(Run.Knight.Pos)+Vector2.down*52)<77)drag=0;
                        else if(Run.Wolf.Active&&Vector2.Distance(down,ScreenPoint(Run.Wolf.Pos)+Vector2.down*52)<77)drag=1;
                    }
                }
                if(pressing&&!Modal&&drag<0&&e.type==EventType.MouseDrag&&
                    (panning||(pointer-down).sqrMagnitude>196))
                {
                    map.Pan(pointer-previous);
                    panning=true;
                    previous=pointer;
                }
                if(e.type==EventType.MouseUp&&pressing)
                {
                    pressing=false;
                    if(!panning)Click(pointer);
                }
            }
            if(e.type!=EventType.Repaint)return;
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one*scale);
            GUI.BeginGroup(new Rect(0,0,1600,900));
            Draw();
            GUI.EndGroup();
        }
    }
}
