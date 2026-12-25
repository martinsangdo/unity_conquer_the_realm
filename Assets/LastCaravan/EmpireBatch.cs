using System.Collections.Generic;
using UnityEngine;

namespace LastCaravan
{
    // One depth-sorted dynamic mesh for the visible portion of the world.
    sealed class EmpireBatch
    {
        readonly Mesh mesh=new Mesh{name="Kingdom field"};
        readonly Material mat;
        readonly List<Vector3> points=new(8192), uv=new(8192);
        readonly List<Color32> colors=new(8192);
        readonly List<int> indices=new(12288);
        readonly Texture2D turf, fog, geography;
        const int W=160,H=100;
        readonly byte[] cells=new byte[W*H];
        public static readonly Rect Tile=new(0,0,1,1);
        public readonly Texture2D Fortresses;
        readonly Texture2D[] armies=new Texture2D[5];
        public Texture2D Army(int level)
        {
            if(!armies[level])armies[level]=EmpireTexture.Load("Convoy/army"+level);
            return armies[level];
        }
        public Texture2D Buildings {get;private set;}
        public bool HasWalkAtlas {get;private set;}
        public bool HasAttackAtlas {get;private set;}
        public void SetTerrain(Empire run)
        {
            mat.SetTexture("_Raiders",Army(run.Level));
            var walk=EmpireTexture.Load("Convoy/walk"+run.Level);
            HasWalkAtlas=walk!=null;
            mat.SetTexture("_Walk",walk);
            var attack=EmpireTexture.Load("Convoy/attack"+run.Level);
            HasAttackAtlas=attack!=null;
            mat.SetTexture("_Attack",attack);
            Buildings=EmpireTexture.Load("Convoy/town"+run.Level);
            mat.SetTexture("_Buildings",Buildings);
            mat.SetTexture("_Animals",run.Level==0?null:EmpireTexture.Load("Convoy/animals"+run.Level));
            var terrain=run.Map;
            if(terrain.Shaped)
            {
                geography.SetPixels32(terrain.Surface);
                geography.Apply(false,false);
            }
            var bands=new Vector4[3];
            var passages=new Vector4[3];
            for(int i=0;i<terrain.Bands.Length;i++)
            {
                var b=terrain.Bands[i];
                bands[i]=new Vector4(b.Center,b.HalfWidth,b.Gap,1);
                passages[i]=b.Lanes;
            }
            mat.SetVectorArray("_Bands",bands);
            mat.SetVectorArray("_Lanes",passages);
            mat.SetVector("_Crossings",new Vector4(terrain.Horizontal?1:0,terrain.Legacy?1:0,terrain.Shaped?1:0,run.Level));
        }
        public void SetWeather(Empire run)
        {
            var p=run.WeatherCenter;
            mat.SetVector("_Squall",new Vector4(p.x,p.y,run.WeatherActive?Empire.WeatherRadius:0,run.Time));
        }
        public EmpireBatch(Texture atlas)
        {
            mesh.MarkDynamic();
            mat=new Material(Resources.Load<Shader>("EmpireField"));
            mat.SetTexture("_Town",atlas);
            Fortresses=EmpireTexture.Load("Convoy/fortresses");
            mat.SetTexture("_Fortresses",Fortresses);
            mat.SetTexture("_Motion",EmpireTexture.Load("Convoy/motion"));
            mat.SetTexture("_Regalia",EmpireTexture.Load("Convoy/regalia"));
            mat.SetTexture("_Bosses",EmpireTexture.Load("Convoy/bosses"));
            mat.SetTexture("_Stronghold",EmpireTexture.Load("Convoy/stronghold"));
            mat.SetTexture("_Scenery",EmpireTexture.Load("Convoy/scenery"));
            mat.SetTexture("_Flora",EmpireTexture.Load("Convoy/flora"));
            turf=new Texture2D(256,256,TextureFormat.RGB24,true);
            var px=new Color32[256*256];
            uint seed=671;
            for(int i=0;i<px.Length;i++)
            {
                float x=i%256/256f,y=i/256/256f;
                seed=unchecked(seed*1664525+1013904223);
                px[i]=new Color32(Noise(x,y,7),Noise(x,y,39),(byte)(seed>>24),255);
            }
            turf.SetPixels32(px);turf.Apply(true,true);mat.SetTexture("_Grass",turf);
            geography=new Texture2D(EmpireMap.Cols,EmpireMap.Rows,TextureFormat.RGBA32,false,true)
            {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            mat.SetTexture("_Geography",geography);
            fog=new Texture2D(W,H,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
            mat.SetTexture("_Fog",fog);
        }
        static byte Noise(float x,float y,int k)
        {
            float Sample(float a,float b)=>Mathf.PerlinNoise(50+a*k,50+b*k);
            return (byte)(255*Mathf.Lerp(Mathf.Lerp(Sample(x,y),Sample(x-1,y),x),
                Mathf.Lerp(Sample(x,y-1),Sample(x-1,y-1),x),y));
        }
        public void Dispose()
        {
            Object.Destroy(geography);Object.Destroy(turf);Object.Destroy(fog);Object.Destroy(mesh);Object.Destroy(mat);
        }
        internal byte[] FogCells=>cells;
        public void ClearFog()=>System.Array.Clear(cells,0,cells.Length);
        public bool Visible(Vector2 p)=>cells[Mathf.Clamp((int)(p.y/100),0,H-1)*W+Mathf.Clamp((int)(p.x/100),0,W-1)]>175;
        void Light(Vector2 pos,int r)
        {
            int x=(int)(pos.x/100),y=(int)(pos.y/100);
            for(int j=Mathf.Max(0,y-r);j<=Mathf.Min(H-1,y+r);j++)
            for(int i=Mathf.Max(0,x-r);i<=Mathf.Min(W-1,x+r);i++)
            {
                int d=(i-x)*(i-x)+(j-y)*(j-y);
                if(d<=r*r)cells[j*W+i]=255;
            }
        }
        public void Reveal(Empire e)
        {
            for(int i=0;i<cells.Length;i++)if(cells[i]>0)cells[i]=160;
            foreach(var u in e.Units)if(!u.Sheltered&&!u.Enemy&&u.Kind!=Empire.Role.Beast)Light(u.Pos,u.Kind==Empire.Role.Scout?11:6);
            foreach(var b in e.Buildings)if(!b.Enemy)Light(b.Pos,b.Capital?10:8);
            fog.LoadRawTextureData(cells);fog.Apply(false);
        }
        public void Quad(float x,float y,float w,float h,int layer,Rect region,Color32 c,bool flip=false)
        {
            int i=points.Count;
            float l=flip?region.xMax:region.xMin,r=flip?region.xMin:region.xMax;
            points.Add(new Vector3(x-w/2,y-h/2));uv.Add(new Vector3(l,region.yMax,layer));
            points.Add(new Vector3(x+w/2,y-h/2));uv.Add(new Vector3(r,region.yMax,layer));
            points.Add(new Vector3(x+w/2,y+h/2));uv.Add(new Vector3(r,region.yMin,layer));
            points.Add(new Vector3(x-w/2,y+h/2));uv.Add(new Vector3(l,region.yMin,layer));
            colors.Add(c);colors.Add(c);colors.Add(c);colors.Add(c);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i+2);indices.Add(i+3);indices.Add(i);
        }
        public void Stroke(Vector2 a,Vector2 b,float width,Color32 color)
        {
            Vector2 d=b-a;
            var normal=new Vector2(-d.y,d.x).normalized*(width*.5f);
            int i=points.Count;
            Quad(0,0,1,1,5,Tile,color);
            points[i]=a+normal;points[i+1]=b+normal;
            points[i+2]=b-normal;points[i+3]=a-normal;
        }
        public void Flush(Rect view)
        {
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,false);
            GL.PushMatrix();
            GL.Viewport(new Rect(0,0,Screen.width,Screen.height));
            GL.LoadPixelMatrix(view.xMin,view.xMax,view.yMax,view.yMin);
            mat.SetPass(0);
            Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
            GL.PopMatrix();
            points.Clear();uv.Clear();colors.Clear();indices.Clear();
        }
    }
}
