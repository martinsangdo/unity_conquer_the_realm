using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        void Coins(int value)
        {
            Plate(1443,55,255,75,false,37);
            Sprite(hud,4,1333,55,81,84);
            Text(value.ToString("N0"),1460,53,49,gold);
        }

        void Camp()
        {
            Landscape(0);
            Box(800,450,1600,900,new Color(0,.05f,.15f,.18f));
            Plate(800,163,792,166,false,55);
            Text("THE LAST CARAVAN",800,145,82,gold);
            Text("Rescue 4 allies    •    Defeat the dragon",800,213,32);
            Coins(Bank);
            Lead(729,568,309);
            Shadow(1243,580,192);
            Sprite(cast,4,1243,469+Sin(t*4)*3,205,220);
            Person(1,378,575+Cos(t*4)*3,205);
            Shadow(378,578,182);
            Plate(400,704,332,141);
            Text("Sword  +"+Training,400,678,41);
            Text(Training>=8?"Fully trained":TrainingPrice+" gold   •   +5% attack",400,735,29,gold);
            Plate(1200,704,332,141);
            Text("Wagon  +"+Armor,1200,678,41);
            Text(Armor>=4?"Fully reinforced":ArmorPrice+" gold   •   +1 heart",1200,735,29,gold);
            Button("Play Level 1",800,710,383,true);
            Plate(800,833,490,79);
            Text("Classic journey   •   4 min",800,832,36);
        }

        void Hud()
        {
            Sprite(hud,5,59,56,88,89);
            Plate(321,55,398,75,false,38);
            float size=Min(57,363/Run.MaxHP);
            for(int i=0;i<Run.MaxHP;i++)
            {
                float x=321+(i-(Run.MaxHP-1)*.5f)*size;
                GUI.color=i>=Run.HP?new Color(.25f,.32f,.44f):Run.HP<i+1?
                    new Color(1,.72f,.7f,.6f):Color.white;
                Sprite(hud,2,x,55,size-1,(size-1)*.9f);
            }
            GUI.color=Color.white;
            Plate(846,55,546,68,false,33);
            if(Run.Minute)
            {
                if(Run.Boss)
                {
                    Text("Emberfang",846,41,32,gold);
                    Box(846,70,490,16,ink,8);
                    float hp=484*Run.BossHP/Run.BossMax;
                    Box(604+hp*.5f,70,hp,11,Color.red,5);
                }
                else
                {
                    string objective=Run.CastleUnlocked?"Castle open":$"Rescue {Journey.RequiredRescues}";
                    Text($"{objective}    •    {Run.Rescued}/{Run.Sites.Length} saved",846,54,38,gold);
                }
            }
            else
            {
                Box(837,55,453,9,cream,5);
                float len=Run.Progress*450;
                Box(611+len*.5f,55,len+1,11,gold,6);
                for(int i=0;i<5;i++)
                    Box(611+i*112,55,21,21,i*112<=len?gold:cream,11);
                Sprite(hud,7,1067,48,45,53);
                Sprite(hud,6,611+len,52,78,76);
            }
            if(Run.Minute&&!Run.Boss)SurvivalHud();
            else Coins(Run.Gold);
            if(Run.Boss&&!Run.Minute)
            {
                Plate(800,156,816,88);
                Text("Emberfang",800,136,34);
                Box(800,171,770,26,ink,12);
                float bar=764*Run.BossHP/Run.BossMax;
                Box(418+bar*.5f,171,bar,20,Color.red,10);
                if(Run.Warning>0)
                {
                    Plate(800,778,600,96,true);
                    Text(Run.Shield>0?"Shield raised!":"Dragon fire!   Ring Rally!",800,778,47);
                }
            }
            if(Run.Rescued>0)
            {
                bool ready=Run.Cooldown<=0;
                if(ready||Run.Shield>0)Shine(1465,765,322,298,Run.Shield>0?Color.cyan:gold);
                if(!ready&&Run.Shield<=0)GUI.color=Color.gray;
                Sprite(hud,3,1465,747,181,183,false,Run.Warning>0?Sin(t*27)*13:0);
                GUI.color=Color.white;
                Plate(1465,834,208,69);
                Text(ready?"Rally":CeilToInt(Run.Cooldown)+"s",1465,834,43);
            }
            if(Run.Minute){TacticsHud();return;}
            string cue=Run.Cage!=0&&!Run.Rescuing?"Tap to rescue!":
                Run.Time>8&&Run.Time<15&&!Run.Manual?"Tap terrain to travel":
                Run.Time>18&&Run.Time<24?"Drag your knight to guard the road":
                Run.Time>46&&Run.Time<53&&Run.Cooldown<=0?"Ring Rally to shield everyone!":"";
            if(cue.Length>0)
            {
                Plate(800,800,cue.Length>20?745:475,109,false,42);
                Text(cue,800,799,cue.Length>20?41:58);
            }
        }

        void Card(int i,int n,int icon,string name,string detail)
        {
            float x=800+(i-(n-1)*.5f)*350;
            Plate(x,500,320,328);
            if(icon==9)Sprite(cast,5,x,448,130,162);
            else if(icon==10)Person(3,x,529,168);
            else if(icon==11)Person(4,x,520,149);
            else Sprite(hud,icon,x,447,137,132);
            Text(name,x,556,40,gold);
            Text(detail,x,608,30);
        }
        void Overlay()
        {
            Box(800,450,1600,900,new Color(.008f,.025f,.09f,.65f));
            if(End)
            {
                Plate(800,300,730,313);
                Text(Run.Won?(Run.Minute?"Level 1 complete!":"Safe at last!"):"Caravan down",800,230,72,gold);
                Text(Run.Rescued+" rescued    •    +"+Run.Gold+" gold",800,320,43);
                Text(Run.Won?"Emberfang defeated":Run.Revived?"Revive used":"One free revive remaining",800,387,32);
                Button(Run.Lost&&!Run.Revived?"Revive":"Return to camp",800,540,487,true);
                Button("Retry",800,680,487);
                if(Run.Lost&&!Run.Revived)Text("Keep gold and leave",800,793,35);
            }
            else if(paused)
            {
                Text("Journey paused",800,255,76,gold);
                if(Run.Minute)Text("Rescue 4 of 6 allies, then defeat Emberfang at the castle",800,341,36);
                Button("Resume",800,450,448,true);
                Button("Restart",800,590);
                Button("Abandon run",800,730);
            }
            else
            {
                Text(Run.Choice==1?"Choose a blessing":Run.Choice==2?"Who will you rescue first?":"Camp before the castle",800,224,69,gold);
                switch(Run.Choice)
                {
                    case 1:
                        Card(0,3,9,"Sharp blade","+25% attack");
                        Card(1,3,2,"Sacred fruit","Heal 2 hearts");
                        Card(2,3,3,"Golden bell","4s faster recharge");
                        break;
                    case 2:
                        Card(0,2,10,"Mage","Magic blasts");
                        Card(1,2,11,"Wolf Warrior","Axe strikes");
                        break;
                    case 3:
                        Card(0,2,2,"Repair","Heal 3 hearts");
                        Card(1,2,9,"Sharpen","+15% attack");
                        break;
                }
            }
        }
    }
}
