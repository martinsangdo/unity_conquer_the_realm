using UnityEngine;
using UnityEditor;
using System.IO;
namespace LastCaravan.Editor
{
    public static class BakeCaravan
    {
        public static void Bake()
        {
            const string dir="Assets/LastCaravan/Resources/Convoy/";
            foreach(var name in new[]{"cast","cart","hud","foes","boss","bg0","bg1","bg2"})
            {
                string file=dir+name+".png";
                var im=(TextureImporter)AssetImporter.GetAtPath(file);
                im.textureType=TextureImporterType.Default;
                im.npotScale=TextureImporterNPOTScale.None;
                im.mipmapEnabled=false;
                im.alphaIsTransparency=true;
                im.textureCompression=TextureImporterCompression.Uncompressed;
                im.wrapMode=TextureWrapMode.Clamp;
                im.SaveAndReimport();
                if(name.StartsWith("bg"))continue;
                int n=name=="boss"?2:name=="cart"||name=="hud"?3:4;
                var tex=new Texture2D(2,2);
                tex.LoadImage(File.ReadAllBytes(file));
                int w=tex.width,h=tex.height;
                var px=tex.GetPixels32();
                using var writer=new StreamWriter(dir+name+".txt");
                for(int i=0;i<n*n;i++)
                {
                    int left=w,right=0,bottom=h,top=0;
                    int col=i%n,row=n-1-i/n;
                    int split=name=="hud"?440*w/1254:w/n;
                    int start=col==1?split:col*w/n, end=col==0?split:(col+1)*w/n;
                    for(int y=row*h/n;y<(row+1)*h/n;y++)
                    for(int x=start;x<end;x++)
                    {
                        if(px[y*w+x].a<160)continue;
                        left=Mathf.Min(left,x);right=Mathf.Max(right,x);
                        bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);
                    }
                    writer.WriteLine($"{left} {bottom} {right-left+1} {top-bottom+1}");
                }
                Object.DestroyImmediate(tex);
            }
            AssetDatabase.Refresh();
        }
    }
}
