using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public sealed partial class Empire
    {
        public const float BossCastDuration=2.25f;
        public Unit Boss {get;private set;}
        public bool BossAlive=>Boss!=null&&Boss.Active;
        public float BossCastRemaining=>BossAlive?Max(0,castEnd-Time):0;
        public float BossShieldRemaining=>BossAlive?Max(0,shieldEnd-Time):0;
        public Vector2 BossOrigin {get;private set;}
        public Vector2 BossAim {get;private set;}
        public float BossRadius=>Level switch {1=>90,2=>400,3=>240,4=>205,_=>0};
        float castEnd,shieldEnd,nextCast;

        void SpawnBoss()
        {
            Boss=Warlord=SpawnUnit(Role.Knight,Rival.Pos+new Vector2(-160,0),true);
            Boss.HP=Boss.MaxHP=1300+Level*150;
        }

        void GuardCapital()
        {
            var boss=Boss;
            if(castEnd>0)
            {
                if(Time>=castEnd)
                {
                    castEnd=0;
                    ResolveAbility();
                    nextCast=Time+6;
                }
                return;
            }
            // Acquire around the hall, covering a Ranger's 520 reach plus its radius.
            // Never follow an attacker out of the defended area.
            var target=Closest(boss,700,origin:Rival.Pos);
            boss.Target=target;
            if(target==null)
            {
                if(Dist(boss.Pos,boss.home)>5)Walk(boss,boss.home);
                return;
            }
            float distance=Dist(boss.Pos,target.Pos);
            boss.Facing=Sign(target.Pos.x-boss.Pos.x);
            if(Time>=nextCast&&(Level!=3||distance<=BossRadius)&&(Level!=1||distance<=700))
            {
                BossOrigin=boss.Pos;
                BossAim=Level switch
                {
                    1=>boss.Pos+(distance>0?(target.Pos-boss.Pos).normalized:Vector2.right)*700,
                    4=>target.Pos,
                    _=>boss.Pos
                };
                castEnd=Time+BossCastDuration;
                return;
            }
            if(distance>AttackRange(target,58,false))
            {
                Walk(boss,target.Pos);
                return;
            }
            if(Time<boss.reload)return;
            boss.reload=Time+1.35f;
            boss.Attack=.36f;
            Sound?.Invoke(Cue.Clash,boss.Pos);
            Damage(target,34,boss);
        }

        bool InBlast(Vector2 point)
        {
            if(Level!=1)return Dist(point,BossAim)<=BossRadius;
            var segment=BossAim-BossOrigin;
            float fraction=Clamp01(Vector2.Dot(point-BossOrigin,segment)/Max(1,segment.sqrMagnitude));
            return Dist(point,BossOrigin+segment*fraction)<=BossRadius;
        }

        void ResolveAbility()
        {
            Boss.Attack=.36f;
            if(Level==0){shieldEnd=Time+4;return;}
            bool heal=Level==2;
            Sound?.Invoke(heal?Cue.Trained:Cue.Clash,BossAim);
            foreach(var u in Units)
            {
                if(!u.Active||u.Sheltered||u.Kind==Role.Beast||u.Enemy!=heal||!InBlast(u.Pos))continue;
                if(heal)
                {
                    if(u==Boss||u.HP>=u.MaxHP)continue;
                    u.HP=Min(u.MaxHP,u.HP+65);
                    Fx(BossOrigin,u.Pos,1);
                }
                else
                {
                    Damage(u,Level==4?85:55,Boss);
                    if(Level==3)u.reload=Max(Time,u.reload)+1.5f;
                }
            }
        }
    }
}
