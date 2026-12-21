using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        static string EmpirePath=>Path.Combine(Application.persistentDataPath,"empire-v1.dat");

        void OnApplicationPause(bool suspended)
        {
            if(suspended&&EmpireRun!=null)SuspendEmpire();
        }

        void OnApplicationQuit()=>SaveEmpire();

        void SuspendEmpire()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            if(!EmpireEnded)atlasOpen=true;
            pressing=boxSelect=panning=multi=false;
            SaveEmpire();
        }

        void SaveEmpire()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            if(EmpireRun==null)return;
            try
            {
                string path=EmpirePath;
                if(EmpireEnded)
                {
                    File.Delete(path);
                    return;
                }
                using var data=new MemoryStream();
                using var writer=new BinaryWriter(data);
                var center=map.Unproject(new Vector2(800,450));
                writer.Write(center.x);
                writer.Write(center.y);
                writer.Write(map.Zoom);
                writer.Write(assigned);
                writer.Write(field.FogCells);
                EmpireRun.WriteState(writer);
                writer.Flush();
                using var hash=SHA256.Create();
                writer.Write(hash.ComputeHash(data.GetBuffer(),0,(int)data.Length));
                File.WriteAllBytes(path+".tmp",data.ToArray());
                if(File.Exists(path))File.Replace(path+".tmp",path,null);
                else File.Move(path+".tmp",path);
            }
            catch(Exception e){Debug.LogWarning("Could not save Empire: "+e.Message);}
        }

        void RestoreEmpire()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            try
            {
                if(!File.Exists(EmpirePath))return;
                byte[] bytes=File.ReadAllBytes(EmpirePath);
                int size=bytes.Length-32;
                if(size<field.FogCells.Length)throw new InvalidDataException();
                using var hash=SHA256.Create();
                var digest=hash.ComputeHash(bytes,0,size);
                for(int i=0;i<digest.Length;i++)
                    if(digest[i]!=bytes[size+i])throw new InvalidDataException("Damaged save");

                using var stream=new MemoryStream(bytes,0,size);
                using var reader=new BinaryReader(stream);
                var center=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                float zoom=reader.ReadSingle();
                bool hadOrders=reader.ReadBoolean();
                var fog=reader.ReadBytes(field.FogCells.Length);
                var restored=new Empire(reader);
                if(stream.Position!=size)throw new InvalidDataException();

                RestoreWildlife(restored);
                EmpireRun=restored;
                assigned=hadOrders;
                map.RestoreEmpireView(center,zoom);
                cameraAnchor=center;
                fog.CopyTo(field.FogCells,0);
                field.Reveal(restored);
                atlasOpen=true;
            }
            catch(Exception e){Debug.LogWarning("Could not restore Empire: "+e.Message);}
        }
    }
}
