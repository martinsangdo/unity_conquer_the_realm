using UnityEngine;
using Role=LastCaravan.Empire.Role;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        // Cap, headdress, helm, caster hat and crown. Keep the uneven gutters
        // out of the sampled region, especially along the wide reed hat.
        static readonly Rect[] regalia={
            Cell(10,63,252,202),Cell(264,119,234,153),Cell(500,41,255,228),Cell(758,81,245,185),Cell(1003,103,251,171),
            Cell(7,337,248,180),Cell(263,352,237,168),Cell(517,288,225,231),Cell(750,283,254,239),Cell(1010,301,240,216),
            Cell(0,543,267,210),Cell(267,573,240,169),Cell(507,544,246,197),Cell(753,553,258,200),Cell(1012,558,242,197),
            Cell(0,797,253,195),Cell(259,779,236,203),Cell(495,786,255,197),Cell(750,780,259,203),Cell(1009,789,245,191),
            Cell(5,1044,245,167),Cell(250,1044,252,191),Cell(510,1002,236,210),Cell(750,1014,260,197),Cell(1010,1024,244,186)
        };

        // Brim centre and width, in the original right-facing 108px motion cell.
        // Attack cells have their own scale and the head follows the swing.
        static Vector3 Brim(Empire.Unit u,int clip,int f)
        {
            bool strike=f>=3&&f<=6;
            switch(clip)
            {
                case HumanAttack:return new(strike?60:55,42,38);
                case HumanAttack+1:return new(strike?60:47,strike?51:40,44);
                case HumanAttack+2:return new(strike?61:57,strike?47:39,45);
                case HumanAttack+3:return new(strike?49:54,35,56);
                case HumanAttack+4:return new(strike?61:55,52,34);
                case HumanAttack+5:return new(strike?52:48,46,57);
                case HumanAttack+6:return new(strike?52:49,44,47);
                case ScoutAttack:return new(strike?62:65,strike?45:36,42);
                case RangerAttack:return new(52,29,46);
                case Woodcutting:return new(f==3?67:f==4?56:47,f==4?46:35,48);
                case Mining:case BuildingWork:case Chopping:
                    return new(f==6?62:56,f==6?48:38,39);
                case Mining+1:case BuildingWork+1:
                    return new(f==6?53:47,f==6?45:36,45);
                case Picking:return new(63,36,40);
                case Picking+1:return new(49,34,51);
                case BasketRun:return new(64,35,41);
                case BasketRun+1:return new(49,31,53);
                case PickRun:case HammerRun:return new(55,35,40);
                case PickRun+1:case HammerRun+1:return new(44,31,48);
                case Fishing:return new(52,31,52);
                case Fishing+1:return new(66,34,42);
            }
            bool run=clip<=WorkerRun;
            float bob=run?0:Mathf.Min(f,7-f);
            return u.Kind switch {
                Role.King=>new(run?65:56,32+bob,53),
                Role.Worker when u.FemaleWorker=>new(run?63:56,35+bob,44),
                Role.Worker=>new(run?48:46,32+bob,55),
                Role.Knight=>new(56,38+bob,49),
                Role.Archer=>new(run?56:52,29+bob,57),
                Role.Elite=>new(58,37+bob,45),
                Role.Mage=>new(run?51:44,30+bob,67),
                Role.Healer=>new(46,28+bob,54),
                Role.Scout=>new(65,23+bob,44),
                _=>new(51,24+bob,48)
            };
        }

        void DrawRegalia(Empire.Unit u,int clip,int frame,Vector2 feet,float size,Color tint)
        {
            // Let the equipment fall away before the body turns sideways.
            if(clip>=HumanFall&&clip<=WorkerFall&&frame>=3)return;
            int style=u.Kind switch {
                Role.King or Role.Elite=>4,
                Role.Mage=>3,
                Role.Knight or Role.Scout=>2,
                Role.Healer or Role.Ranger=>1,
                Role.Worker when u.FemaleWorker=>1,
                _=>0
            };
            var uv=regalia[5*EmpireRun.Level+style];
            var anchor=Brim(u,clip,frame);
            float scale=size/108, width=anchor.z*scale;
            float height=width*uv.height/uv.width;
            bool left=u.Facing<0;
            float x=feet.x+(anchor.x-54)*scale*(left?-1:1);
            float y=feet.y+(anchor.y-102)*scale-height*.36f;
            field.Quad(x,y,width,height,19,uv,tint,left);
        }
    }
}
