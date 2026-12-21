using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly string[] BossNames={"Oak Warden","Dune Tyrant","Fen Oracle","Frost Giant","Ash Regent"};
        static readonly string[] BossSpells={"Bark shield","Sand cleave","Bloom heal","Ice quake","Meteor"};
        static readonly string[] BossTips={
            "Shield incoming   •   Focus on the guards",
            "Move out of the strike lane",
            "Defeat the guards before they heal",
            "Leave the ring to avoid slower attacks",
            "Move away from the meteor impact"
        };
        static readonly Color[] BossColors={
            new Color32(157,245,70,255),new Color32(255,169,39,255),new Color32(48,246,219,255),
            new Color32(114,221,255,255),new Color32(255,97,44,255)
        };
        // Pixel bounds of each idle, stride, strike and spell pose in bosses.png.
        static Rect BossCell(float x,float y,float w,float h)=>new(x/1122,1-(y+h)/1402,w/1122,h/1402);
        static readonly Rect[] BossPoses={
            BossCell(5,4,247,270),BossCell(282,3,236,273),BossCell(539,14,295,260),BossCell(837,1,282,274),
            BossCell(2,288,268,245),BossCell(277,287,245,250),BossCell(527,304,310,227),BossCell(842,277,278,261),
            BossCell(1,551,247,236),BossCell(261,552,247,234),BossCell(516,585,317,202),BossCell(836,539,284,249),
            BossCell(2,798,267,278),BossCell(273,802,225,275),BossCell(499,826,328,249),BossCell(831,790,287,286),
            BossCell(1,1098,223,288),BossCell(232,1101,248,286),BossCell(485,1127,352,255),BossCell(841,1080,279,320)
        };

        bool ShowBossBar=>EmpireRun.BossAlive&&field.Visible(EmpireRun.Boss.Pos)&&
            map.View.Contains(ScreenPoint(EmpireRun.Boss.Pos))&&!placing.HasValue;

        void DrawBoss(Empire.Unit boss,Vector2 feet,float h,float death)
        {
            var r=EmpireRun;
            int pose=r.BossCastRemaining>0?3:boss.Attack>0?2:boss.Moving&&WalkFrame(boss)<4?1:0;
            var uv=BossPoses[r.Level*4+pose];
            float height=h*uv.height/BossPoses[r.Level*4].height;
            Color tint=Color.Lerp(Color.white,scarlet,Clamp01(boss.Flash*2));
            if(death<=0&&((boss.Moving&&pose<2&&field.HasWalkAtlas)||(pose==2&&field.HasAttackAtlas)))
            {
                RegionalMotion(boss,6,feet,h,tint,pose==2);
                return;
            }
            if(death>0)tint.a=Clamp01(death*2);
            field.Quad(feet.x,feet.y-height*.47f,height*uv.width/uv.height,height,13,uv,tint,boss.Facing<0);
        }

        void DrawBossBar()
        {
            var r=EmpireRun;
            var boss=r.Boss;
            var accent=BossColors[r.Level];
            float ratio=Clamp01(boss.HP/boss.MaxHP);
            string status=r.BossShieldRemaining>0?$"Half damage   {CeilToInt(r.BossShieldRemaining)}s":
                r.BossCastRemaining>0?$"{BossSpells[r.Level]}   {r.BossCastRemaining:0.0}s":"Capital protected";
            Box(800,147,968,100,ink,26);
            Box(800,147,962,94,navy,24);
            Text(BossNames[r.Level],509,127,36,gold);
            Text(status,833,127,30,accent);
            Text($"{CeilToInt(boss.HP)} / {CeilToInt(boss.MaxHP)}",1136,127,28);
            Box(800,169,912,28,gold,10);
            Box(800,169,906,22,ink,8);
            Box(348+452*ratio,169,904*ratio,20,scarlet,7);
            for(int i=1;i<4;i++)Box(348+226*i,169,3,20,ink);
        }

        void DrawBossWarning()
        {
            var r=EmpireRun;
            if(!r.BossAlive||!field.Visible(r.Boss.Pos)||(r.BossCastRemaining<=0&&r.BossShieldRemaining<=0))return;
            var color=BossColors[r.Level];
            Vector2 a=ScreenPoint(r.BossOrigin),b=ScreenPoint(r.BossAim);
            float radius=r.BossRadius*Zoom;
            if(r.Level==0)
            {
                radius=72*Zoom;
                b=ScreenPoint(r.Boss.Pos)+Vector2.down*46*Zoom;
            }
            if(r.Level!=1)a=b;
            // The two semicircles also cap the Dune Tyrant's straight strike.
            var axis=(b-a).normalized;
            if(a==b)axis=Vector2.right;
            var side=new Vector2(-axis.y,axis.x);
            var start=a-side*radius;
            var last=start;
            for(int half=0;half<2;half++)
            for(int i=0;i<=32;i++)
            {
                float angle=PI*(half+i/32f-.5f);
                var point=(half==0?b:a)+radius*(axis*Cos(angle)+side*Sin(angle));
                field.Stroke(last,point,7,ink);
                field.Stroke(last,point,4,color);
                last=point;
            }
            field.Stroke(last,start,4,color);
        }
    }
}
