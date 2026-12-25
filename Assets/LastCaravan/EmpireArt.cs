using UnityEngine;
using Role=LastCaravan.Empire.Role;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        // Each clip has eight consecutive frames, packed left to right across
        // 28 columns. Each 108px cell shares a baseline 6px above its bottom.
        const int HumanWalk=0,OrcWalk=7,DeerRun=14,RabbitRun=15,DuckSwim=16,WolfRun=17;
        const int ScoutRun=18,RangerRun=19,WorkerRun=20,BasketRun=21,PickRun=23,GoblinRun=25;
        const int HumanAttack=26,OrcAttack=33,ScoutAttack=40,RangerAttack=41,WolfAttack=42,GoblinAttack=43;
        const int Mining=44,BuildingWork=46,Chopping=48,Picking=49,HammerRun=51,DeerIdle=53,RabbitIdle=54;
        const int HumanFall=55,OrcFall=62,ScoutFall=69,RangerFall=70,WolfFall=71,WorkerFall=72;
        const int HumanIdle=73,OrcIdle=80,ScoutIdle=87,RangerIdle=88,WolfIdle=89,WorkerIdle=90;

        const int GoblinIdle=91,GoblinFall=92,Woodcutting=93,Fishing=94;

        // The atlas uses one scale per attack so extending a weapon never shrinks
        // the body. Account for its extra transparent space around the ready pose.
        static readonly float[] actionScale={
            1.275f,1.297f,1.142f,1.011f,1.572f,1.2f,1.17f,
            1.327f,1.313f,1.62f,1.306f,1.529f,1.47f,1.25f,
            1.13f,1.075f,1f,1.29f,
            1.092f,1.161f,1.171f,1.224f,1.177f,1.029f,1.007f
        };

        internal static Rect MotionUV(int clip,int frame)
        {
            int index=clip*8+frame;
            return new Rect(index%28/28f,1-(index/28+1)/28f,1/28f,1/28f);
        }
        void Motion(int clip,int frame,Vector2 feet,float size,bool left,Color tint,bool rivalWorker=false)
        {
            field.Quad(feet.x,feet.y-size*(48f/108),size,size,rivalWorker?22:2,MotionUV(clip,frame),tint,left);
        }
        static int FallClip(Empire.Unit u,int kind)
        {
            if(u.Kind==Role.Beast)return WolfFall;
            if(u.Kind==Role.Scout)return u.Enemy?GoblinFall:ScoutFall;
            if(u.Kind==Role.Ranger)return RangerFall;
            if(u.FemaleWorker)return WorkerFall;
            return (u.Enemy?OrcFall:HumanFall)+kind;
        }

        // Pixel bounds in army0..4. Rows are classes, columns are ready,
        // two strides and strike. The painted weapons extend beyond the grid.
        static readonly Rect[] enemyPoses={
            // Level 1
            new(27,12,206,233),new(263,14,228,229),new(515,14,228,230),new(768,25,254,214),
            new(28,267,197,233),new(274,267,202,233),new(538,269,193,232),new(768,277,242,222),
            new(16,530,196,220),new(270,528,210,220),new(519,530,199,216),new(763,538,254,210),
            new(15,775,236,235),new(260,776,230,229),new(514,779,231,230),new(759,791,262,213),
            new(16,1030,217,238),new(266,1032,227,234),new(513,1033,217,233),new(758,1042,260,218),
            new(27,1290,205,238),new(264,1290,217,234),new(512,1293,212,231),new(736,1302,278,223),
            // Level 2
            new(12,8,203,233),new(263,11,216,226),new(526,10,209,226),new(768,17,251,218),
            new(30,265,182,235),new(277,266,198,228),new(527,268,198,225),new(781,268,230,232),
            new(6,522,225,228),new(263,523,222,214),new(525,523,219,223),new(772,524,246,222),
            new(11,773,225,233),new(266,776,231,225),new(523,778,225,221),new(768,787,251,213),
            new(13,1035,210,217),new(257,1033,224,214),new(517,1037,219,207),new(754,1036,260,208),
            new(10,1291,210,232),new(260,1291,218,231),new(515,1292,217,226),new(754,1293,262,230),
            // Level 3
            new(16,14,211,227),new(261,13,226,225),new(519,13,219,223),new(746,29,275,210),
            new(4,268,215,234),new(267,267,214,236),new(524,267,213,233),new(762,281,233,221),
            new(14,544,199,195),new(259,543,211,195),new(518,542,210,192),new(761,549,258,189),
            new(7,775,229,211),new(254,778,234,206),new(506,777,225,208),new(741,793,283,197),
            new(10,1011,221,226),new(256,1011,237,223),new(511,1016,226,214),new(740,1020,280,213),
            new(13,1267,214,232),new(257,1267,229,230),new(505,1267,225,228),new(742,1275,277,223),
            // Level 4
            new(18,14,213,229),new(259,12,218,227),new(510,13,223,230),new(759,20,265,222),
            new(11,266,207,228),new(270,265,202,215),new(516,265,203,229),new(751,268,240,227),
            new(24,520,177,214),new(254,521,191,211),new(503,522,189,214),new(743,537,270,196),
            new(5,760,232,231),new(253,760,221,234),new(487,762,244,232),new(736,769,287,224),
            new(7,1022,216,228),new(243,1023,225,226),new(494,1022,226,227),new(724,1027,291,222),
            new(6,1280,227,235),new(247,1279,229,234),new(488,1279,236,234),new(728,1291,288,221),
            // Level 5
            new(9,7,223,232),new(267,7,219,232),new(521,8,219,231),new(770,15,250,223),
            new(20,264,198,237),new(266,262,212,243),new(524,261,208,240),new(767,272,249,227),
            new(17,522,180,231),new(263,526,197,227),new(525,528,186,225),new(766,534,250,212),
            new(7,773,241,228),new(256,774,249,235),new(516,774,237,235),new(761,780,257,219),
            new(12,1032,216,235),new(267,1031,219,236),new(513,1036,225,230),new(753,1041,262,225),
            new(15,1289,209,236),new(256,1290,223,236),new(512,1292,219,230),new(751,1298,267,224),
        };
        static int ArmyRow(Role role)=>role switch {
            Role.Knight=>0, Role.Archer=>1, Role.Scout=>2,
            Role.Elite=>3, Role.Mage=>4, Role.Healer=>5, _=>-1
        };
        static Rect ArmyUV(Rect b)=>new(b.x/1024,1-b.yMax/1536,b.width/1024,b.height/1536);

        int WalkFrame(Empire.Unit u)=>(int)(EmpireRun.RenderGait(u)*2)&7;

        int AttackFrame(Empire.Unit u)=>Clamp((int)((.36f-u.Attack+EmpireRun.FrameTime)*8/.36f),0,7);

        // The boss occupies the last row. Both sheets place feet at 94%,
        // but strikes leave more room for weapons around the resting body.
        void RegionalMotion(Empire.Unit u,int row,Vector2 feet,float height,Color tint,bool attack)
        {
            int frame=attack?AttackFrame(u):WalkFrame(u);
            var uv=new Rect(frame/8f,(6-row)/7f,1/8f,1/7f);
            float size=height/(attack?.6f:.8f);
            field.Quad(feet.x,feet.y-size*.44f,size,size,attack?21:20,uv,tint,u.Facing<0);
        }

        void RegionalEnemy(Empire.Unit u,int row,Vector2 feet,float h,float death)
        {
            int index=EmpireRun.Level*24+row*4;
            float sub=EmpireRun.FrameTime;
            float recoil=Clamp01((u.Flash-sub)/.18f);
            bool walking=death<=0&&u.Moving;
            bool striking=death<=0&&!walking&&u.Attack>0;
            float facing=u.Facing<0?-1:1;
            Color tint=Color.Lerp(Color.white,scarlet,recoil);
            feet.x-=facing*recoil*h*.045f;
            if((walking&&field.HasWalkAtlas)||(striking&&field.HasAttackAtlas))
            {
                RegionalMotion(u,row,feet,h,tint,striking);
                return;
            }
            int pose=striking?3:walking?(WalkFrame(u)<4?1:2):0;
            Rect bounds=enemyPoses[index+pose];
            float scale=h/enemyPoses[index].height;
            float height=bounds.height*scale;
            if(death>0)
            {
                tint.a=Clamp01(death*3);
                height*=Lerp(.35f,1,Clamp01(death*2));
            }
            else if(striking)
            {
                float progress=Clamp01(1-(u.Attack-sub)/.36f);
                float reach=Max(0,bounds.width-enemyPoses[index].width)*scale*.5f;
                feet.x+=facing*reach*Sin(PI*progress);
            }
            else
                height*=1+.018f*Sin((EmpireRun.Time+sub)*4+Floor(u.Pos.x*.01f));
            if(EmpireRun.Level==3&&u.Kind==Role.Healer&&pose>=2)
            {
                // The staff crosses the gutter below row 1370. Split there
                // without moving the pivot, including when facing left.
                var top=bounds;
                top.yMax=1370;
                var bottom=bounds;
                bottom.yMin=1370;
                if(pose==2)bottom.xMax=710;
                else bottom.xMin=710;
                DrawPart(top);
                DrawPart(bottom);
                void DrawPart(Rect part)
                {
                    float x=feet.x+facing*(part.center.x-bounds.center.x)*scale;
                    float y=feet.y+(part.center.y-bounds.yMax)*scale;
                    field.Quad(x,y,part.width*scale,part.height*scale,12,ArmyUV(part),tint,facing<0);
                }
                return;
            }
            field.Quad(feet.x,feet.y-height*.5f,bounds.width*scale,height,12,ArmyUV(bounds),tint,facing<0);
        }

        void DrawBody(Empire.Unit u,Vector2 p,float h,bool hero,float death=0)
        {
            if(u.Kind==Role.Beast&&EmpireRun.Level!=0)
            {
                float gait=EmpireRun.RenderGait(u);
                int pose=u.Attack>0?3:u.Moving?(gait<2?1:2):0;
                if(u.Moving&&u.Attack<=0&&death<=0)
                    p.y-=h*.025f*Abs(Sin(gait*PI*.5f));
                var color=Color.Lerp(Color.white,scarlet,Clamp01(u.Flash/.18f));
                if(death>0)color.a=Clamp01(death*2);
                AnimalSprite(Animal.Predator,pose,p,h*1.9f,u.Facing<0,color);
                return;
            }
            if(u==EmpireRun.Boss){DrawBoss(u,p,h,death);return;}
            int row=u.Enemy?ArmyRow(u.Kind):-1;
            if(row>=0){RegionalEnemy(u,row,p,h,death);return;}
            bool wolf=u.Kind==Role.Beast,scout=u.Kind==Role.Scout,ranger=u.Kind==Role.Ranger;
            bool working=u.Kind==Role.Worker&&!u.Moving&&(u.Task==Empire.Job.Build||u.Task==Empire.Job.Gather);
            int kind=hero?0:(int)u.Kind;
            int sexOffset=u.FemaleWorker?0:1;
            float sub=EmpireRun.FrameTime;
            int clip,frame;
            Color tint=Color.white;
            if(death>0||u.Flash>0)
            {
                clip=FallClip(u,kind);
                if(death>0)
                {
                    frame=Clamp((int)((.5f-death+sub)*16),0,7);
                    tint.a=Clamp01((death-sub)*8);
                }
                else
                {
                    float recoil=Clamp01((.18f-u.Flash+sub)/.18f);
                    frame=recoil<.25f?0:recoil<.55f?1:recoil<.8f?2:1;
                    tint=Color.Lerp(scarlet,Color.white,recoil);
                }
            }
            else if(u.Moving)
            {
                clip=wolf?WolfRun:scout?(u.Enemy?GoblinRun:ScoutRun):ranger?RangerRun:
                    u.ShowsHammer?HammerRun+sexOffset:u.ShowsPickaxe?PickRun+sexOffset:
                    u.ShowsFruitBasket?BasketRun+sexOffset:u.FemaleWorker?WorkerRun:
                    (u.Enemy?OrcWalk:HumanWalk)+kind;
                frame=WalkFrame(u);
            }
            else if(working||u.Attack>0)
            {
                clip=wolf?WolfAttack:scout?(u.Enemy?GoblinAttack:ScoutAttack):ranger?RangerAttack:
                    u.ShowsPickaxe?Mining+sexOffset:u.ShowsHammer?BuildingWork+sexOffset:
                    u.ShowsFruitBasket?Picking+sexOffset:u.FemaleWorker?Chopping:
                    (u.Enemy?OrcAttack:HumanAttack)+kind;
                if(working)
                {
                    if(!u.Enemy&&u.Source!=null)
                    {
                        if(u.Source.Wildlife==Empire.Catch.Fish)clip=Fishing+1-sexOffset;
                        else if(u.Source.Kind==Empire.Resource.Wood&&!u.FemaleWorker)clip=Woodcutting;
                    }
                    bool hunting=u.Source!=null&&u.Source.Wildlife!=Empire.Catch.None;
                    float phase=u.Task==Empire.Job.Build?(EmpireRun.Time+sub)*1.5f+u.Pos.x*.013f:
                        (u.work+sub)*(hunting?1/.85f:1.5f);
                    frame=(int)(Repeat(phase,1)*8);
                }
                else frame=AttackFrame(u);
            }
            else
            {
                clip=wolf?WolfIdle:scout?(u.Enemy?GoblinIdle:ScoutIdle):ranger?RangerIdle:
                    u.FemaleWorker?WorkerIdle:(u.Enemy?OrcIdle:HumanIdle)+kind;
                frame=(int)PingPong((EmpireRun.Time+sub)*5+u.Pos.x*.017f,7.99f);
            }
            float size=h*(wolf?1.84f:1.12f);
            if(clip>=HumanAttack&&clip<=Picking+1)size*=actionScale[clip-HumanAttack];
            if(clip==Woodcutting)size*=1.135f;
            if(!u.Enemy&&!wolf)
            {
                field.Quad(p.x,p.y-size*(48f/108),size,size,18,MotionUV(clip,frame),tint,u.Facing<0);
                DrawRegalia(u,clip,frame,p,size,tint);
                return;
            }
            Motion(clip,frame,p,size,wolf?u.Facing>0:u.Facing<0,tint,u.Enemy&&u.Kind==Role.Worker);
        }

        // Original pixel bounds in the 1536 x 1024 fortress atlas, in level order.
        static readonly Rect[] fortressBounds={
            new(7,10,491,480),new(498,29,541,461),new(1040,24,495,466),
            new(78,529,668,471),new(759,540,707,460)
        };
        Rect FortressBounds=>fortressBounds[EmpireRun.Level];
        float FortressAspect=>FortressBounds.height/FortressBounds.width;
        Rect FortressUV
        {
            get
            {
                var b=FortressBounds;
                return new Rect(b.x/1536,1-b.yMax/1024,b.width/1536,b.height/1024);
            }
        }

        static readonly Rect[] stronghold={
            Cell(0,2,357,308),Cell(362,25,254,279),Cell(630,32,306,275),Cell(945,0,309,305),
            Cell(0,317,325,297),Cell(326,319,304,288),Cell(631,345,337,268),Cell(999,306,212,314),
            Cell(0,616,304,306),Cell(305,618,320,295),Cell(626,620,302,298),Cell(930,635,324,268),
            Cell(29,921,235,326),Cell(288,989,315,230),Cell(605,920,341,322),Cell(947,958,299,269)
        };

        void QueueTree(Scenery kind,Vector2 feet,float size)=>
            visible.Add((feet,null,kind,size));

        void Grove(Vector2 p,Vector2 world)
        {
            float seed=world.x*.13f+world.y*.29f;
            float side=Sin(seed)>0?1:-1;
            Vector2 Offset(float x,float y)=>p+new Vector2(x*side,y)*Zoom;
            // Keep the canopy on land even when a deposit is right on the bank.
            float bank=world.x<EmpireMap.Width*.5f?EmpireMap.West:EmpireMap.East;
            float inland=Sign(bank-EmpireMap.Width*.5f);
            if(EmpireRun.Map.Legacy&&(world.x-bank)*inland<136)
            {
                // A narrow two-tree stand leaves the bridge deck clear.
                p.x+=Clamp(bank-world.x+inland*78,-76,76)*Zoom;
                QueueTree(Scenery.TreeB,p+new Vector2(inland*24,-46)*Zoom,83);
                QueueTree(Scenery.TreeA,p,101);
                SceneryProp(Scenery.Shrub,p+new Vector2(inland*37,18)*Zoom,42);
                return;
            }
            bool reverse=Cos(seed)<0;
            var front=reverse?Scenery.TreeB:Scenery.TreeA;
            var back=reverse?Scenery.TreeA:Scenery.TreeB;
            if(Sin(seed*3)>.05f)
                QueueTree(back,Offset(-22,-74),108);
            QueueTree(front,Offset(-55,-32),reverse?110:97);
            QueueTree(back,Offset(54,-28),reverse?105:115);
            QueueTree(front,p,134);
            SceneryProp(Scenery.Shrub,Offset(-77,17),49);
            SceneryProp(Scenery.GroundCover,Offset(62,24),45);
            var light=BossColors[EmpireRun.Level];
            for(int i=0;i<3;i++)
            {
                float a=t*1.8f+seed+i*7;
                var q=Offset(Sin(a*.6f)*90,-40+Cos(a)*47);
                field.Quad(q.x,q.y,10,10,4,EmpireBatch.Tile,new Color(light.r,light.g,light.b,.5f+.48f*Sin(a)));
            }
        }

        void BuildingLife(Empire.Building b,Vector2 p,float width)
        {
            if(!b.Complete)return;
            bool forge=b.Kind==Empire.Site.Smith;
            if(!forge&&b.Kind!=Empire.Site.Hall&&b.Kind!=Empire.Site.Castle&&!b.Training.HasValue)return;
            float a=t*6+p.y*.01f;
            Color light=b.Enemy&&b.Capital?BossColors[EmpireRun.Level]:new Color(1,.65f,.15f);
            light.a=.77f;
            for(int i=-1;i<=1;i+=2)
            {
                float size=width*(.13f+.025f*Sin(a+i));
                field.Quad(p.x+i*width*.32f,p.y-width*.17f,size,size*1.45f,4,EmpireBatch.Tile,light);
            }
            if(!forge&&!b.Training.HasValue)return;
            for(int i=0;i<4;i++)
            {
                float f=Repeat(t*.61f+i*.25f,1);
                float size=(.13f+.19f*f)*width;
                field.Quad(p.x+width*(-.25f+.15f*f),p.y-width*(.68f+.33f*f),size,size,4,
                    EmpireBatch.Tile,new Color(.87f,.84f,.74f,.53f*(1-f)));
            }
        }
    }
}
