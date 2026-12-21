using UnityEngine;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        // The saved catch IDs describe the yield and movement of large and small prey.
        // Their regional species depend only on the current level.
        static readonly string[] LargePrey={"deer","gazelle","marsh deer","reindeer","mountain goat"};
        static readonly string[] SmallPrey={"rabbit","desert hare","frog","snowshoe hare","pika"};
        static readonly string[] HuntHints={
            "Hunt deer or rabbits   •   Fish in ponds",
            "Hunt gazelles or desert hares   •   Fish in oases",
            "Hunt marsh deer or frogs   •   Fish in ponds",
            "Hunt reindeer or snowshoe hares   •   Try ice fishing",
            "Hunt mountain goats or pikas   •   Fish in springs"
        };
        string PreyName(Empire.Catch kind)=>(kind==Empire.Catch.Deer?LargePrey:SmallPrey)[EmpireRun.Level];

        Rect BuildingUV(Empire.Site site)=>TownSprites[EmpireRun.Level][(int)site];

        enum Animal { Large, Small, Predator, Fish }
        void AnimalSprite(Animal species,int pose,Vector2 feet,float size,bool left,Color tint)
        {
            var poses=AnimalSprites[EmpireRun.Level-1];
            int row=4*(int)species;
            var uv=poses[row+pose];
            // Use the standing pose as the scale reference so a crouch keeps its width.
            float scale=size/Mathf.Max(poses[row].width,poses[row].height);
            float height=uv.height*scale;
            field.Quad(feet.x,feet.y-height*.47f,uv.width*scale,height,17,uv,tint,left);
        }
        // Regions in picker order. The town rows follow Empire.Site. Animal rows
        // follow Animal, with four poses per species. Atlas cells have uneven gutters.
        static readonly Rect[][] TownSprites={
            new[]{ // Emerald Valley
                Cell(5,4,308,306),Cell(340,68,270,233),Cell(634,31,288,282),Cell(944,40,309,259),
                Cell(5,368,303,242),Cell(322,342,293,265),Cell(638,368,292,238),Cell(1001,320,195,298),
                Cell(1,646,301,284),Cell(316,626,311,301),Cell(642,626,289,306),Cell(944,679,307,246),
                Cell(25,944,256,305),
            },
            new[]{ // Amber Dunes
                Cell(8,7,314,313),Cell(340,84,260,229),Cell(639,65,285,255),Cell(958,65,288,246),
                Cell(9,356,298,266),Cell(318,342,303,275),Cell(637,356,296,264),Cell(983,327,240,297),
                Cell(6,658,299,276),Cell(316,628,307,300),Cell(643,631,287,301),Cell(946,672,304,257),
                Cell(15,950,285,302),
            },
            new[]{ // Mistfen
                Cell(10,8,296,286),Cell(349,51,249,235),Cell(630,43,297,252),Cell(949,43,300,247),
                Cell(8,326,295,277),Cell(325,324,292,273),Cell(643,340,289,261),Cell(986,317,211,295),
                Cell(10,643,293,276),Cell(318,628,306,294),Cell(647,634,267,285),Cell(946,643,302,274),
                Cell(13,952,281,291),
            },
            new[]{ // Frost Pass
                Cell(5,4,317,333),Cell(330,66,267,261),Cell(633,59,294,279),Cell(941,66,302,258),
                Cell(6,360,308,294),Cell(320,377,306,265),Cell(635,377,300,273),Cell(1000,339,196,315),
                Cell(2,680,306,283),Cell(313,642,315,321),Cell(638,658,288,306),Cell(942,711,307,253),
                Cell(17,972,277,277),
            },
            new[]{ // Ember Reach
                Cell(3,1,317,314),Cell(355,72,243,223),Cell(647,51,275,264),Cell(951,64,296,243),
                Cell(0,328,313,298),Cell(319,337,299,275),Cell(645,370,284,240),Cell(1007,315,187,308),
                Cell(2,632,297,294),Cell(317,616,308,314),Cell(647,627,272,309),Cell(951,660,295,252),
                Cell(21,940,272,314),
            },
        };
        static readonly Rect[][] AnimalSprites={
            new[]{ // Amber Dunes
                Cell(41,13,248,286),Cell(331,115,266,181),Cell(627,34,313,228),Cell(978,34,265,250),
                Cell(76,328,173,283),Cell(338,414,232,190),Cell(630,345,297,220),Cell(1007,353,223,252),
                Cell(23,647,271,256),Cell(316,671,310,214),Cell(642,674,290,212),Cell(943,701,311,180),
                Cell(18,1017,277,157),Cell(330,1016,281,170),Cell(639,1015,284,157),Cell(955,1018,285,152),
            },
            new[]{ // Mistfen
                Cell(29,37,247,261),Cell(337,115,259,183),Cell(633,58,297,228),Cell(979,55,258,233),
                Cell(44,397,227,187),Cell(342,453,238,129),Cell(634,384,299,187),Cell(982,421,234,152),
                Cell(11,721,299,143),Cell(315,724,307,128),Cell(635,726,301,131),Cell(946,705,302,163),
                Cell(15,1029,284,138),Cell(327,1030,286,156),Cell(635,1015,288,150),Cell(953,1030,288,133),
            },
            new[]{ // Frost Pass
                Cell(20,22,274,276),Cell(323,97,287,199),Cell(627,35,306,243),Cell(980,28,261,259),
                Cell(63,346,187,253),Cell(349,415,230,174),Cell(638,361,290,202),Cell(993,395,226,195),
                Cell(10,659,294,244),Cell(318,686,309,193),Cell(635,686,303,201),Cell(948,698,305,188),
                Cell(12,1030,294,131),Cell(325,1030,293,160),Cell(632,1026,300,133),Cell(950,1030,297,137),
            },
            new[]{ // Ember Reach
                Cell(37,36,260,267),Cell(335,112,264,190),Cell(630,59,295,219),Cell(977,65,261,236),
                Cell(58,395,205,195),Cell(353,455,238,129),Cell(655,395,249,152),Cell(1001,424,212,164),
                Cell(16,660,280,237),Cell(319,701,296,182),Cell(636,703,301,187),Cell(949,713,298,186),
                Cell(16,1030,284,136),Cell(322,1030,293,134),Cell(637,1028,291,136),Cell(949,1028,290,157),
            },
        };
    }
}
