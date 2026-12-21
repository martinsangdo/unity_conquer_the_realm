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
        void Motion(int clip,int frame,Vector2 feet,float size,bool left,Color tint)
        {
            field.Quad(feet.x,feet.y-size*(48f/108),size,size,2,MotionUV(clip,frame),tint,left);
        }
        static int FallClip(Empire.Unit u,int kind)
        {
            if(u.Kind==Role.Beast)return WolfFall;
            if(u.Kind==Role.Scout)return u.Enemy?GoblinFall:ScoutFall;
            if(u.Kind==Role.Ranger)return RangerFall;
            if(u.FemaleWorker)return WorkerFall;
            return (u.Enemy?OrcFall:HumanFall)+kind;
        }

        void DrawBody(Empire.Unit u,Vector2 p,float h,bool hero,float death=0)
        {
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
                frame=(int)(u.Gait*2)&7;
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
                else frame=Clamp((int)((.36f-u.Attack+sub)*8/.36f),0,7);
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
            Motion(clip,frame,p,size,wolf?u.Facing>0:u.Facing<0,tint);
        }

        static readonly Rect[] stronghold={
            Cell(0,2,357,308),Cell(362,25,254,279),Cell(630,32,306,275),Cell(945,0,309,305),
            Cell(0,317,325,297),Cell(326,319,304,288),Cell(631,345,337,268),Cell(999,306,212,314),
            Cell(0,616,304,306),Cell(305,618,320,295),Cell(626,620,302,298),Cell(930,635,324,268),
            Cell(29,921,235,326),Cell(288,989,315,230),Cell(605,920,341,322),Cell(947,958,299,269)
        };

        void Grove(Vector2 p,Vector2 world)
        {
            float seed=world.x*.13f+world.y*.29f;
            float side=Sin(seed)>0?1:-1;
            Vector2 Offset(float x,float y)=>p+new Vector2(x*side,y)*Zoom;
            if(Abs(world.x-8000)>470&&Sin(seed*3)>.05f)
            {
                Prop(13,Offset(-45,-86),114*Zoom,Color.white);
                Prop(14,Offset(24,-92),89*Zoom,Color.white,true);
            }
            Prop(13,Offset(-65,-34),125*Zoom,Color.white);
            Prop(14,Offset(55,-30),109*Zoom,Color.white,true);
            Prop(13,p,151*Zoom,Color.white);
            Prop(15,Offset(-80,24),54*Zoom,Color.white,true);
            Prop(13,Offset(59,36),70*Zoom,Color.white,true);
            for(int i=0;i<3;i++)
            {
                float a=t*1.8f+seed+i*7;
                var q=Offset(Sin(a*.6f)*90,-40+Cos(a)*47);
                field.Quad(q.x,q.y,10,10,4,EmpireBatch.Tile,new Color(1,1,.48f,.5f+.48f*Sin(a)));
            }
        }

        void BuildingLife(Empire.Building b,Vector2 p,float width)
        {
            if(!b.Complete)return;
            bool forge=b.Kind==Empire.Site.Smith;
            if(!forge&&b.Kind!=Empire.Site.Hall&&b.Kind!=Empire.Site.Castle&&!b.Training.HasValue)return;
            float a=t*6+p.y*.01f;
            for(int i=-1;i<=1;i+=2)
            {
                float size=width*(.13f+.025f*Sin(a+i));
                field.Quad(p.x+i*width*.32f,p.y-width*.17f,size,size*1.45f,4,EmpireBatch.Tile,
                    new Color(1,.65f,.15f,.77f));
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
