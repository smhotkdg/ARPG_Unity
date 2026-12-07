// simcheck 안에서 SimTests 주요 내용을 NUnit 없이 확인 (헤드리스 테스트 DLL이 막혀 있을 때 — blocked.md #3)
using System;
using Game.Art;
using Game.Core;
using Game.Sim;
public static class SimSmoke
{
    public static int Run()
    {
        int bad = 0; void Check(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) bad++; }
        for (int d = 1; d <= 4; d++)
        {
            Items.ResetUid(); Actor.ResetIds();
            var profile = Save.DefaultProfile(); var run = Departure.Depart(profile, out _); GlobalRng.Instance.Reseed(d * 31); run.Depth = d;
            var s = new GameSession(run, profile);
            for (int i = 0; i < 120; i++) s.Update(1.0 / 60);
            Check(s.World.Monsters.Count > 0 && s.World.Time > 1.9, $"depth {d} session");
        }
        Items.ResetUid(); Actor.ResetIds(); var a = BotRunner.Run("kit", 1, 3, 60); Items.ResetUid(); Actor.ResetIds(); var b = BotRunner.Run("kit", 1, 3, 60);
        Check(a == b, "bot deterministic");
        Check(ColorUtil.Darken(0xffffff, 20) == 0xcccccc && ColorUtil.Lighten(0x808080, 10) == 0x999999, "HSV darken/lighten");
        var wall = Textures.Get("wall"); Check(wall.W == 64 && wall.H == 62, "wall size");
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "arpg-save-" + Guid.NewGuid().ToString("N"));
        var st = new FileSaveStore(dir); var p = Save.DefaultProfile(); p.Gold = 123; Save.SaveProfile(p, st); Save.SaveProfile(p, st);
        Check(Save.LoadProfile(st).Gold == 123 && System.IO.File.Exists(System.IO.Path.Combine(dir, "rune-arpg_save_v3.json.bak")), "file save + backup");
        System.IO.Directory.Delete(dir, true);
        Console.WriteLine(bad == 0 ? "sim smoke ok" : $"sim smoke {bad} FAIL");
        return bad;
    }
}
