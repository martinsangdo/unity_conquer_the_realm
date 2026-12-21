using System;
using UnityEngine;
namespace CaravanShift
{
    public sealed class MockAdService : IAdService
    {
        public void ShowRewarded_Revive(Action<bool> complete) => complete(true);
        public void ShowRewarded_DoubleGold(Action<bool> complete) => complete(true);
        public void ShowRewarded_RerollModifier(Action<bool> complete) => complete(true);
        public void ShowInterstitial_IfReady() => Debug.Log("Mock interstitial");
    }
}
