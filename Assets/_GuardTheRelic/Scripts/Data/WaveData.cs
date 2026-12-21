namespace GuardTheRelic
{
    [System.Serializable]
    public sealed class WaveData
    {
        // Enemy indices follow the roster. Optional lane indices cycle independently.
        public int[] enemies;
        public int[] lanes;
        public float delay = 5, interval = 1.2f;
    }
}
