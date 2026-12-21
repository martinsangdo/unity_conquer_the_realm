using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        public Kingdom Realm {get;private set;}
        public bool Atlas {get;private set;}
        bool KingdomBlocked=>Atlas||Realm.Building>=0||Realm.Lost||Realm.Won;
        Vector2 touchCenter;
        bool steering;
        float finishTime, restoredAt;
        int recentSite, bestStars;
        const string StarKey="KingdomReborn.Valley.Stars";

        void BeginKingdom()
        {
            Realm=new Kingdom();
            map.TrackKingdom(Realm,0,true);
            Atlas=multi=pressing=steering=false;
            preview=null;
            t=finishTime=messageUntil=0;
            recentSite=-1;
#if UNITY_EDITOR
            if(Testing)return;
#endif
            bestStars=PlayerPrefs.GetInt(StarKey,0);
        }

        void UpdateKingdom()
        {
            var r=Realm;
            if(Input.GetKeyDown(KeyCode.Escape)&&!r.Won&&!r.Lost)
            {
                if(r.Building>=0)r.Skip();
                else Atlas=!Atlas;
                pressing=false;
            }
            if(r.Won){finishTime+=Time.deltaTime;return;}
            if(KingdomBlocked)return;
            if(Input.touchCount>=2)
            {
                var a=Input.GetTouch(0).position;
                var b=Input.GetTouch(1).position;
                var midpoint=(a+b)*.5f;
                float distance=Vector2.Distance(a,b);
                if(multi && pinch>1)
                {
                    map.Adjust(distance/pinch);
                    var delta=midpoint-touchCenter;
                    if(delta.sqrMagnitude>1)map.Pan(new Vector2(delta.x,-delta.y)/Min(Screen.safeArea.width/1600,Screen.safeArea.height/900));
                }
                multi=true;pinch=distance;touchCenter=midpoint;
                pressing=steering=false;
            }
            else if(Input.touchCount==0)multi=false;
            if(pressing&&steering)r.Travel(TravelGoal(map.Unproject(pointer)));
            bool bossBefore=r.Boss;
            int rescued=r.Rescued;
            float dt=Time.deltaTime;
            t+=dt;
            r.Tick(dt);
            if(r.Rescued>rescued)Notice(r.Rescued==1?"Archers joined!   Tap to move":"Reinforcements joined!");
            if(!bossBefore&&r.Boss){map.Follow();pressing=steering=false;messageUntil=0;}
            if(KingdomBlocked){pressing=steering=false;}
            map.TrackKingdom(r,dt);
            if(r.Won)
            {
                bestStars=Max(bestStars,r.Stars);
#if UNITY_EDITOR
                if(Testing)return;
#endif
                PlayerPrefs.SetInt(StarKey,bestStars);
                PlayerPrefs.Save();
            }
        }

        void KingdomGUI(Event e,float scale,Vector2 origin)
        {
            if(e.type==EventType.ScrollWheel&&!KingdomBlocked)
            {
                map.Adjust(Exp(-e.delta.y*.065f));e.Use();
            }
            if(e.isMouse&&e.button==0&&!multi)
            {
                pointer=(e.mousePosition-origin)/scale;
                if(e.type==EventType.MouseDown)
                {
                    pressing=new Rect(0,0,1600,900).Contains(pointer);
                    down=pointer;steering=false;
                }
                if(pressing&&e.type==EventType.MouseDrag&&!KingdomBlocked&&(pointer-down).sqrMagnitude>256)
                {
                    steering=true;map.Follow();preview=null;
                }
                if(e.type==EventType.MouseUp&&pressing)
                {
                    pressing=false;
                    if(steering){steering=false;Realm.Stop();}
                    else KingdomTap(pointer);
                }
            }
            if(e.type!=EventType.Repaint)return;
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(scale,scale,1));
            GUI.BeginGroup(new Rect(0,0,1600,900));
            DrawKingdom();
            GUI.EndGroup();
        }

        void KingdomTap(Vector2 p)
        {
            var r=Realm;
            if(r.Won||r.Lost)
            {
                if(r.Won&&finishTime<1.7f)return;
                if(r.Lost&&!r.Revived&&Near(p,800,540,440,110))r.Revive();
                else if(Near(p,800,680,440,110))BeginKingdom();
                return;
            }
            if(r.Building>=0)
            {
                if(Near(p,600,600,360,108))r.Skip();
                else if(Near(p,1000,600,360,108))
                {
                    int index=r.Building;
                    if(r.Restore()){recentSite=index;restoredAt=t;Notice(siteTitle[index]+" restored");}
                }
                return;
            }
            if(p.x<120&&p.y<120){Atlas=!Atlas;map.Follow();return;}
            bool overview=Atlas;
            Atlas=false;
            Vector2 world=overview?map.FromMini(p):map.Unproject(p);
            map.Follow();
            if(!r.Boss)
            {
                for(int i=0;i<r.Sites.Length;i++)
                {
                    if(r.Claimed[i])continue;
                    var point=overview?map.Mini(r.Sites[i]):map.Project(r.Sites[i]);
                    if(Near(p,point.x,point.y-(overview?0:76),overview?80:176,overview?80:202))
                    {Go(r.Sites[i]);return;}
                }
                for(int i=0;i<r.Buildings.Length;i++)
                {
                    var point=overview?map.Mini(r.Buildings[i]):map.Project(r.Buildings[i]);
                    if(Near(p,point.x,point.y-(overview?0:58),overview?98:185,overview?80:193))
                    {Go(r.Buildings[i]);return;}
                }
                var gate=overview?map.Mini(r.Castle):map.Project(r.Castle);
                if(Near(p,gate.x,gate.y-(overview?0:88),overview?100:212,overview?92:234))
                {Go(r.Castle);return;}
            }
            if(!overview&&r.Warning<=0)
            {
                foreach(var enemy in r.Enemies)
                {
                    if(!enemy.Active)continue;
                    var q=map.Project(enemy.Pos);
                    if(!Near(p,q.x,q.y-25,75,86))continue;
                    r.Focus(enemy);Notice("Target marked");return;
                }
            }
            Go(world);
        }

        Vector2 TravelGoal(Vector2 p)
        {
            if(Realm.Boss)p=Realm.Castle+Vector2.ClampMagnitude(p-Realm.Castle,495);
            return Realm.Grid.Snap(p);
        }

        void Go(Vector2 p)
        {
            var r=Realm;
            var goal=TravelGoal(p);
            r.Travel(goal);
            preview=r.Grid.Path(r.Lead,goal);
        }
    }
}
