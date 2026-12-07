// web view/icons.ts 이식: 아이템 아이콘을 코드로 그린다 (Ctx2D = Canvas2D 흉내).
// 글자(석판 문양·'?'·'✦')는 IconArt.Texts로 돌려주고 Runtime이 글꼴로 겹친다.
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Art
{
    public class IconArt { public Canvas Canvas; public List<Ctx2D.TextCmd> Texts; public string Key; }

    public static class Icons
    {
        public const int CELL = 34;
        static readonly Dictionary<string, IconArt> cache = new Dictionary<string, IconArt>();
        const double PI = Math.PI;

        static Gradient Metal(double x, double y, double w, double h)
            => Gradient.Linear(x, y, x + w, y).AddColorStop(0, "#6c7580").AddColorStop(0.5, "#dfe6ee").AddColorStop(1, "#7d8792");

        static void DrawEquip(Ctx2D c, string icon, double W, double H)
        {
            var cx = W / 2;
            switch (icon)
            {
                case "sword":
                    c.FillGradient = Metal(cx - 5, 0, 10, 0);
                    c.BeginPath(); c.MoveTo(cx, 6); c.LineTo(cx + 5, 14); c.LineTo(cx + 5, H - 30); c.LineTo(cx - 5, H - 30); c.LineTo(cx - 5, 14); c.Fill();
                    c.FillStyle = "#c9a227"; c.FillRect(cx - 12, H - 30, 24, 5);
                    c.FillStyle = "#5b3b1e"; c.FillRect(cx - 3, H - 25, 6, 16);
                    c.FillStyle = "#c9a227"; c.BeginPath(); c.Arc(cx, H - 7, 4, 0, PI * 2); c.Fill();
                    break;
                case "greatsword":
                    c.FillGradient = Metal(cx - 8, 0, 16, 0);
                    c.BeginPath(); c.MoveTo(cx, 4); c.LineTo(cx + 8, 16); c.LineTo(cx + 8, H - 34); c.LineTo(cx - 8, H - 34); c.LineTo(cx - 8, 16); c.Fill();
                    c.FillStyle = "rgba(255,255,255,.35)"; c.FillRect(cx - 1, 14, 2, H - 50);
                    c.FillStyle = "#c9a227"; c.FillRect(cx - 20, H - 34, 40, 6);
                    c.FillStyle = "#5b3b1e"; c.FillRect(cx - 3, H - 28, 6, 20);
                    c.FillStyle = "#c9a227"; c.BeginPath(); c.Arc(cx, H - 6, 4, 0, PI * 2); c.Fill();
                    break;
                case "spear":
                    c.FillStyle = "#6a4a2a"; c.FillRect(cx - 2.5, 26, 5, H - 30);
                    c.FillGradient = Metal(cx - 7, 0, 14, 0);
                    c.BeginPath(); c.MoveTo(cx, 3); c.LineTo(cx + 7, 22); c.LineTo(cx, 30); c.LineTo(cx - 7, 22); c.Fill();
                    c.FillStyle = "#c9a227"; c.FillRect(cx - 5, 29, 10, 3);
                    break;
                case "bow":
                    c.StrokeStyle = "#8a5a2a"; c.LineWidth = 5;
                    c.BeginPath(); c.MoveTo(cx - 4, 6); c.QuadraticCurveTo(cx + 16, H / 2, cx - 4, H - 6); c.Stroke();
                    c.StrokeStyle = "#e8e0c8"; c.LineWidth = 1.2;
                    c.BeginPath(); c.MoveTo(cx - 4, 6); c.LineTo(cx - 4, H - 6); c.Stroke();
                    c.FillStyle = "#c9a227"; c.FillRect(cx + 2, H / 2 - 6, 5, 12);
                    break;
                case "relic":
                    c.FillStyle = "#6a5a40"; c.BeginPath(); c.Ellipse(cx, H * 0.58, W * 0.32, H * 0.3, 0, 0, PI * 2); c.Fill();
                    c.FillStyle = "#8a7a58"; c.BeginPath(); c.Ellipse(cx - W * 0.06, H * 0.5, W * 0.18, H * 0.16, 0, 0, PI * 2); c.Fill();
                    c.FillStyle = "rgba(30,20,10,.6)"; c.Font = $"{Math.Round(H * 0.34)}px serif"; c.TextBaseline = "middle"; c.FillText("?", cx, H * 0.6);
                    c.StrokeStyle = "#c9a227"; c.LineWidth = 1; c.BeginPath(); c.Ellipse(cx, H * 0.58, W * 0.32, H * 0.3, 0, 0, PI * 2); c.Stroke();
                    break;
                case "scroll":
                    c.FillStyle = "#e8dcb0"; c.FillRect(W * 0.2, H * 0.2, W * 0.6, H * 0.6);
                    c.FillStyle = "#b89a60"; c.FillRect(W * 0.15, H * 0.16, W * 0.7, 4); c.FillRect(W * 0.15, H * 0.8, W * 0.7, 4);
                    c.FillStyle = "#6a4a2a"; for (int i = 0; i < 3; i++) c.FillRect(W * 0.28, H * (0.32 + i * 0.13), W * 0.44, 2);
                    c.FillStyle = "#9fd0ff"; c.BeginPath(); c.Arc(cx, H * 0.5, 3, 0, PI * 2); c.Fill();
                    break;
                case "chest1": case "chest2": case "chest3":
                    {
                        var col = icon == "chest3" ? "#7a3aa8" : icon == "chest2" ? "#3a6aa8" : "#6a4a2a";
                        c.FillStyle = col; c.FillRect(W * 0.1, H * 0.32, W * 0.8, H * 0.56);
                        c.FillStyle = "#2a1e12"; c.FillRect(W * 0.1, H * 0.48, W * 0.8, 4);
                        c.FillStyle = "#c9a227"; c.FillRect(W * 0.1, H * 0.3, W * 0.8, 4); c.FillRect(cx - 5, H * 0.44, 10, 12);
                        c.StrokeStyle = "#ffd860"; c.LineWidth = 1; c.StrokeRect(W * 0.1, H * 0.32, W * 0.8, H * 0.56);
                        c.FillStyle = "rgba(160,120,255,.6)"; c.Font = $"{Math.Round(H * 0.3)}px serif"; c.TextBaseline = "alphabetic"; c.FillText("✦", cx, H * 0.26);
                        break;
                    }
                case "axe":
                    c.FillStyle = "#6a4a2a"; c.FillRect(cx - 3, 10, 6, H - 14);
                    c.FillGradient = Metal(cx - 26, 0, 52, 0);
                    c.BeginPath(); c.MoveTo(cx + 2, 12); c.QuadraticCurveTo(cx + 30, 8, cx + 28, 44); c.QuadraticCurveTo(cx + 16, 34, cx + 2, 38); c.Fill();
                    c.BeginPath(); c.MoveTo(cx - 2, 16); c.QuadraticCurveTo(cx - 20, 18, cx - 18, 36); c.LineTo(cx - 2, 32); c.Fill();
                    break;
                case "mace":
                    c.FillStyle = "#5b3b1e"; c.FillRect(cx - 3, 30, 6, H - 36);
                    c.FillGradient = Metal(cx - 11, 0, 22, 0);
                    c.BeginPath(); c.Arc(cx, 22, 11, 0, PI * 2); c.Fill();
                    c.FillStyle = "#9aa4ae";
                    for (int i = 0; i < 6; i++) { var a = (i / 6.0) * PI * 2; c.FillRect(cx + Math.Cos(a) * 12 - 3, 22 + Math.Sin(a) * 12 - 3, 6, 6); }
                    c.FillStyle = "#c9a227"; c.FillRect(cx - 6, H - 10, 12, 4);
                    break;
                case "cap":
                    c.FillStyle = "#8a5a30"; c.BeginPath(); c.Ellipse(cx, H * 0.62, W * 0.38, H * 0.36, 0, PI, 0); c.Fill();
                    c.FillStyle = "#6a4220"; c.FillRect(cx - W * 0.42, H * 0.6, W * 0.84, 8);
                    break;
                case "helm": case "greathelm":
                    c.FillGradient = Metal(cx - W * 0.36, 0, W * 0.72, 0);
                    c.BeginPath(); c.Ellipse(cx, H * 0.55, W * 0.36, H * 0.4, 0, PI, 0); c.Fill();
                    c.FillRect(cx - W * 0.36, H * 0.55, W * 0.72, icon == "greathelm" ? H * 0.3 : H * 0.14);
                    c.FillStyle = "#1a1a1a";
                    if (icon == "greathelm") { c.FillRect(cx - W * 0.25, H * 0.55, W * 0.5, 4); c.FillRect(cx - 2, H * 0.55, 4, H * 0.2); }
                    else c.FillRect(cx - 3, H * 0.45, 6, H * 0.25);
                    break;
                case "robe": case "chain": case "plate":
                    {
                        var col = icon == "robe" ? "#7a6a4a" : icon == "chain" ? "#8a929c" : "#b8c2cc";
                        c.FillStyle = col;
                        c.BeginPath();
                        c.MoveTo(cx - W * 0.42, H * 0.12); c.LineTo(cx - W * 0.16, H * 0.06); c.LineTo(cx, H * 0.16); c.LineTo(cx + W * 0.16, H * 0.06);
                        c.LineTo(cx + W * 0.42, H * 0.12); c.LineTo(cx + W * 0.36, H * 0.4); c.LineTo(cx + W * 0.3, H * 0.4); c.LineTo(cx + W * 0.3, H * 0.92);
                        c.LineTo(cx - W * 0.3, H * 0.92); c.LineTo(cx - W * 0.3, H * 0.4); c.LineTo(cx - W * 0.36, H * 0.4); c.ClosePath(); c.Fill();
                        c.StrokeStyle = "rgba(0,0,0,.35)"; c.LineWidth = 1;
                        if (icon == "chain") for (var y = H * 0.2; y < H * 0.9; y += 5) { c.BeginPath(); c.MoveTo(cx - W * 0.28, y); c.LineTo(cx + W * 0.28, y); c.Stroke(); }
                        if (icon == "plate") { c.FillStyle = "rgba(255,255,255,.35)"; c.FillRect(cx - 2, H * 0.18, 4, H * 0.7); }
                        if (icon == "robe") { c.FillStyle = "#5a4a2a"; c.FillRect(cx - W * 0.3, H * 0.55, W * 0.6, 5); }
                        break;
                    }
                case "buckler": case "round":
                    c.FillStyle = icon == "buckler" ? "#8a929c" : "#7a4f2a";
                    c.BeginPath(); c.Arc(cx, H / 2, Math.Min(W, H) * 0.4, 0, PI * 2); c.Fill();
                    c.StrokeStyle = "#c9a227"; c.LineWidth = 3; c.Stroke();
                    c.FillStyle = "#c9a227"; c.BeginPath(); c.Arc(cx, H / 2, 5, 0, PI * 2); c.Fill();
                    break;
                case "tower":
                    c.FillStyle = "#5a6a8a";
                    c.BeginPath(); c.MoveTo(cx - W * 0.38, H * 0.08); c.LineTo(cx + W * 0.38, H * 0.08); c.LineTo(cx + W * 0.38, H * 0.7);
                    c.LineTo(cx, H * 0.94); c.LineTo(cx - W * 0.38, H * 0.7); c.ClosePath(); c.Fill();
                    c.StrokeStyle = "#c9c9c9"; c.LineWidth = 3; c.Stroke();
                    c.FillStyle = "#c9a227"; c.FillRect(cx - 3, H * 0.2, 6, H * 0.5); c.FillRect(cx - W * 0.2, H * 0.36, W * 0.4, 6);
                    break;
                case "machete": case "sabre":
                    c.FillGradient = Metal(cx - 6, 0, 12, 0);
                    if (icon == "sabre") { c.BeginPath(); c.MoveTo(cx - 3, H - 28); c.QuadraticCurveTo(cx + 10, H * 0.4, cx + 2, 6); c.LineTo(cx + 5, 8); c.QuadraticCurveTo(cx + 13, H * 0.4, cx + 3, H - 28); c.Fill(); }
                    else { c.BeginPath(); c.MoveTo(cx - 4, H - 28); c.LineTo(cx - 4, 14); c.QuadraticCurveTo(cx + 2, 4, cx + 7, 10); c.LineTo(cx + 5, H - 28); c.Fill(); }
                    c.FillStyle = "#4a2e18"; c.FillRect(cx - 4, H - 28, 9, 20);
                    c.FillStyle = "#c9a227"; c.FillRect(cx - 7, H - 29, 15, 3);
                    break;
                case "cleaver":
                    c.FillStyle = "#5b3b1e"; c.FillRect(cx - 3, H - 34, 6, 30);
                    c.FillGradient = Metal(cx - 14, 0, 28, 0);
                    c.BeginPath(); c.MoveTo(cx - 8, H - 34); c.LineTo(cx - 10, 10); c.QuadraticCurveTo(cx + 6, 2, cx + 14, 14); c.LineTo(cx + 8, H - 34); c.Fill();
                    c.FillStyle = "rgba(120,60,20,.35)"; c.FillRect(cx - 6, 30, 10, 18);
                    break;
                case "pickaxe":
                    c.FillStyle = "#6a4a2a"; c.FillRect(cx - 3, 18, 6, H - 22);
                    c.FillGradient = Metal(0, 0, W, 0);
                    c.BeginPath(); c.MoveTo(cx - W * 0.42, 26); c.QuadraticCurveTo(cx, 6, cx + W * 0.42, 26); c.LineTo(cx + W * 0.42, 30); c.QuadraticCurveTo(cx, 14, cx - W * 0.42, 30); c.Fill();
                    break;
                case "crowbar":
                    c.FillStyle = "#7a3a2a"; c.FillRect(cx - 3, 12, 6, H - 18);
                    c.StrokeStyle = "#7a3a2a"; c.LineWidth = 6; c.BeginPath(); c.Arc(cx + 6, 14, 8, PI, PI * 1.9); c.Stroke();
                    break;
                case "harpoon":
                    c.FillStyle = "#6a4a2a"; c.FillRect(cx - 2.5, 24, 5, H - 28);
                    c.FillGradient = Metal(cx - 8, 0, 16, 0);
                    c.BeginPath(); c.MoveTo(cx, 3); c.LineTo(cx + 5, 22); c.LineTo(cx + 9, 18); c.LineTo(cx + 3, 30); c.LineTo(cx - 3, 30); c.LineTo(cx - 9, 18); c.LineTo(cx - 5, 22); c.Fill();
                    c.StrokeStyle = "#c8b890"; c.LineWidth = 1.5; c.BeginPath(); c.MoveTo(cx + 3, 34); c.QuadraticCurveTo(cx + 12, H * 0.6, cx + 4, H - 8); c.Stroke();
                    break;
                case "revolver": case "rifle": case "shotgun":
                    {
                        var lng = icon != "revolver";
                        c.FillStyle = "#5a3a20"; c.BeginPath(); c.RoundRect(cx - 6, H - (lng ? 36 : 30), 12, lng ? 30 : 22, 4); c.Fill();
                        c.FillGradient = Metal(cx - 4, 0, 8, 0);
                        c.FillRect(cx - 3, lng ? 6 : H * 0.3, icon == "shotgun" ? 7 : 5, lng ? H - 40 : H * 0.42);
                        if (icon == "shotgun") c.FillRect(cx + 4, 6, 4, H - 40);
                        if (icon == "revolver") { c.FillStyle = "#6a6a70"; c.BeginPath(); c.Arc(cx, H * 0.62, 7, 0, PI * 2); c.Fill(); }
                        break;
                    }
                case "minercap":
                    c.FillStyle = "#6a5a3a"; c.BeginPath(); c.Ellipse(cx, H * 0.6, W * 0.36, H * 0.3, 0, PI, 0); c.Fill();
                    c.FillRect(cx - W * 0.42, H * 0.58, W * 0.84, 6);
                    c.FillStyle = "#ffd860"; c.BeginPath(); c.Arc(cx, H * 0.42, 5, 0, PI * 2); c.Fill();
                    break;
                case "pith": case "pith2":
                    c.FillStyle = icon == "pith2" ? "#f4ecd0" : "#e8dcb8";
                    c.BeginPath(); c.Ellipse(cx, H * 0.66, W * 0.46, H * 0.12, 0, 0, PI * 2); c.Fill();
                    c.BeginPath(); c.Ellipse(cx, H * 0.55, W * 0.3, H * 0.3, 0, PI, 0); c.Fill();
                    c.FillStyle = icon == "pith2" ? "#8a2a20" : "#9a845a"; c.FillRect(cx - W * 0.3, H * 0.5, W * 0.6, 4);
                    break;
                case "khaki": case "vest": case "duster":
                    {
                        var col = icon == "khaki" ? "#b09a68" : icon == "vest" ? "#7a5030" : "#8a7a5a";
                        c.FillStyle = col;
                        var bot = H * (icon == "duster" ? 0.95 : 0.85);
                        c.BeginPath(); c.MoveTo(cx - W * 0.3, H * 0.12); c.LineTo(cx + W * 0.3, H * 0.12); c.LineTo(cx + W * 0.42, bot); c.LineTo(cx - W * 0.42, bot); c.Fill();
                        c.FillStyle = "rgba(0,0,0,.25)"; c.FillRect(cx - 1, H * 0.14, 2, H * 0.7);
                        if (icon != "vest") { c.FillStyle = col; c.FillRect(cx - W * 0.48, H * 0.14, W * 0.14, H * 0.4); c.FillRect(cx + W * 0.34, H * 0.14, W * 0.14, H * 0.4); }
                        c.FillStyle = "#c9a227"; c.FillRect(cx - W * 0.2, H * 0.3, 5, 5);
                        break;
                    }
                case "plate_shield":
                    c.FillStyle = "#7a7e84"; c.BeginPath(); c.RoundRect(W * 0.14, H * 0.12, W * 0.72, H * 0.76, 6); c.Fill();
                    c.FillStyle = "#4a4e54";
                    foreach (var (x, y) in new[] { (0.22, 0.2), (0.72, 0.2), (0.22, 0.78), (0.72, 0.78) }) { c.BeginPath(); c.Arc(W * x, H * y, 3, 0, PI * 2); c.Fill(); }
                    break;
                case "lantern": case "lantern_small":
                    c.FillGradient = Gradient.Radial(cx, H * 0.55, 2, cx, H * 0.55, W * 0.5).AddColorStop(0, "rgba(255,220,120,.9)").AddColorStop(1, "rgba(255,160,40,0)");
                    c.FillRect(0, 0, W, H);
                    c.FillStyle = "#3a2a1a"; c.FillRect(cx - W * 0.22, H * 0.28, W * 0.44, 4); c.FillRect(cx - W * 0.22, H * 0.78, W * 0.44, 5);
                    c.StrokeStyle = "#3a2a1a"; c.LineWidth = 3; c.StrokeRect(cx - W * 0.2, H * 0.3, W * 0.4, H * 0.48);
                    c.BeginPath(); c.Arc(cx, H * 0.24, W * 0.12, PI, 0); c.Stroke();
                    c.FillStyle = "#ffcf60"; c.BeginPath(); c.Ellipse(cx, H * 0.55, 4, 9, 0, 0, PI * 2); c.Fill();
                    break;
                case "gloves": case "chaingloves": case "gauntlets": case "workgloves": case "brassgloves":
                    {
                        var col = icon == "gloves" ? "#8a5a30" : icon == "workgloves" ? "#b0a070" : icon == "brassgloves" ? "#b8963a" : icon == "chaingloves" ? "#8a929c" : "#b8c2cc";
                        c.FillStyle = col;
                        c.BeginPath(); c.RoundRect(cx - W * 0.28, H * 0.3, W * 0.5, H * 0.5, 6); c.Fill();
                        for (int i = 0; i < 4; i++) { c.BeginPath(); c.RoundRect(cx - W * 0.28 + i * W * 0.125, H * 0.1, W * 0.1, H * 0.28, 3); c.Fill(); }
                        c.BeginPath(); c.RoundRect(cx + W * 0.18, H * 0.36, W * 0.16, H * 0.14, 4); c.Fill();
                        c.FillStyle = "rgba(0,0,0,.25)"; c.FillRect(cx - W * 0.3, H * 0.74, W * 0.54, H * 0.12);
                        break;
                    }
                case "keffiyeh":
                    c.FillStyle = "#e8dcb8"; c.BeginPath(); c.Ellipse(cx, H * 0.45, W * 0.36, H * 0.3, 0, PI, 0); c.Fill();
                    c.FillRect(cx - W * 0.36, H * 0.45, W * 0.72, H * 0.12);
                    c.FillStyle = "#b04a3a"; for (int i = 0; i < 4; i++) c.FillRect(cx - W * 0.3 + i * W * 0.16, H * 0.3, W * 0.06, H * 0.27);
                    c.FillStyle = "#e8dcb8"; c.BeginPath(); c.MoveTo(cx + W * 0.2, H * 0.55); c.LineTo(cx + W * 0.36, H * 0.88); c.LineTo(cx + W * 0.08, H * 0.6); c.Fill();
                    c.FillStyle = "#2a1a10"; c.FillRect(cx - W * 0.36, H * 0.43, W * 0.72, 3);
                    break;
                case "pendant": case "charm": case "scarab_amulet": case "locket": case "idol":
                    {
                        c.StrokeStyle = "#c9a227"; c.LineWidth = 1.6; c.BeginPath(); c.Arc(cx, H * 0.18, W * 0.3, 0.15 * PI, 0.85 * PI); c.Stroke();
                        var col = icon == "pendant" ? "#dfe6ee" : icon == "charm" ? "#c04a3a" : icon == "scarab_amulet" ? "#3aa8a0" : icon == "locket" ? "#b8963a" : "#8a5ac0";
                        c.FillStyle = col; c.BeginPath();
                        if (icon == "idol") c.RoundRect(cx - 5, H * 0.45, 10, H * 0.42, 3);
                        else if (icon == "scarab_amulet") c.Ellipse(cx, H * 0.66, W * 0.2, H * 0.22, 0, 0, PI * 2);
                        else c.Arc(cx, H * 0.64, W * 0.2, 0, PI * 2);
                        c.Fill();
                        c.StrokeStyle = "rgba(0,0,0,.45)"; c.LineWidth = 1; c.Stroke();
                        c.FillStyle = "rgba(255,255,255,.55)"; c.BeginPath(); c.Arc(cx - 3, H * 0.58, 2, 0, PI * 2); c.Fill();
                        if (icon == "locket") { c.StrokeStyle = "#3a2a1a"; c.BeginPath(); c.MoveTo(cx, H * 0.52); c.LineTo(cx + 3, H * 0.68); c.Stroke(); }
                        break;
                    }
                case "signet": case "ring_brass": case "ring_bone": case "ring_gem": case "ring_gold":
                    {
                        var band = icon == "ring_bone" ? "#e8dcb8" : icon == "ring_brass" ? "#b8963a" : icon == "ring_gold" ? "#ffd860" : "#c9a227";
                        c.StrokeStyle = band; c.LineWidth = 4; c.BeginPath(); c.Arc(cx, H * 0.6, W * 0.26, 0, PI * 2); c.Stroke();
                        c.StrokeStyle = "rgba(0,0,0,.35)"; c.LineWidth = 1; c.BeginPath(); c.Arc(cx, H * 0.6, W * 0.2, 0, PI * 2); c.Stroke();
                        if (icon == "signet") { c.FillStyle = "#c9a227"; c.FillRect(cx - 6, H * 0.18, 12, 10); c.FillStyle = "#5a3a10"; c.FillRect(cx - 2, H * 0.21, 4, 4); }
                        if (icon == "ring_gem") { c.FillStyle = "#40c8c0"; c.BeginPath(); c.Arc(cx, H * 0.3, 5, 0, PI * 2); c.Fill(); }
                        break;
                    }
                case "belt_rope": case "belt": case "bandolier": case "belt_medic":
                    {
                        var col = icon == "belt_rope" ? "#b8a070" : icon == "belt_medic" ? "#d8d0c0" : "#6a4a2a";
                        c.FillStyle = col; c.FillRect(2, H * 0.36, W - 4, H * 0.3);
                        c.FillStyle = "#c9a227"; c.FillRect(cx - 6, H * 0.3, 12, H * 0.42); c.FillStyle = col; c.FillRect(cx - 3, H * 0.4, 6, H * 0.22);
                        if (icon == "bandolier") { c.FillStyle = "#b8963a"; for (int i = 0; i < 6; i++) c.FillRect(6 + i * (W - 12) / 6, H * 0.18, 4, H * 0.24); }
                        if (icon == "belt_medic") { c.FillStyle = "#c03030"; c.FillRect(W * 0.18, H * 0.42, 8, 3); c.FillRect(W * 0.18 + 2.5, H * 0.36, 3, 15); }
                        if (icon == "belt_rope") { c.StrokeStyle = "#8a6a40"; c.LineWidth = 1; for (double x = 6; x < W - 4; x += 6) { c.BeginPath(); c.MoveTo(x, H * 0.36); c.LineTo(x + 4, H * 0.66); c.Stroke(); } }
                        break;
                    }
                case "boots": case "boots_heavy": case "boots_tall": case "boots_wade": case "boots_climb":
                    {
                        var col = icon == "boots_wade" ? "#4a5a4a" : icon == "boots_tall" ? "#3a2416" : icon == "boots_climb" ? "#8a6a40" : icon == "boots_heavy" ? "#4a3a2a" : "#b08a5a";
                        var top = icon == "boots_tall" || icon == "boots_wade" ? H * 0.1 : H * 0.3;
                        foreach (var ox in new[] { -W * 0.22, W * 0.1 })
                        {
                            c.FillStyle = col; c.BeginPath(); c.RoundRect(cx + ox - 2, top, W * 0.18, H * 0.8 - top, 3); c.Fill();
                            c.BeginPath(); c.RoundRect(cx + ox - 2, H * 0.66, W * 0.3, H * 0.16, 4); c.Fill();
                            c.FillStyle = "#1e140c"; c.FillRect(cx + ox - 2, H * 0.8, W * 0.3, 3);
                            if (icon == "boots_heavy") { c.FillStyle = "#c0c8d0"; for (int i = 0; i < 3; i++) c.FillRect(cx + ox + i * 5, H * 0.83, 2, 2); }
                            if (icon == "boots_climb") { c.StrokeStyle = "#e8dcb8"; c.LineWidth = 1; for (var y = top + 4; y < H * 0.62; y += 5) { c.BeginPath(); c.MoveTo(cx + ox, y); c.LineTo(cx + ox + W * 0.14, y + 2); c.Stroke(); } }
                        }
                        break;
                    }
                default:
                    c.FillStyle = "#888"; c.FillRect(4, 4, W - 8, H - 8);
                    break;
            }
        }

        static readonly Dictionary<string, string[]> TABLET_STONE = new Dictionary<string, string[]>
        {
            ["lesser"] = new[] { "#c8a86a", "#7a5e34", "#4a2e10" }, ["middle"] = new[] { "#3aa8a0", "#14504c", "#e8fff8" }, ["greater"] = new[] { "#6a4a9a", "#1e1030", "#d8b0ff" },
        };
        static void DrawRune(Ctx2D c, string glyph, double W, double H, string tier)
        {
            if (tier == null || !TABLET_STONE.TryGetValue(tier, out var st)) st = TABLET_STONE["lesser"];
            c.FillGradient = Gradient.Radial(W * 0.4, H * 0.35, 2, W / 2, H / 2, W * 0.6).AddColorStop(0, st[0]).AddColorStop(1, st[1]);
            c.BeginPath(); c.RoundRect(3, 3, W - 6, H - 6, 8); c.Fill();
            c.StrokeStyle = "#7a6a50"; c.LineWidth = 1.5; c.Stroke();
            c.ShadowColor = tier == "greater" ? "#b070ff" : tier == "middle" ? "#60e0d0" : "#ff9a40"; c.ShadowBlur = 8;
            c.FillStyle = st[2];
            c.Font = $"bold {Math.Round(H * 0.62)}px serif"; c.TextBaseline = "middle";
            c.FillText(glyph, W / 2, H / 2 + 1);
            c.ShadowBlur = 0;
        }

        public static string IconKey(Item item)
        {
            if (item is RuneItem r) return $"rune:{r.RuneId}";
            if (item is ConsumableItem ci) return $"cons:{ci.Cid}:{ci.Tier ?? 0}:{(ci.Relic != null ? JsFmt.Num(ci.Relic.Size) : "0")}";
            return $"eq:{((EquipItem)item).BaseId}";
        }

        public static IconArt Of(Item item)
        {
            var key = IconKey(item);
            if (cache.TryGetValue(key, out var art)) return art;
            Canvas cv; Ctx2D c;
            if (item is RuneItem r)
            {
                cv = new Canvas(CELL, CELL); c = new Ctx2D(cv);
                var d = GameData.GetRune(r.RuneId);
                DrawRune(c, d.Glyph, CELL, CELL, d.Tier);
            }
            else if (item is ConsumableItem ci)
            {
                var d = Items.ConsumableDef(ci.Cid);
                var sz = ci.Relic != null ? (int)ci.Relic.Size : 0;
                cv = new Canvas((sz > 0 ? sz : d.W) * CELL, (sz > 0 ? sz : d.H) * CELL); c = new Ctx2D(cv);
                DrawEquip(c, ci.Cid == "sealed_chest" ? $"chest{ci.Tier ?? 1}" : d.Icon, cv.W, cv.H);
            }
            else
            {
                var b = GameData.GetBase(((EquipItem)item).BaseId);
                cv = new Canvas(b.W * CELL, b.H * CELL); c = new Ctx2D(cv);
                DrawEquip(c, b.Icon, cv.W, cv.H);
            }
            art = new IconArt { Canvas = cv, Texts = c.Texts, Key = key };
            cache[key] = art;
            return art;
        }
    }
}
