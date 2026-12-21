using System;
using System.IO;
using UnityEngine;

namespace GuardTheRelic
{
    [Serializable]
    public sealed class Progress
    {
        public int gold, completed, revision;
        public int unlocked = 1;
        public int[] upgrades = new int[4];
        public int[] stars = new int[4];
        public bool sound = true;
    }

    public static class SaveSystem
    {
        const string Key = "GuardTheRelic.progress.v1";
#if UNITY_EDITOR
        public static string TestPath;
        static bool Testing => !string.IsNullOrEmpty(TestPath);
#else
        const string TestPath = null;
        static bool Testing => false;
#endif
        static string FileName => Testing ? TestPath : Path.Combine(Application.persistentDataPath, "guard-the-relic.json");

        static Progress Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var data = JsonUtility.FromJson<Progress>(json);
            return data?.upgrades?.Length == 4 && data.stars != null && data.unlocked > 0 ? data : null;
        }

        public static Progress Load(int levels = 4)
        {
            Progress best = null;
            try
            {
                if (File.Exists(FileName)) best = Decode(File.ReadAllText(FileName));
            }
            catch (Exception e) { Debug.LogWarning("Relic save unavailable: " + e.Message); }
            // If the filesystem was read-only last time, the mirror can be newer.
            if (!Testing)
            {
                try
                {
                    var backup = Decode(PlayerPrefs.GetString(Key, ""));
                    if (backup != null && (best == null || backup.revision > best.revision)) best = backup;
                }
                catch (Exception e) { Debug.LogWarning("Relic backup unavailable: " + e.Message); }
            }
            if (best == null) best = new Progress();
            if (best.stars.Length < levels) Array.Resize(ref best.stars, levels);
            return best;
        }

        public static void Write(Progress data)
        {
            data.revision++;
            string json = JsonUtility.ToJson(data);
            try
            {
                string path = FileName;
                File.WriteAllText(path + ".tmp", json);
                if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
                else File.Move(path + ".tmp", path);
            }
            catch (Exception e) { Debug.LogWarning("Relic file write failed: " + e.Message); }
            if (Testing) return;
            try
            {
                PlayerPrefs.SetString(Key, json);
                PlayerPrefs.Save();
            }
            catch (Exception e) { Debug.LogWarning("Relic backup write failed: " + e.Message); }
        }
    }
}
