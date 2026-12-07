// 헤드리스 Sim 실행: 봇 한 판 (무기 × 층 × 시드) — web scripts/bot-combat.mjs 와 같은 지표
// 사용: dotnet simcheck.dll [weapon=kit] [depth=1] [seed=1] [limit=600]
using System;
using Game.Core;
using Game.Sim;

public static class SimCheckMain
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Db.DataDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../Assets/_Project/Data"));
        if (args.Length > 0 && args[0] == "preview") { Preview.MapPng(double.Parse(args[1]), double.Parse(args[2]), args[3]); return 0; }
        if (args.Length > 0 && args[0] == "smoke") return SimSmoke.Run();
        if (args.Length > 0 && args[0] == "zzfx") return ZzfxCheck.Run(args[1]);
        if (args.Length > 0 && args[0] == "bake") { System.Console.WriteLine($"baked {Game.Art.Bake.All(args[1])}"); return 0; }
        if (args.Length > 0 && args[0] == "atlas") { Preview.Atlas(args[1]); return 0; }
        var weapon = args.Length > 0 ? args[0] : "kit";
        var depth = args.Length > 1 ? double.Parse(args[1]) : 1;
        var seed = args.Length > 2 ? double.Parse(args[2]) : 1;
        var limit = args.Length > 3 ? double.Parse(args[3]) : 600;
        Console.WriteLine(BotRunner.Run(weapon, depth, seed, limit));
        return 0;
    }
}
