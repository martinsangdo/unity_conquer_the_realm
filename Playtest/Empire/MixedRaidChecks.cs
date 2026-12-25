using System;
using System.Collections.Generic;
using System.IO;
using LastCaravan;
using UnityEngine;
using static LastCaravan.Empire;

public static class MixedRaidChecks
{
    static void Check(bool condition,string reason)
    {
        if(!condition)throw new Exception(reason);
    }

    static void CheckHealing(Empire game,Unit healer,Unit ally)
    {
        // Isolate the healer with a wounded ally and a closer wounded opponent.
        var opponent=game.Scout;
        healer.Pos=game.Capital.Pos+new Vector2(0,900);
        ally.Pos=healer.Pos+new Vector2(140,0);
        opponent.Pos=healer.Pos-new Vector2(70,0);
        foreach(var u in new[]{healer,ally,opponent})
        {
            u.Target=null;
            u.Task=Job.Idle;
            u.reload=u==healer?0:game.Time+1;
        }
        float before=ally.HP=ally.MaxHP*.5f;
        float other=opponent.HP=opponent.MaxHP*.5f;
        game.Tick(.05f);
        Check(ally.HP>before&&opponent.HP==other,"Enemy healer must heal only its own side");
    }

    static Empire Reload(Empire game)
    {
        using var bytes=new MemoryStream();
        using var writer=new BinaryWriter(bytes);
        game.WriteState(writer);
        writer.Flush();
        bytes.Position=0;
        using var reader=new BinaryReader(bytes);
        return new Empire(reader,game.Level);
    }

    static void CheckSkewedRoster()
    {
        var game=new Empire();
        game.Tick(122);
        game.Units.Sort((a,b)=>a.Kind.CompareTo(b.Kind));
        Check(game.Units.FindAll(u=>u.Enemy&&u.Kind==Role.Knight).Count>=3,"Need three knights before archers");
        game.Tick(6);
        Check(game.Units.Exists(u=>u.raider&&u.Kind==Role.Archer),"Skipped available archer");
    }

    public static void Main()
    {
        CheckSkewedRoster();
        Role[] specialties={Role.Knight,Role.Scout,Role.Archer,Role.Elite,Role.Mage};
        for(int level=0;level<specialties.Length;level++)
            CheckCampaign(level,specialties[level]);
    }

    static void CheckCampaign(int level,Role specialty)
    {
        Console.WriteLine($"Campaign level {level+1}");
        var allowed=new HashSet<Role>{Role.Knight,Role.Archer,specialty};
        for(int kingdom=1;kingdom<=KingdomCount;kingdom++)
        {
            var game=new Empire(level);
            for(int i=1;i<kingdom;i++)
            {
                game.Rival.HP=0;
                game.Tick(.1f);
            }
            Check(game.Freed==kingdom-1,"Failed to advance kingdom");
            if(kingdom==2)allowed.UnionWith(new[]{Role.Scout,Role.Healer});
            if(kingdom==3)allowed.UnionWith(new[]{Role.Elite,Role.Mage});
            var seen=new HashSet<Unit>();
            for(int wave=1;wave<=2;wave++)
            {
                game.Tick(wave==1?128:92);
                Check(!game.Lost&&!game.Won,$"K{kingdom} ended before wave {wave} at {game.Time}s ({game.Result})");
                var roles=new List<Role>();
                Unit healer=null,ally=null;
                foreach(var u in game.Units)
                {
                    if(!u.Enemy||u.Kind==Role.Worker||u.Kind==Role.Beast)continue;
                    Check(allowed.Contains(u.Kind),$"K{kingdom} locked enemy {u.Kind}");
                    if(!u.raider||!seen.Add(u))continue;
                    roles.Add(u.Kind);
                    if(u.Kind==Role.Healer)healer=u;
                    else ally=u;
                }
                Console.WriteLine($"K{kingdom} wave {wave}: {string.Join(", ",roles)}");
                Check(roles.Count==2+wave&&roles.Contains(Role.Knight)&&roles.Contains(Role.Archer),"Wrong wave size or core");
                Check(roles.FindAll(role=>role==Role.Healer).Count<=1,"Too many healers");
                if(wave==1)
                {
                    game=Reload(game);
                    Check(game.Freed==kingdom-1,"Lost campaign progress");
                    seen.Clear();
                    foreach(var u in game.Units)if(u.raider)seen.Add(u);
                    Check(seen.Count==3,"Lost raid state");
                    if(level!=0)Check(roles.Contains(specialty),"Missing regional specialist");
                    else if(kingdom>1)Check(roles.Contains(kingdom==2?Role.Scout:Role.Elite),"Missing first wave specialist");
                    // In a separate run, verify that raids can reach an undefended hall.
                    var undefended=Reload(game);
                    for(int seconds=0;seconds<400&&undefended.Capital.HP==game.Capital.HP;seconds+=5)
                        undefended.Tick(5);
                    Check(undefended.Capital.HP<game.Capital.HP,$"K{kingdom} raids never damaged the hall");

                    // Simulate defending the first raid after verifying its saved orders.
                    // On short routes it can destroy an unattended hall before wave two.
                    foreach(var raider in seen)raider.HP=0;
                }
                else if(kingdom==2)
                {
                    Check(healer!=null&&ally!=null,"Missing healer or ally");
                    Check(healer.Task==Job.Attack&&healer.Target==game.Capital,"Healer missing march order");
                    CheckHealing(game,healer,ally);
                }
                else if(kingdom==3)Check(roles.Contains(Role.Mage),"Missing second wave mage");
            }
        }
    }
}
