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
        const float SoundX=605, SoundY=78, SoundWidth=270;
        bool soundEnabled=true;
        AudioSource sounds;
        AudioClip[] cues;
        readonly float[] readyAt=new float[(int)Cue.Trained+1];
        bool raidVisible;

        static AudioClip LoadTrack(string title)=>Resources.Load<AudioClip>("EmpireAudio/"+title);

        void BeginAudio()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            if(sounds==null)
            {
                if(FindAnyObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
                sounds=gameObject.AddComponent<AudioSource>();
                sounds.playOnAwake=false;
                sounds.spatialBlend=0;
                sounds.volume=.7f;
                cues=new AudioClip[readyAt.Length];
                for(int i=0;i<cues.Length;i++)cues[i]=LoadTrack(((Cue)i).ToString());
                soundEnabled=PlayerPrefs.GetInt(SoundKey,1)!=0;
            }
            sounds.Stop();
            raidVisible=false;
            System.Array.Clear(readyAt,0,readyAt.Length);
            EmpireRun.Sound+=PlayCue;
        }

        void PlayCue(Cue cue,Vector2 position)
        {
            int id=(int)cue;
            float now=Time.unscaledTime;
            if(!soundEnabled||now<readyAt[id]||cues[id]==null)return;
            bool local=id<(int)Cue.Alarm;
            if(local&&(!field.Visible(position)||!InView(ScreenPoint(position))))return;
            readyAt[id]=now+(cue switch {
                Cue.Alarm=>12f, Cue.Clash or Cue.Arrow=>.17f, Cue.Hammer=>.85f, _=>.35f
            });
            sounds.PlayOneShot(cues[id],local?.29f:.68f);
        }

        void ToggleSound()
        {
            if(sounds==null)return;
            soundEnabled=!soundEnabled;
            if(!soundEnabled)sounds.Stop();
            PlayerPrefs.SetInt(SoundKey,soundEnabled?1:0);
            PlayerPrefs.Save();
        }
    }
}
