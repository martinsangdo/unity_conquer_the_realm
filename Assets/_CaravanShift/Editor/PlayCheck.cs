using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace CaravanShift.Editor
{
    // Run with Unity -batchmode -projectPath ... -executeMethod CaravanShift.Editor.PlayCheck.Run
    [InitializeOnLoad]
    public static class PlayCheck
    {
        const string Key = "CaravanShift.Check";
        static PlayCheck()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.update += Check;
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_CaravanShift/CaravanShift.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        static void Expect(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }
        static void CheckControl(VisualElement ui, VisualElement button)
        {
            ui.panel.Pick(Vector2.zero);
            var hit = ui.panel.Pick(button.worldBound.center);
            Debug.Log(button.name + " bounds " + button.worldBound + " hit " + hit);
            Expect(button.layout.height > 40 && (hit == button || button.Contains(hit)), "Hit target " + button.name);
        }

        static int frames;
        static void Check()
        {
            if (!EditorApplication.isPlaying || ++frames < 12) return;
            try
            {
                var g = UnityEngine.Object.FindAnyObjectByType<GamePhaseManager>();
                Expect(g && g.Data != null, "Startup");
                var ui = g.GetComponent<UIDocument>().rootVisualElement;
                ui.panel.Pick(Vector2.zero);
                foreach (var id in new[]{"frame","title","start","notice","shop"})
                    Debug.Log(id + " " + ui.Q(id).layout);
                Expect(ui.Q("start").layout.yMax <= 920 && ui.Q("start").layout.height > 50, "Start layout");
                SaveSystem.TestPath = System.IO.Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json");
                CheckControl(ui, ui.Q("start"));
                int runs = g.Data.runs;
                var mod = g.Modifier;
                g.Reroll();
                Expect(mod != g.Modifier, "Reroll");
                g.Begin();
                CheckControl(ui, ui.Q("heroes")[0]);
                CheckControl(ui, ui.Q("heroes")[3]);
                for (int i=0; i<22; i++) g.Match(g.Prep.Cards[0]);
                g.Step(20);
                Expect(g.State == Phase.Phase2_Road && g.Prep.Boost == 2.5f, "Road transition");
                CheckControl(ui, ui.Q("lanes")[0]);
                CheckControl(ui, ui.Q("lanes")[2]);
                for (int i=0; i<3; i++) CheckControl(ui, ui.Q("dock")[i]);
                for (int i=0; i<460 && g.State == Phase.Phase2_Road; i++)
                {
                    for (int j=0; j<3; j++) g.Strike(j);
                    if (g.Road.Charge >= 1) g.Breath();
                    g.Step(.1f);
                }
                Expect(g.State == Phase.Phase3_Boss && g.Gate == 100, "Boss transition");
                CheckControl(ui, ui.Q("parry"));
                Expect(Vector2.Distance(ui.Q("ring").worldBound.center, ui.Q("shield").worldBound.center) < 2, "Ring alignment");
                for (int i=0; i<2500 && g.State == Phase.Phase3_Boss; i++)
                {
                    g.Step(.01f);
                    if (Mathf.Abs(g.Boss.RingScale - 1) < .01f) g.Parry();
                }
                Expect(g.Won && g.State == Phase.Summary, "Victory");
                int gold = g.Data.gold, bonus = g.Gold;
                g.DoubleGold(); g.DoubleGold();
                Expect(g.Data.gold == gold + bonus, "Single reward");
                int level = g.Data.levels[0];
                g.Buy(0);
                Expect(SaveSystem.Load().levels[0] == Mathf.Min(10,level+1), "Upgrade save");
                g.Menu(); g.Begin(); g.Step(20);
                for (int i=0; i<450 && !g.Reviving; i++) g.Step(.1f);
                Expect(g.Reviving, "Revive prompt");
                CheckControl(ui, ui.Q("rescue"));
                g.Revive();
                Expect(g.Gate == 50, "Revive health");
                for (int i=0; i<450 && g.State != Phase.Summary; i++) g.Step(.1f);
                Expect(g.State == Phase.Summary && !g.Won, "Single revive");
                g.Menu(); g.Begin(); g.Step(20);
                for (int i=0; i<450 && g.State == Phase.Phase2_Road; i++)
                {
                    for (int j=0; j<3; j++) g.Strike(j);
                    g.Step(.11f);
                }
                Expect(g.State == Phase.Phase3_Boss, "Retry boss");
                // Simulate the boss deadline without a final input.
                g.Boss.Tick(24.99f);
                g.Step(.02f);
                Expect(g.State == Phase.Summary && !g.Won && SaveSystem.Load().runs == runs + 3, "Timeout");
                Debug.Log("CARAVAN PLAY CHECK PASSED");
                SessionState.EraseBool(Key);
                EditorApplication.Exit(0);
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                SessionState.EraseBool(Key);
                EditorApplication.Exit(1);
            }
        }
    }
}
