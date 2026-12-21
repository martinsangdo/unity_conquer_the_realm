using System;
namespace CaravanShift
{
    public sealed class AdMobServiceStub : IAdService
    {
        // TODO: Replace with GoogleMobileAds rewarded callbacks and cached interstitials.
        public void ShowRewarded_Revive(Action<bool> complete) => complete(false);
        public void ShowRewarded_DoubleGold(Action<bool> complete) => complete(false);
        public void ShowRewarded_RerollModifier(Action<bool> complete) => complete(false);
        public void ShowInterstitial_IfReady() { }
    }
}
