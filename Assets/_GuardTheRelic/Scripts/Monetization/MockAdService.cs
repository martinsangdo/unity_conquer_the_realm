using System;
using UnityEngine;

namespace GuardTheRelic
{
    public sealed class MockAdService : IAdService
    {
        public void ShowRewarded_Reinforcements(Action<bool> complete) => complete(true);
        public void ShowRewarded_Revive(Action<bool> complete) => complete(true);
        public void ShowRewarded_DoubleGold(Action<bool> complete) => complete(true);
        public void ShowInterstitial_IfReady() => Debug.Log("Guard the Relic mock interstitial");
    }
}
