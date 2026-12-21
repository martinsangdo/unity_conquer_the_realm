using System;
namespace GuardTheRelic
{
    public sealed class AdMobServiceStub : IAdService
    {
        // TODO: Replace with GoogleMobileAds rewarded and cached interstitial callbacks.
        public void ShowRewarded_Reinforcements(Action<bool> complete) => complete(false);
        public void ShowRewarded_Revive(Action<bool> complete) => complete(false);
        public void ShowRewarded_DoubleGold(Action<bool> complete) => complete(false);
        public void ShowInterstitial_IfReady() { }
    }
}
