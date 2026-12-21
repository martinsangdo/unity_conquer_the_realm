#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace LastCaravan.Editor
{
    // Unity 6.6 exports the adaptive layers but leaves its logo in the
    // unversioned launcher PNG used by some APK installers and previews.
    public sealed class AndroidLauncherFallback : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string unityLibrary)
        {
            string target = Path.Combine(unityLibrary, "../launcher/src/main/res/mipmap-mdpi/app_icon.png");
            if (!File.Exists(target)) return;
            string icon = Path.Combine(Application.dataPath, "LastCaravan/Icons/LauncherFallback.png");
            File.Copy(icon, target, true);
        }
    }
}
#endif
