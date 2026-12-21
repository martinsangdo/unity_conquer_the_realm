using UnityEngine;
using Role=LastCaravan.Empire.Role;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        // Fixed positions keep buttons under the same finger as units train or die.
        static readonly Role[] armyRoles={Role.Knight,Role.Archer,Role.Mage,Role.Healer,
            Role.Elite,Role.Scout,Role.King,Role.Ranger};
        static readonly string[] armyLabels={"All","Knights","Archers","Mages","Healers",
            "Elites","Scouts","Kings","Rangers"};
        const float NearbyRadius=600;
        const double DoubleTapWindow=.35;
        static readonly Color selectionGreen=new Color32(85,255,103,255);
        readonly int[] armyCounts=new int[armyLabels.Length];
        Empire.Unit lastSoldier;
        double lastSoldierTime;
        bool armyPanel;
        Role? armyFilter;
        Empire.Entity markedTarget;
        Vector2 markedPoint;
        float markerUntil;

        static bool Soldier(Empire.Unit u)=>u.Active&&!u.Enemy&&!u.Sheltered&&
            u.Kind!=Role.Worker&&u.Kind!=Role.Beast;

        void CountArmy()
        {
            System.Array.Clear(armyCounts,0,armyCounts.Length);
            foreach(var u in EmpireRun.Units)
            {
                if(!Soldier(u))continue;
                armyCounts[0]++;
                int index=System.Array.IndexOf(armyRoles,u.Kind);
                if(index>=0)armyCounts[index+1]++;
            }
        }

        void SelectArmy(Role? role=null,Empire.Unit nearby=null)
        {
            CountArmy();
            if(armyCounts[0]==0){Notice("Train troops to select an army");return;}
            ClearOrder();
            foreach(var u in EmpireRun.Units)
            {
                if(!Soldier(u)||role.HasValue&&u.Kind!=role.Value)continue;
                if(nearby!=null&&(nearby.Pos-u.Pos).sqrMagnitude>NearbyRadius*NearbyRadius)continue;
                selection.Add(u);
            }
            if(selection.Count==0){Notice("Train troops to select an army");return;}
            tracking=null;
            armyPanel=true;
            armyFilter=role;
            messageUntil=0;
        }

        void TapFriendly(Empire.Unit u,double now)
        {
            if(Soldier(u)&&lastSoldier==u&&now-lastSoldierTime<=DoubleTapWindow)
            {
                SelectArmy(u.Kind,u);
                Notice("Nearby troops selected   •   Tap to move or attack");
                return;
            }
            SelectUnit(u);
            if(Soldier(u)){lastSoldier=u;lastSoldierTime=now;}
        }

        float ArmyButtonY=>estate==null&&Labor==null?OrderBarY:ArmyActionsY;
        static float ArmySlotX(int slot)=>80+slot*180;
        void DrawArmy()
        {
            CountArmy();
            if(!armyPanel)
            {
                Plate(184,ArmyButtonY,252,76,armyCounts[0]>0);
                Text($"Army ({armyCounts[0]})",184,ArmyButtonY,32);
                return;
            }
            Box(800,OrderBarY,1596,OrderBarHeight,navy,25);
            Box(800,ArmyActionsY,560,63,navy,26);
            Text($"{selection.Count} selected",800,ArmyActionsY,32,selectionGreen);
            Plate(148,ArmyActionsY,196,72);Text("Stop",148,ArmyActionsY,32);
            Plate(1452,ArmyActionsY,196,72);Text("Cancel",1452,ArmyActionsY,32);
            for(int i=0;i<armyCounts.Length;i++)
            {
                float x=ArmySlotX(i);
                bool active=i==0?!armyFilter.HasValue:armyFilter==armyRoles[i-1];
                var color=armyCounts[i]==0?Color.gray:active?selectionGreen:cream;
                if(i>0)Box(x-90,OrderBarY,3,68,blue);
                if(active)Box(x,OrderBarY+41,116,5,selectionGreen);
                Text(armyLabels[i],x,OrderBarY-17,27,color);
                Text(armyCounts[i].ToString(),x,OrderBarY+15,31,color);
            }
        }

        bool ArmyTap(Vector2 p)
        {
            if(!armyPanel)
            {
                if(!Near(p,184,ArmyButtonY,288,OrderBarHeight))return false;
                SelectArmy();
                return true;
            }
            if(Near(p,148,ArmyActionsY,240,96)){ContextOrder(1);return true;}
            if(Near(p,1452,ArmyActionsY,240,96)){ClearOrder();return true;}
            if(Near(p,800,ArmyActionsY,620,74))return true;
            if(p.y<OrderBarTop)return false;
            int slot=Mathf.Clamp(Mathf.FloorToInt((p.x+10)/180),0,armyRoles.Length);
            CountArmy();
            if(armyCounts[slot]>0)SelectArmy(slot==0?(Role?)null:armyRoles[slot-1]);
            return true;
        }

        void DrawOrderMarker()
        {
            if(t>=markerUntil)return;
            if(markedTarget!=null)
            {
                if(!markedTarget.Active)return;
                if(field.Visible(markedTarget.Pos))markedPoint=markedTarget.Pos;
            }
            var p=ScreenPoint(markedPoint);
            float radius=markedTarget is Empire.Building b?SizeOf(b.Kind)*Zoom:96;
            Halo(p,radius+36*(markerUntil-t),markedTarget==null?selectionGreen:scarlet);
        }
    }
}
