using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        void EmpireWarnings()
        {
            if(buildingMenu||atlasOpen||EmpireEnded)return;
            // Show one leading attacker per frame, using only current allied sight.
            Empire.Unit lead=null;
            float nearest=float.PositiveInfinity;
            foreach(var u in EmpireRun.Units)
            {
                if(!u.Active||!u.Enemy||!u.raider||!field.Visible(u.Pos))continue;
                float distance=(u.Pos-EmpireRun.Capital.Pos).sqrMagnitude;
                if(distance>=nearest)continue;
                nearest=distance;
                lead=u;
            }
            if(lead!=null&&!raidVisible)PlayCue(Cue.Alarm,lead.Pos);
            raidVisible=lead!=null;
            if(lead==null)return;

            var center=new Vector2(800,450);
            var delta=ScreenPoint(lead.Pos)-center;
            float scale=Max(Abs(delta.x)/730,Abs(delta.y)/232);
            bool outside=scale>1;
            float clearance=(lead==EmpireRun.Warlord?62:48)*Zoom+76;
            bool below=center.y+delta.y-clearance<221;
            var direction=outside?delta.normalized:below?Vector2.down:Vector2.up;
            // GUI coordinates increase downward. Flip the marker below units near the top HUD.
            var badge=outside?center+delta/scale:center+delta-direction*(below?78:clearance);

            var side=new Vector2(-direction.y,direction.x)*17;
            var tip=badge+direction*53;
            var basePoint=badge+direction*34;
            Line(basePoint+side,tip,17,ink);
            Line(basePoint-side,tip,17,ink);
            Line(basePoint+side,tip,9,gold);
            Line(basePoint-side,tip,9,gold);
            Box(badge.x,badge.y,57,57,ink,29);
            Box(badge.x,badge.y,51,51,gold,26);
            Box(badge.x,badge.y,45,45,scarlet,23);
            Text("!",badge.x,badge.y,35,cream);
        }
    }
}
