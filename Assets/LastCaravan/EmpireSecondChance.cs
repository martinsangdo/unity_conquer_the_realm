using System;
using System.Threading;
using GoogleMobileAds.Api;
using UnityEngine;

namespace LastCaravan
{
    public sealed partial class Empire
    {
        internal void GrantSecondChance()
        {
            own.wood+=30;
            own.food+=20;
        }
    }

    public partial class CaravanGame
    {
        const string ChanceKey=SaveKey+"secondChance.";
#if UNITY_IOS && !UNITY_EDITOR
        const string IosTestUnit="ca-app-pub-3940256099942544/1712485313";
        static string RewardUnit=>Debug.isDebugBuild?IosTestUnit:"ca-app-pub-8762959223087619/8833181590";
#else
        const string AndroidTestUnit="ca-app-pub-3940256099942544/5224354917";
#if UNITY_ANDROID && !UNITY_EDITOR
        static string RewardUnit=>Debug.isDebugBuild?AndroidTestUnit:"ca-app-pub-8762959223087619/4507494590";
#else
        const string RewardUnit=AndroidTestUnit;
#endif
#endif
        RewardedAd readyAd,showingAd;
        bool returningPlayer,initializingAds,adsInitialized,loadingAd,earnedBonus;
        double expiresAt,showDeadline;
        double nextChanceLoad=double.PositiveInfinity;
        int chanceRetries;
        static string LossKey(int level)=>ChanceKey+"loss."+level;

        void BeginChanceSession()
        {
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            MigrateAdViews();
            returningPlayer=PlayerPrefs.HasKey(ChanceKey+"played");
            if(returningPlayer)return;
            PlayerPrefs.SetInt(ChanceKey+"played",1);
            PlayerPrefs.Save();
#endif
        }

        void ResetDefeats()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            for(int i=0;i<LevelNames.Length;i++)PlayerPrefs.DeleteKey(LossKey(i));
            PlayerPrefs.Save();
        }

        const int MaxAdViews=4;
        const long ViewWindowSeconds=24*60*60;
        static string ViewKey(int slot)=>ChanceKey+"view."+slot;

        static long ReadTimestamp(string key)
        {
            long.TryParse(PlayerPrefs.GetString(key,"0"),out long value);
            return value;
        }

        // Older saves only know the latest reward time for the whole count.
        static void MigrateAdViews()
        {
            string countKey=ChanceKey+"count";
            if(!PlayerPrefs.HasKey(countKey))return;
            int count=Math.Min(MaxAdViews,PlayerPrefs.GetInt(countKey));
            string last=PlayerPrefs.GetString(ChanceKey+"last","0");
            for(int i=0;i<count;i++)PlayerPrefs.SetString(ViewKey(i),last);
            PlayerPrefs.DeleteKey(countKey);
            PlayerPrefs.DeleteKey(ChanceKey+"day");
            PlayerPrefs.Save();
        }

        static int AvailableViewSlot(long now)
        {
            for(int i=0;i<MaxAdViews;i++)
                if(now-ReadTimestamp(ViewKey(i))>=ViewWindowSeconds)return i;
            return -1;
        }

        static void RecordAdView(long openedAt)
        {
            int slot=AvailableViewSlot(openedAt);
            if(slot<0)return;
            PlayerPrefs.SetString(ViewKey(slot),openedAt.ToString());
            PlayerPrefs.Save();
        }

        bool CanRequestChance()
        {
            if(!returningPlayer)return false;
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return now-ReadTimestamp(ChanceKey+"last")>=900&&AvailableViewSlot(now)>=0;
        }

        // Called once on the simulation tick that ends a run, never on repaint or save.
        void RecordOutcome()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            string key=LossKey(EmpireRun.Level);
            int losses=EmpireRun.Won?0:Math.Min(2,PlayerPrefs.GetInt(key)+1);
            PlayerPrefs.SetInt(key,losses);
            PlayerPrefs.Save();
            if(losses==2&&CanRequestChance())
            {
                chanceRetries=0;
                nextChanceLoad=0;
            }
        }

        bool ChanceAvailable=>EmpireRun.Lost&&readyAd!=null&&
            Time.realtimeSinceStartupAsDouble<expiresAt&&readyAd.CanShowAd()&&CanRequestChance();

        void ScheduleChanceRetry()
        {
            // Back off for 5, 10 and 20 seconds, then leave Free Retry available.
            if(chanceRetries<3)
                nextChanceLoad=Time.realtimeSinceStartupAsDouble+(5 << chanceRetries++);
        }

        // Only pump requests while the defeat screen is visible. A new loss can
        // queue its own request while an earlier run's callback is still pending.
        void UpdateChanceLoad()
        {
            if(Time.realtimeSinceStartupAsDouble<nextChanceLoad||initializingAds||loadingAd||
                !Application.isFocused)return;
            nextChanceLoad=double.PositiveInfinity;
            var run=EmpireRun;
            if(!run.Lost||readyAd!=null||showingAd!=null||!CanRequestChance()||
                PlayerPrefs.GetInt(LossKey(run.Level))<2)return;
            var main=SynchronizationContext.Current;
            try
            {
                if(!adsInitialized)
                {
                    initializingAds=true;
                    MobileAds.Initialize(status=>main.Post(_=>{
                        if(!this)return;
                        initializingAds=false;
                        adsInitialized=status!=null;
                        if(run!=EmpireRun)return;
                        if(adsInitialized)nextChanceLoad=0;
                        else ScheduleChanceRetry();
                    },null));
                    return;
                }
                loadingAd=true;
                RewardedAd.Load(RewardUnit,new AdRequest(),(ad,error)=>main.Post(_=>{
                    loadingAd=false;
                    if(!this||error!=null||ad==null||run!=EmpireRun)
                    {
                        ad?.Destroy();
                        if(this&&run==EmpireRun)ScheduleChanceRetry();
                        return;
                    }
                    readyAd=ad;
                    expiresAt=Time.realtimeSinceStartupAsDouble+3300;
                },null));
            }
            catch(Exception e)
            {
                initializingAds=loadingAd=false;
                ScheduleChanceRetry();
                Debug.LogWarning("Second Chance unavailable: "+e.Message);
            }
        }

        void ShowChance()
        {
            if(!ChanceAvailable)return;
            var main=SynchronizationContext.Current;
            var ad=showingAd=readyAd;
            readyAd=null;
            earnedBonus=false;
            showDeadline=Time.realtimeSinceStartupAsDouble+120;
            sounds?.Stop();
#if UNITY_EDITOR
            // The SDK placeholder uses uGUI, while the game itself uses IMGUI.
            if(UnityEngine.EventSystems.EventSystem.current==null)
            {
                var events=new GameObject("AdMob editor input",typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
                events.transform.SetParent(transform);
            }
#endif
            // Count exposure even when the player dismisses before earning a reward.
            int opened=0;
            ad.OnAdFullScreenContentOpened+=()=>{
                if(Interlocked.Exchange(ref opened,1)!=0)return;
                long openedAt=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                main.Post(_=>RecordAdView(openedAt),null);
            };
            ad.OnAdFullScreenContentClosed+=()=>main.Post(_=>{
                if(!this||ad!=showingAd)return;
                // Allow a late reward callback to reach the main thread after dismissal.
                if(earnedBonus)FinishChance(ad,true);
                else showDeadline=Time.realtimeSinceStartupAsDouble+1;
            },null);
            ad.OnAdFullScreenContentFailed+=error=>main.Post(_=>FinishChance(ad,false),null);
            try
            {
                ad.Show(reward=>main.Post(_=>{
                    if(this&&showingAd==ad)earnedBonus=true;
                },null));
            }
            catch(Exception e)
            {
                Debug.LogWarning("Second Chance failed: "+e.Message);
                FinishChance(ad,false);
            }
        }

        void FinishChance(RewardedAd ad,bool closed)
        {
            if(!this||showingAd!=ad)return;
            showingAd=null;
            ad.Destroy();
            if(!closed||!earnedBonus||!EmpireRun.Lost)return;
            PlayerPrefs.SetString(ChanceKey+"last",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();
            StartEmpire(false,EmpireRun.Level);
            EmpireRun.GrantSecondChance();
            SaveEmpire();
        }
    }
}
