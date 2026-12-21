using UnityEngine;
using static UnityEngine.Mathf;
namespace LastCaravan
{
    // Continuous ground on each bank. Only the three bridge decks cross the river.
    // No per-soldier map searches, navigation textures or full-world allocations.
    public static class EmpireMap
    {
        public const int Width=16000, Height=10000;
        public const float West=7800, East=8200, Deck=124;
        public static readonly Vector2 Home=new(2200,7700), Rival=new(13800,2300);
        public static float Bridge(float y)=>y<3525?2050:y<6475?5000:7950;
        public static bool Walkable(Vector2 p)=>p.x>=64 && p.x<=Width-64 && p.y>=64 && p.y<=Height-64 &&
            (p.x<=West||p.x>=East||Abs(p.y-Bridge(p.y))<=Deck);
        public static Vector2 Snap(Vector2 p)
        {
            p.x=Clamp(p.x,64,Width-64);
            p.y=Clamp(p.y,64,Height-64);
            if(!Walkable(p))
            {
                float lane=Bridge(p.y);
                if(Abs(p.y-lane)<Deck+70)p.y=lane+Clamp(p.y-lane,-Deck,Deck);
                else p.x=p.x<8000?West:East;
            }
            return p;
        }
        public static Vector2 Step(Vector2 from,Vector2 goal)
        {
            goal=Snap(goal);
            if(from.x<=West&&goal.x<=West||from.x>=East&&goal.x>=East)return goal;
            bool onDeck=from.x>West&&from.x<East;
            bool toDeck=goal.x>West&&goal.x<East;
            bool east=goal.x>from.x;
            float y=onDeck?Bridge(from.y):toDeck?Bridge(goal.y):Bridge((from.y+goal.y)*.5f);
            bool same=toDeck&&Bridge(goal.y)==y;
            if(onDeck&&toDeck&&!same)east=false;
            float lane=y+Clamp((goal.y-y)*.1f,-85,85);
            if(!onDeck)
            {
                float edge=east?West:East;
                if(Abs(from.x-edge)>.5f||Abs(from.y-y)>Deck-1)return new Vector2(edge,lane);
            }
            if(same)return goal;
            return new Vector2(east?East:West,lane);
        }
    }
}
