using System;
namespace GuardTheRelic
{
    public interface IAdService
    {
        // Complete exactly once on Unity's main thread, false for cancel or unavailable.
        void ShowRewarded_Reinforcements(Action<bool> complete);
        void ShowRewarded_Revive(Action<bool> complete);
        void ShowRewarded_DoubleGold(Action<bool> complete);
        void ShowInterstitial_IfReady();
    }
}
