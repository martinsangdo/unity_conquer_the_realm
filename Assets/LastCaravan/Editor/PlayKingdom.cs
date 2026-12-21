using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastCaravan.Editor
{
    public static class PlayKingdom
    {
        const string Pending = "ConquerTheRealm.Play";
        [MenuItem("Tools/Conquer the Realm/Play Emerald Valley")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene("Assets/LastCaravan/LastCaravan.unity");
            SessionState.SetBool(Pending,true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;
                SessionState.EraseBool(Pending);
                var view=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
                view.Show();
                view.Focus();
                int frames=0;
                void ReportReady()
                {
                    if(EditorApplication.isPlaying)
                    {
                        if(++frames==12 && (Screen.height<240||Screen.width<400))view.maximized=true;
                        if(frames<45)return;
                    }
                    EditorApplication.update-=ReportReady;
                    if(!EditorApplication.isPlaying)return;
                    var game=Object.FindAnyObjectByType<CaravanGame>();
                    if(game!=null&&game.EmpireRun!=null&&!CaravanGame.Testing)
                        Debug.Log($"KINGDOM READY {Application.dataPath} {Screen.width}x{Screen.height} Empire {game.EmpireRun.Population}");
                }
                EditorApplication.update+=ReportReady;
            };
        }
    }
}
