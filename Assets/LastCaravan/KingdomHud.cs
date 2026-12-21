using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static readonly string[] warnings={"Dodge the flames!","Leave the red circle!","Goblins incoming!","Dodge the dive!","Avoid the firestorm!"};

        void KingdomHud()
        {
            var r=Realm;
            Sprite(hud,5,67,65,90,90);
            Plate(269,65,268,72);
            for(int i=0;i<5;i++)
            {
                GUI.color=r.King.HP<=i?new Color(.27f,.35f,.42f):r.King.HP<i+1?new Color(1,.63f,.5f):Color.white;
                Sprite(hud,2,171+49*i,65,46,42);
            }
            GUI.color=Color.white;
            Plate(1444,65,246,72);
            Sprite(cast,4,1359,62,58,64);
            Text("Army   "+r.Units.Count,1470,64,38);
            Plate(800,65,602,76);
            if(r.Boss)
            {
                Text("Emberfang",800,49,35,gold);
                Box(800,85,536,15,ink,7);
                float hp=530*r.BossHP/r.BossMax;
                Box(535+hp/2,85,hp,11,scarlet,5);
                if(r.Warning>0)
                {
                    Plate(800,786,490,94,true);
                    Text(warnings[(int)r.Pattern],800,773,39);
                    float left=422*r.Warning/r.Telegraph;
                    Box(800,810,422,9,ink,4);
                    Box(589+left/2,810,left,9,gold,4);
                }
                return;
            }
            bool first=!r.Claimed[0]&&r.Rescued==0;
            string objective=first?"Free the archers":r.Enemies.Count>0?"Defend your army":
                r.Rescued>=4?"Retake the castle":"Reclaim the valley";
            Text(objective,800,63,40,gold);
            string help=null;
            if(r.Retreating)help="Retreating leaves wounded soldiers behind";
            else if(t<messageUntil)help=message;
            else if(first&&!r.Moving)help="Tap the cage to free 2 archers";
            else if(r.Rescued>0&&!r.Moving&&r.Enemies.Count==0&&r.Restores==0)
                help="Tap pause to choose a destination";
            else if(r.Enemies.Count>0&&r.Rescued==1)help="Tap an enemy to focus your attacks";
            if(help!=null&&r.Building<0&&!map.Detached)
            {
                Box(800,805,630,66,navy,30);
                Text(help,800,804,34);
            }
            if(!r.Moving&&r.Enemies.Count==0&&r.Building<0)
            {
                Vector2 target=r.Castle;
                if(r.Rescued<4)
                {
                    for(int i=0;i<r.Sites.Length;i++)
                        if(!r.Claimed[i]&&(r.Sites[i]-r.Lead).sqrMagnitude<(target-r.Lead).sqrMagnitude)target=r.Sites[i];
                }
                var q=map.Project(target);
                if(q.x<30||q.x>1570||q.y<160||q.y>885)
                {
                    var axis=(q-new Vector2(800,450)).normalized;
                    var point=new Vector2(800,450)+axis/Max(Abs(axis.x)/740,Abs(axis.y)/298);
                    var normal=new Vector2(axis.y,-axis.x);
                    Box(point.x,point.y,60,60,navy,30);
                    foreach(int side in new[]{-1,1})Line(point+axis*10,point-axis*7+normal*14*side,8,gold);
                }
            }
        }

        void KingdomAtlas()
        {
            var r=Realm;
            map.WorldView();
            ForestPass(Vector2.zero,1600f/1672);
            Box(800,450,1600,900,new Color(.03f,.05f,.1f,.22f));
            Plate(67,65,86,86,false,41);
            for(int i=0;i<12;i++)Box(56+i*2,65,4,43-3*i,cream);
            Plate(800,60,740,78);
            Text("Emerald Valley    •    "+r.Rescued+"/8 rescued    •    "+r.Restores+"/5 restored",800,60,34,gold);
            if(!r.Boss)
            {
                for(int i=0;i<3;i++)
                {
                    var bridge=map.Mini(r.Bridge(i));
                    int strength=r.BridgeStrength(i);
                    if(strength==0)continue;
                    Box(bridge.x,bridge.y,116,45,ink,20);
                    Sprite(foes,0,bridge.x-29,bridge.y,36,38);
                    Text("x "+strength,bridge.x+19,bridge.y,27,gold);
                }
                for(int i=0;i<r.Sites.Length;i++)
                {
                    if(r.Claimed[i])continue;
                    var q=map.Mini(r.Sites[i]);
                    Plate(q.x,q.y,72,72,false,34);
                    Sprite(hud,0,q.x,q.y,45,51);
                }
                for(int i=0;i<r.Buildings.Length;i++)
                {
                    var q=map.Mini(r.Buildings[i]);
                    Plate(q.x,q.y,146,56,!r.Restored[i],22);
                    Text(siteTitle[i],q.x,q.y,27,r.Restored[i]?jade:cream);
                }
            }
            var c=map.Mini(r.Castle);
            Plate(c.x,c.y,101,86,true,39);
            Sprite(boss,1,c.x,c.y,82,61);
            var king=map.Mini(r.Lead);
            Ring(king,42,22,gold);
            Sprite(cast,4,king.x,king.y-34,58,65);
            Plate(800,851,750,68);
            Text("Paused    •    Tap a destination to march",800,850,34);
        }

        void Settlement()
        {
            var r=Realm;
            int i=r.Building,price=r.Costs[i];
            bool enough=r.Units.Count>price;
            Box(800,450,1600,900,new Color(.02f,.05f,.12f,.47f));
            Plate(800,452,876,504,false,52);
            Text("Restore the "+siteTitle[i].ToLower()+"?",800,287,57,gold);
            Text(benefit[i],800,376,40);
            Text(enough?$"Leave {price} soldiers here   •   Army   {r.Units.Count}  to  {r.Units.Count-price}":
                "Rescue more soldiers to rebuild",800,464,34,cream);
            Text("Prepare for a counterattack",800,519,29,gold);
            Button("Move on",600,600,347);
            Button(enough?"Restore   -"+price:"Need "+price,1000,600,347,enough);
        }

        void FinishPanel()
        {
            var r=Realm;
            if(r.Won&&finishTime<1.7f)
            {
                Plate(800,181,642,112);
                Text("The kingdom rises!",800,179,59,gold);
                return;
            }
            Box(800,450,1600,900,new Color(.01f,.025f,.06f,.51f));
            Plate(800,442,824,684,false,55);
            Text(r.Won?"Kingdom reborn!":"The king has fallen",800,204,65,gold);
            Text($"Emerald Valley   •   {FloorToInt(r.Time/60):00}:{FloorToInt(r.Time%60):00}",800,296,40);
            Text($"{r.Rescued}/8 rescues      {r.Restores}/5 restored",800,367,37,cream);
            if(r.Won)
            {
                for(int i=0;i<3;i++)Star(665+135*i,465,i<r.Stars);
                Text("Best   "+bestStars+"/3    •    Restore all sites and win without reviving",800,566,29);
            }
            else if(!r.Revived)Button("Revive once",800,540,433,true);
            else Text("Rescue more allies before the siege",800,526,36);
            Button(r.Won?"Play again":"Retry",800,680,433,r.Won||r.Revived);
        }

        void Star(float x,float y,bool lit)
        {
            Color c=lit?gold:blue;
            if(lit)Shine(x,y,166,162,gold);
            for(int i=0;i<5;i++)
            {
                float a=2*PI*i/5;
                Line(new Vector2(x+44*Sin(a),y-44*Cos(a)),new Vector2(x+44*Sin(a+PI*.8f),y-44*Cos(a+PI*.8f)),12,c);
            }
        }
    }
}
