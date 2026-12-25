using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace LastCaravan
{
    public partial class CaravanGame
    {
        // Original Emerald files start with a unit count. Later classic maps
        // use -1..-4. Keep those formats when continuing an existing campaign.
        const int RegionalMapTag=-100,ShapedMapTag=-200;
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
            if(!EmpireEnded&&!levelPicker)atlasOpen=true;
            pressing=boxSelect=panning=multi=false;
            SaveEmpire();
        }

        void ResetEmpire()
        {
            try
            {
#if UNITY_EDITOR
                if(!Testing)
#endif
                {
                    File.Delete(EmpirePath+".tmp");
                    File.Delete(EmpirePath);
                }
            }
            catch(Exception e)
            {
                Debug.LogWarning("Could not reset Empire: "+e.Message);
                settings=SettingsPage.ResetFailed;
                return;
            }
            ResetDefeats();
            settings=SettingsPage.Closed;
            StartEmpire();
            // As on first launch, suppress autosaves until a level is chosen.
            levelPicker=true;
        }

        void SaveEmpire()
        {
#if UNITY_EDITOR
            if(Testing)return;
#endif
            if(EmpireRun==null||levelPicker&&!atlasOpen)return;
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
                if(EmpireRun.Map.Shaped)writer.Write(ShapedMapTag-EmpireRun.Level);
                else if(!EmpireRun.Map.Legacy)writer.Write(RegionalMapTag-EmpireRun.Level);
                else if(EmpireRun.Level!=0)writer.Write(-EmpireRun.Level);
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
                int marker=reader.ReadInt32();
                bool legacy=marker>RegionalMapTag;
                bool shaped=marker<=ShapedMapTag;
                int level=shaped?ShapedMapTag-marker:!legacy?RegionalMapTag-marker:marker<0?-marker:0;
                if(level>=LevelNames.Length)throw new InvalidDataException("Unknown level");
                if(marker>=0)stream.Position-=sizeof(int);
                var restored=new Empire(reader,level,legacy,!shaped);
                if(stream.Position!=size)throw new InvalidDataException();

                if(level!=0||!shaped)
                {
                    // Recreate decorative clearings from the original, unharvested map.
                    EmpireRun=new Empire(level,legacy,level!=0&&restored.Capital.Pos==EmpireMap.Home,!shaped);
                    SeedWoodland();
                }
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
