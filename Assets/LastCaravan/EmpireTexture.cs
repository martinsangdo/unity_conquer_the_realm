using Unity.Collections;
using UnityEngine;

namespace LastCaravan
{
    // The release builder separates color channels and stores horizontal
    // differences so ZIP can compress the original RGBA32 mip chain losslessly.
    public static class EmpireTexture
    {
        public static Texture2D Load(string path)
        {
            var texture=Resources.Load<Texture2D>(path);
#if REALM_PACKED
            // Apply discards the CPU copy. A second Resources.Load returns
            // the already decoded texture unless Unity has unloaded it.
            if(texture && texture.isReadable)
            {
                Decode(texture);
                texture.Apply(false,true);
            }
#endif
            return texture;
        }

#if UNITY_EDITOR || REALM_PACKED
        public static void Decode(Texture2D texture)
        {
            int width=texture.width;
            for(int m=0;m<texture.mipmapCount;m++,width=Mathf.Max(1,width/2))
            {
                var pixels=texture.GetPixelData<Color32>(m);
                int count=pixels.Length;
                using var planes=new NativeArray<byte>(texture.GetPixelData<byte>(m),Allocator.TempJob);
                for(int y=0;y<count;y+=width)
                {
                    int r=0,g=0,b=0,a=0;
                    for(int i=y;i<y+width;i++)
                    {
                        r+=planes[i];
                        g+=planes[count+i];
                        b+=planes[2*count+i];
                        a+=planes[3*count+i];
                        pixels[i]=new Color32(unchecked((byte)(r+g)),unchecked((byte)g),
                            unchecked((byte)(b+g)),unchecked((byte)a));
                    }
                }
            }
        }
#endif
    }
}
