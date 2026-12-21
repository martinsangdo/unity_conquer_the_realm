using UnityEngine;
using static UnityEngine.Mathf;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        sealed class Sheet
        {
            public readonly Texture2D texture;
            public readonly Rect[] uv;
            public Sheet(string key)
            {
                texture=Resources.Load<Texture2D>("Convoy/"+key);
                string[] rows=Resources.Load<TextAsset>("Convoy/"+key).text.Trim().Split('\n');
                uv=new Rect[rows.Length];
                for(int i=0;i<rows.Length;i++)
                {
                    var r=System.Array.ConvertAll(rows[i].Split(' '),int.Parse);
                    float w=texture.width,h=texture.height;
                    uv[i]=new Rect(r[0]/w,r[1]/h,r[2]/w,r[3]/h);
                }
            }
        }

        Sheet cast,cart,foes,hud,boss;
        readonly Texture2D[] bg=new Texture2D[3];
        Texture2D glow,dome;
        GUIStyle label;
        static readonly Color ink=new Color32(16,12,23,255), navy=new Color32(16,37,69,255),
            gold=new Color32(255,197,66,255), cream=new Color32(255,244,200,255),
            bronze=new Color32(134,66,21,255), blue=new Color32(41,79,122,255);
        void LoadArt()
        {
            for(int i=0;i<3;i++)bg[i]=Resources.Load<Texture2D>("Convoy/bg"+i);
            cart=new Sheet("cart"); cast=new Sheet("cast"); foes=new Sheet("foes");
            hud=new Sheet("hud"); boss=new Sheet("boss");
            forestTexture=ForestTrail.Build();
            glow=Radial(false);
            dome=Radial(true);
        }

        // The barrier has a bright rim and a faint translucent center.
        static Texture2D Radial(bool barrier)
        {
            const int size=512;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var px=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(256,256))/256;
                float rim=Clamp01(1-Abs(d-.93f)*60);
                px[y*size+x]=barrier ? new Color(.12f+rim,.78f+.22f*rim,1,
                    (d<.93f?.11f:0)+.43f*Clamp01(1-Abs(d-.93f)*15)+rim)
                    : new Color(1,1,1,Pow(Clamp01(1-d),2));
            }
            tex.SetPixels32(px);tex.Apply(false,true);
            return tex;
        }
        void OnDestroy(){readyAd?.Destroy();showingAd?.Destroy();field?.Dispose();Destroy(glow);Destroy(dome);Destroy(forestTexture);}
        // Apply the rotation in the same design space as the sprite, before
        // the landscape fit transform. GUIUtility rotates in screen space.
        static void Rotate(float degrees,Vector2 pivot)
        {
            Vector3 center=pivot;
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(center,Quaternion.Euler(0,0,degrees),Vector3.one)*
                Matrix4x4.Translate(-center);
        }

        void Sprite(Sheet sheet,int frame,float x,float y,float w,float h,bool flip=false,float angle=0)
        {
            Rect uv=sheet.uv[frame];
            if(flip){uv.x+=uv.width;uv.width=-uv.width;}
            var old=GUI.matrix;
            if(angle!=0)Rotate(angle,new Vector2(x,y));
            GUI.DrawTextureWithTexCoords(new Rect(x-w/2,y-h/2,w,h),sheet.texture,uv);
            if(angle!=0)GUI.matrix=old;
        }
        void Shine(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),glow);
            GUI.color=Color.white;
        }
        void Box(float x,float y,float w,float h,Color c,float radius=0)
        {
            GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }
        void Plate(float x,float y,float w,float h,bool lit=false,float r=30)
        {
            Box(x,y+4,w+6,h+8,ink,r+3);
            Box(x,y+3,w,h+5,bronze,r);
            Box(x,y-1,w,h,gold,r);
            Box(x,y-3,w-6,h-6,cream,r);
            Box(x,y,w-12,h-11,lit?bronze:blue,r-4);
            Box(x,y+2,w-18,h-19,lit?new Color32(186,74,12,255):navy,r-6);
        }
        void Text(string value,float x,float y,int size,Color? color=null)
        {
            label??=new GUIStyle {font=displayFont,alignment=TextAnchor.MiddleCenter};
            label.fontSize=size;
            var rect=new Rect(x-700,y-size,1400,size*2);
            label.normal.textColor=ink;
            rect.y+=3;GUI.Label(rect,value,label);
            rect.y-=3;
            label.normal.textColor=color??cream;
            GUI.Label(rect,value,label);
        }
        void Button(string value,float x,float y,float w=448,bool lit=false)
        {
            Plate(x,y,w,104,lit,42);
            Text(value,x,y,47);
        }
        void Line(Vector2 a,Vector2 b,float width,Color c)
        {
            var v=b-a;var old=GUI.matrix;
            Rotate(Atan2(v.y,v.x)*Rad2Deg,a);
            Box(a.x+v.magnitude/2,a.y,v.magnitude,width,c,width/2);
            GUI.matrix=old;
        }
    }
}
