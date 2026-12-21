using UnityEngine;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly string[] LevelNames={"Emerald Valley","Amber Dunes","Mistfen","Frost Pass","Ember Reach"};
        static readonly Empire.Role[] FeaturedTroops={
            Empire.Role.Knight,Empire.Role.Scout,Empire.Role.Archer,Empire.Role.Elite,Empire.Role.Mage
        };
        static readonly string[] Threats={
            "Knights and archers","Fast Sand Riders","Long-range Reed Archers",
            "Armored Iron Guards","Cinder Mages hit groups"
        };
        static readonly string[] TerrainHints={
            "Wide bridges","Canyon trails","Twin rivers","Snow passes","Lava causeways"
        };
        static readonly string[] WorkPerks={
            "Woodcutting","Fruit picking","Fishing","Hunting","Gold mining"
        };
        static readonly string[] Squalls={
            "Wind gusts","Sandstorm","Marsh fog","Snow flurry","Ash cloud"
        };
        bool levelPicker;
        int pendingLevel=-1;
        int EndLevel=>EmpireRun.Won&&EmpireRun.Level+1<LevelNames.Length?EmpireRun.Level+1:EmpireRun.Level;

        void PlayLevel(int level)
        {
            StartEmpire(false,level);
            SaveEmpire();
        }

        void CloseLevelPicker()
        {
            if(pendingLevel>=0)pendingLevel=-1;
            else if(atlasOpen||EmpireEnded)levelPicker=false;
        }

        static float LevelRow(int level)=>219+level*128;
        void LevelTap(Vector2 p)
        {
            if(pendingLevel>=0)
            {
                if(Near(p,570,568,360,104))CloseLevelPicker();
                else if(Near(p,1030,568,360,104))PlayLevel(pendingLevel);
                return;
            }
            if((atlasOpen||EmpireEnded)&&Near(p,1320,93,230,86)){CloseLevelPicker();return;}
            for(int i=0;i<LevelNames.Length;i++)
            {
                if(!Near(p,800,LevelRow(i),1280,112))continue;
                if(atlasOpen&&i==EmpireRun.Level){levelPicker=atlasOpen=false;return;}
                if(atlasOpen)pendingLevel=i;
                else PlayLevel(i);
                return;
            }
        }

        void DrawLevels()
        {
            Box(800,450,map.View.width,map.View.height,new Color(.02f,.04f,.09f,.88f));
            if(pendingLevel>=0)
            {
                Plate(800,450,1100,480,false,45);
                Text("Start "+LevelNames[pendingLevel]+"?",800,316,56,gold);
                Text("This will replace your saved game in "+LevelNames[EmpireRun.Level]+".",800,420,36);
                Button("Cancel",570,568,360);
                Button("Replace",1030,568,360,true);
                return;
            }
            Text("Choose a level",800,66,56,gold);
            Text($"Each boss guards the third capital (Rival {Empire.KingdomCount})",800,126,29,jade);
            if(atlasOpen||EmpireEnded){Plate(1320,93,230,86);Text("Back",1320,93,38);}
            for(int i=0;i<LevelNames.Length;i++)
            {
                float y=LevelRow(i);
                Plate(800,y,1280,112,false,30);
                Text((i+1).ToString(),220,y,44,gold);
                Text(LevelNames[i],474,y-19,39);
                Text(TerrainHints[i]+"  •  "+WorkPerks[i]+" +10%",474,y+21,23,jade);
                var bounds=enemyPoses[i*24+ArmyRow(FeaturedTroops[i])*4];
                float width=94*bounds.width/bounds.height;
                GUI.DrawTextureWithTexCoords(new Rect(757-width/2,y-47,width,94),field.Army(i),ArmyUV(bounds));
                Text(Threats[i],1003,y-18,28);
                Text("Boss  •  "+BossNames[i],1003,y+20,26,gold);
                Plate(1310,y,208,82,true,29);
                Text(atlasOpen&&i==EmpireRun.Level?"Resume":"Play",1310,y,35);
            }
        }
    }
}
