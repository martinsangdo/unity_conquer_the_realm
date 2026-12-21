using System;
namespace CaravanShift
{
    public interface IAdService
    {
        // Complete once on the main thread. False means cancelled or unavailable.
        void ShowRewarded_Revive(Action<bool> complete);
        void ShowRewarded_DoubleGold(Action<bool> complete);
        void ShowRewarded_RerollModifier(Action<bool> complete);
        void ShowInterstitial_IfReady();
    }
}
