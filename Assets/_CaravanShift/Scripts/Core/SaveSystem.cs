using System;
using System.IO;
using UnityEngine;

namespace CaravanShift
{
    [Serializable]
    public class Progress
    {
        public int gold, runs, best, daily;
        public int caravanRank = 1;
        public string day;
        public int[] levels = new int[3];

        public void RefreshDay()
        {
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (day == today) return;
            daily = 0;
            day = today;
        }
    }

    public static class SaveSystem
    {
#if UNITY_EDITOR
        public static string TestPath;
        static string FileName => TestPath ?? Path.Combine(Application.persistentDataPath, "caravan.json");
#else
        static string FileName => Path.Combine(Application.persistentDataPath, "caravan.json");
#endif
        public static Progress Load()
        {
            foreach (var path in new[] { FileName, FileName + ".bak" })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var data = JsonUtility.FromJson<Progress>(File.ReadAllText(path));
                    if (data?.levels?.Length != 3) continue;
                    data.RefreshDay();
                    return data;
                }
                catch (Exception e) { Debug.LogWarning(e.Message); }
            }
            var fresh = new Progress();
            fresh.RefreshDay();
            return fresh;
        }

        public static void Write(Progress data)
        {
            try
            {
                string path = FileName;
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
            }
            catch (Exception e) { Debug.LogError("Caravan save failed: " + e.Message); }
        }
    }
}
