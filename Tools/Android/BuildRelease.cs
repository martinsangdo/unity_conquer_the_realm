using System;
using System.IO;
using System.Linq;
using LastCaravan;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Installed only in a disposable staging project by build.sh.
public static class BuildRelease
{
    const string Convoy="Assets/LastCaravan/Resources/Convoy/";
    const string Scene="Assets/LastCaravan/LastCaravan.unity";

    static void Pack(string path)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.isReadable=true;
        importer.SaveAndReimport();
        var src=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(src.format!=TextureFormat.RGBA32||!src.isDataSRGB)
            throw new Exception("Expected sRGB RGBA32: "+path);
        var dst=new Texture2D(src.width,src.height,src.format,src.mipmapCount,false)
        {
            name=src.name,filterMode=src.filterMode,wrapMode=src.wrapMode,
            anisoLevel=src.anisoLevel,mipMapBias=src.mipMapBias
        };
        int width=src.width;
        for(int m=0;m<src.mipmapCount;m++,width=Math.Max(1,width/2))
        {
            var pixels=src.GetPixelData<Color32>(m);
            var planes=dst.GetPixelData<byte>(m);
            int count=pixels.Length;
            for(int i=0;i<count;i++)
            {
                var p=pixels[i];
                var prev=i%width==0?default:pixels[i-1];
                int green=p.g-prev.g;
                planes[i]=unchecked((byte)(p.r-prev.r-green));
                planes[count+i]=unchecked((byte)green);
                planes[2*count+i]=unchecked((byte)(p.b-prev.b-green));
                planes[3*count+i]=unchecked((byte)(p.a-prev.a));
            }
        }
        dst.Apply(false,false);
        var asset=Path.ChangeExtension(path,".asset");
        AssetDatabase.CreateAsset(dst,asset);
        var check=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<Texture2D>(asset));
        EmpireTexture.Decode(check);
        if(!src.GetRawTextureData<byte>().SequenceEqual(check.GetRawTextureData<byte>()))
            throw new Exception("Texture round trip failed: "+path);
        UnityEngine.Object.DestroyImmediate(check);
        Debug.Log("Verified all mip levels: "+path);
        string error=AssetDatabase.MoveAsset(path,"Assets/"+Path.GetFileName(path));if(error.Length>0)throw new Exception(error);
    }

    public static void Run()
    {
        if(!File.Exists(".realm-staging")||EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
            throw new Exception("Use Tools/Android/build.sh in a clean staging directory");
        var bundle=Environment.GetCommandLineArgs().Contains("-realmBundle");
        EditorUserBuildSettings.buildAppBundle=bundle;
        EditorUserBuildSettings.development=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        PlayerSettings.Android.useCustomKeystore=false;
        foreach(var path in Directory.GetFiles(Convoy,"*.png"))
        {
            var name=Path.GetFileNameWithoutExtension(path);
            if(name!="StudioSplash"&&name!="hud")Pack(path);
        }
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{Scene},target=BuildTarget.Android,options=BuildOptions.None,
            extraScriptingDefines=new[]{"REALM_PACKED"},
            locationPathName=bundle?"Realm.aab":"Realm.apk"
        });
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Release build failed");
    }
}
