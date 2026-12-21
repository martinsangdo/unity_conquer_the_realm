using UnityEngine;

namespace LastCaravan
{
    internal enum Cue { Chop, Pick, Gather, Hammer, Clash, Arrow, Alarm, Built, Trained }

    public sealed partial class Empire
    {
        internal event System.Action<Cue,Vector2> Sound;
    }

    public partial class CaravanGame
    {
        const string SoundKey=SaveKey+"soundEnabled";
        const float SoundX=605, SoundWidth=270;
        bool soundEnabled=true;
        const string MusicKey=SaveKey+"music", EffectsKey=SaveKey+"effects";
        const float MusicX=970, EffectsX=1380, VolumeY=78, StepX=145;
        AudioSource score, sounds;
        AudioClip valley,victory,defeat;
        AudioClip[] cues;
        readonly float[] readyAt=new float[(int)Cue.Trained+1];
        int musicLevel,effectsLevel;
        bool raidVisible;

        static AudioClip LoadTrack(string title)=>Resources.Load<AudioClip>("EmpireAudio/"+title);

        AudioSource AddChannel()
        {
            var channel=gameObject.AddComponent<AudioSource>();
            channel.playOnAwake=false;
            channel.spatialBlend=0;
            return channel;
        }

        void BeginAudio()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            if(score==null)
            {
                if(FindAnyObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
                score=AddChannel();
                sounds=AddChannel();
                valley=LoadTrack("Valley");
                victory=LoadTrack("Victory");
                defeat=LoadTrack("Defeat");
                cues=new AudioClip[readyAt.Length];
                for(int i=0;i<cues.Length;i++)cues[i]=LoadTrack(((Cue)i).ToString());
                soundEnabled=PlayerPrefs.GetInt(SoundKey,1)!=0;
                musicLevel=Mathf.Clamp(PlayerPrefs.GetInt(MusicKey,4),0,10);
                effectsLevel=Mathf.Clamp(PlayerPrefs.GetInt(EffectsKey,7),0,10);
                ApplyVolumes();
            }
            sounds.Stop();
            raidVisible=false;
            System.Array.Clear(readyAt,0,readyAt.Length);
            EmpireRun.Sound+=PlayCue;
            PlayScore(valley,true);
        }

        void PlayScore(AudioClip track,bool loop)
        {
            if(score==null)return;
            score.Stop();
            score.clip=track;
            score.loop=loop;
            if(track!=null)score.Play();
        }

        void PlayCue(Cue cue,Vector2 position)
        {
            int id=(int)cue;
            float now=Time.unscaledTime;
            if(!soundEnabled||effectsLevel==0||now<readyAt[id]||cues[id]==null)return;
            bool local=id<(int)Cue.Alarm;
            if(local&&(!field.Visible(position)||!InView(ScreenPoint(position))))return;
            readyAt[id]=now+(cue switch {
                Cue.Alarm=>12f, Cue.Clash or Cue.Arrow=>.17f, Cue.Hammer=>.85f, _=>.35f
            });
            sounds.PlayOneShot(cues[id],local?.29f:.68f);
        }

        void ApplyVolumes()
        {
            score.volume=soundEnabled?musicLevel*.08f:0;
            sounds.volume=soundEnabled?effectsLevel*.1f:0;
        }

        void ToggleSound()
        {
            if(score==null)return;
            soundEnabled=!soundEnabled;
            if(!soundEnabled)sounds.Stop();
            ApplyVolumes();
            PlayerPrefs.SetInt(SoundKey,soundEnabled?1:0);
            PlayerPrefs.Save();
        }

        void VolumeRow(string title,float x,int level)
        {
            Text(title,x,VolumeY-21,30,cream);
            Text(level==0?"Off":$"{level*10}%",x,VolumeY+19,34,gold);
            for(int sign=-1;sign<=1;sign+=2)
            {
                float cx=x+sign*StepX;
                Plate(cx,VolumeY,91,87);
                Text(sign<0?"−":"+",cx,VolumeY,49);
            }
        }

        bool VolumeTap(Vector2 p,bool music)
        {
            float x=music?MusicX:EffectsX;
            int step=p.x<x?-1:1;
            if(!Near(p,x+step*StepX,VolumeY,104,108))return false;
            if(score==null)return true;
            int level=Mathf.Clamp((music?musicLevel:effectsLevel)+step,0,10);
            if(music)musicLevel=level;
            else effectsLevel=level;
            ApplyVolumes();
            PlayerPrefs.SetInt(music?MusicKey:EffectsKey,level);
            PlayerPrefs.Save();
            if(!music&&level>0)PlayCue(Cue.Trained,Vector2.zero);
            return true;
        }
    }
}
