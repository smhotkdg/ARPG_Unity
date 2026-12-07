// 헤드리스 미리보기: 같은 시드의 맵을 웹과 같은 그림(코드 텍스처)·같은 그리는 순서(depthOf)로 PNG에 그린다.
// Unity 렌더 결과가 아니라 텍스처 이식·맵 구성 확인용 소프트웨어 렌더다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Art;
using Game.Core;
using Game.Sim;

public static class Preview
{
    public static void MapPng(double depth, double seed, string outPath, int viewW = 960, int viewH = 540)
    {
        var profile = Save.DefaultProfile();
        var run = Departure.Depart(profile, out _);
        GlobalRng.Instance.Reseed(seed);
        run.Depth = depth;
        var s = new GameSession(run, profile);
        var w = s.World; var map = w.Map;
        var bio = GameData.GetDepth(depth).Biome;
        var bi = w.BiomeIndex;
        Textures.EnsureBiome(bi, bio["floor"].ToObject<string[]>(), (string)bio["wall"], (string)bio["wallTop"], (string)bio["accent"]);
        // 카메라: 플레이어 중심, 웹 화면(1280×720 논리 / 줌 1.5 → 853×480)과 비슷하게 viewW×viewH
        var pc = Iso.TileToScreen(w.Player.X, w.Player.Y);
        double ox = pc.X - viewW / 2.0, oy = pc.Y - viewH / 2.0;
        var cv = new Canvas(viewW, viewH); cv.Clear(0x000000);
        var cache = new Dictionary<string, Canvas>();
        Canvas Tex(string k) { if (!cache.TryGetValue(k, out var c)) { c = Textures.Render(Textures.Get(k)); cache[k] = c; } return c; }
        void Draw(string key, double sx, double sy, double? pivY = null, float a = 1)
        {
            var d = Textures.Get(key); if (d == null) return; var c = Tex(key);
            int x = (int)Math.Round(sx - ox - d.W * d.PivotX), y = (int)Math.Round(sy - oy - d.H * (pivY ?? d.PivotY));
            if (x > viewW || y > viewH || x + d.W < 0 || y + d.H < 0) return;
            cv.Blit(c, x, y, a);
        }
        // 바닥 (depth -10000)
        for (int y = 0; y < map.Height; y++) for (int x = 0; x < map.Width; x++)
                if (w.ViewFloor(x, y)) { var p = Iso.TileToScreen(x, y); Draw($"floor_b{bi}_{(x * 7 + y * 13 + ((x * y) % 5)) % 4}", p.X, p.Y); }
        // 정렬되는 것들: 벽(0.4) · 장식(0.3) · 액터(1)
        var items = new List<(double depth, Action draw)>();
        bool Touches(int x, int y) { for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (map.IsFloor(x + dx, y + dy)) return true; return false; }
        foreach (var dc in w.Decorations) { var p = Iso.TileToScreen(dc.X, dc.Y); var id = dc.Id; items.Add((Iso.DepthOf(dc.X, dc.Y, 0.3), () => Draw($"decor_{id}", p.X, p.Y))); }
        for (int y = 0; y < map.Height; y++) for (int x = 0; x < map.Width; x++)
                if (w.ViewWall(x, y)) { var p = Iso.TileToScreen(x, y); items.Add((Iso.DepthOf(x, y, 0.4), () => Draw($"wall_b{bi}", p.X, p.Y))); }
        foreach (var m in w.Monsters)
        {
            var p = Iso.TileToScreen(m.X, m.Y); var key = Textures.Get(m.Def.Id) != null ? m.Def.Id : "mummy_laborer";
            if (m.Breakable != null) { Textures.EnsureBreakable(m.Def.Id, m.Def.Color ?? "#a08060"); key = $"brk_{m.Def.Id}"; }
            items.Add((Iso.DepthOf(m.X, m.Y, 1), () => { Draw("shadow", p.X, p.Y); Draw(key, p.X, p.Y); }));
        }
        { var p = Iso.TileToScreen(w.Player.X, w.Player.Y); items.Add((Iso.DepthOf(w.Player.X, w.Player.Y, 1), () => { Draw("shadow", p.X, p.Y); Draw("warrior", p.X, p.Y); })); }
        foreach (var it in items.OrderBy(i => i.depth)) it.draw();
        Png.Save(outPath, cv);
        Console.WriteLine($"preview {outPath} depth={depth} seed={seed} monsters={w.Monsters.Count} decor={w.Decorations.Count}");
    }

    public static void Atlas(string outPath)
    {
        foreach (var d in new[] { 0, 1, 2, 3 }) { var b = GameData.GetDepth(d + 1).Biome; Textures.EnsureBiome(d, b["floor"].ToObject<string[]>(), (string)b["wall"], (string)b["wallTop"], (string)b["accent"]); }
        var keys = Textures.Keys.ToList();
        int cols = 10, cell = 150; var rows = (keys.Count + cols - 1) / cols;
        var cv = new Canvas(cols * cell, rows * cell); cv.Clear(0x202020);
        for (int i = 0; i < keys.Count; i++)
        {
            var c = Textures.Render(Textures.Get(keys[i]));
            cv.Blit(c, (i % cols) * cell + Math.Max(0, (cell - c.W) / 2), (i / cols) * cell + Math.Max(0, (cell - c.H) / 2));
        }
        Png.Save(outPath, cv);
        Console.WriteLine($"atlas {keys.Count} textures → {outPath}");
    }
}

public static class ZzfxCheck
{
    /// <summary>웹 zzfxG 결과(tools/golden/zzfx-check.ts)와 비교: 길이·합·제곱합·표본 3개</summary>
    public static int Run(string webJson)
    {
        var web = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(webJson));
        var sounds = (Newtonsoft.Json.Linq.JObject)Db.Raw("sfx")["sounds"];
        int bad = 0, n = 0;
        foreach (var p in web.Properties())
        {
            var z = sounds[p.Name]["zzfx"].Select(x => (double)x).ToList();
            var b = Game.Art.Zzfx.Generate(z); n++;
            double sum = 0, sq = 0; foreach (var v in b) { sum += v; sq += (double)v * v; }
            var w = p.Value; var len = (int)w["n"];
            var sm = new[] { b.Length > 100 ? b[100] : 0, b.Length > 1000 ? b[1000] : 0, b.Length > 0 ? b[b.Length / 2] : 0 };
            var ok = len == b.Length && Math.Abs(sum - (double)w["sum"]) < 1e-2 && Math.Abs(sq - (double)w["sumsq"]) < 1e-2;
            for (int i = 0; i < 3; i++) ok &= Math.Abs(sm[i] - (double)w["s"][i]) < 1e-5;
            if (!ok) { bad++; Console.WriteLine($"DIFF {p.Name}: len {b.Length}/{len} sum {sum:0.0000}/{(double)w["sum"]:0.0000} sq {sq:0.0000}/{(double)w["sumsq"]:0.0000} s {string.Join(",", sm)} / {w["s"]}"); }
        }
        Console.WriteLine($"zzfx {n - bad}/{n} same");
        return bad;
    }
}
