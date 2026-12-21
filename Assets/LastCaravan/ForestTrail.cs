using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    // One continuous strip shared by the overview and world. Work in map pixels
    // so camera movement doesn't shift the grain, wheel ruts or verge stones.
    static class ForestTrail
    {
        public static readonly Rect Bounds=new Rect(180,188,1190,630);
        const int Pixels=2;

        // Record distance to the closest segment before shading so forks have no seams.
        static void Trace(float[] distance,int w,int h,Vector2[] path)
        {
            for(int k=1;k<path.Length;k++)
            {
                Vector2 a=(path[k-1]-Bounds.position)*Pixels;
                Vector2 b=(path[k]-Bounds.position)*Pixels;
                Vector2 axis=b-a;
                float inv=1/axis.sqrMagnitude;
                int x0=Max(0,FloorToInt(Min(a.x,b.x))-60);
                int x1=Min(w,CeilToInt(Max(a.x,b.x))+60);
                int y0=Max(0,FloorToInt(Min(a.y,b.y))-60);
                int y1=Min(h,CeilToInt(Max(a.y,b.y))+60);
                for(int y=y0;y<y1;y++)
                for(int x=x0;x<x1;x++)
                {
                    var delta=new Vector2(x-a.x,y-a.y);
                    var offset=delta-axis*Clamp01(Vector2.Dot(delta,axis)*inv);
                    int index=(h-1-y)*w+x;
                    distance[index]=Min(distance[index],offset.sqrMagnitude);
                }
            }
        }

        public static Texture2D Build()
        {
            const int pixels=Pixels;
            int w=(int)Bounds.width*pixels,h=(int)Bounds.height*pixels;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true);
            var data=new Color32[w*h];
            float[] distance=new float[w*h];
            System.Array.Fill(distance,3600f);
            Trace(distance,w,h,TerrainGrid.Forest);
            Trace(distance,w,h,TerrainGrid.Ruins);
            Trace(distance,w,h,TerrainGrid.Ridge);
            Trace(distance,w,h,TerrainGrid.South);
            Trace(distance,w,h,TerrainGrid.Farm);
            var sand=new Color32(255,211,133,255);
            var earth=new Color32(174,89,38,255);
            var verge=new Color32(111,94,37,255);
            var shade=new Color32(91,42,17,255);
            for(int index=0;index<distance.Length;index++)
            {
                if(distance[index]>=3600f)continue;
                float x=Bounds.x+(index%w)*.5f;
                float y=Bounds.y+(h-1-index/w)*.5f;
                float r=Sqrt(distance[index])*.5f;
                float grain=PerlinNoise(x*.41f,y*.56f);
                float dust=PerlinNoise(x*.057f,y*.12f);
                float noise=grain*.28f+dust*.72f;
                float rim=r+noise*5-2.5f;
                float rut=Abs(r-10+1.4f*Sin(x*.08f));
                float tone=.39f+.86f*noise-.19f*Max(0,1-rut/3)-.35f*InverseLerp(12,19,rim);
                Color c=Color.Lerp(earth,sand,tone);
                if(rim>16)
                {
                    float seam=Abs(Repeat(x+y*.68f+2*noise,11)-5.5f);
                    float stone=Max(seam/5.5f,Abs(rim-19)/3);
                    c=Color.Lerp(earth,sand,Clamp01(1.35f-stone+noise*.36f));
                    c=Color.Lerp(c,shade,InverseLerp(.75f,1.15f,stone)*.62f);
                    c=Color.Lerp(c,verge,InverseLerp(21,25,rim));
                }
                c.a=1-InverseLerp(22,29,rim+grain*2);
                data[index]=c;
            }
            tex.SetPixels32(data);
            tex.Apply(true,true);
            return tex;
        }
    }
}
