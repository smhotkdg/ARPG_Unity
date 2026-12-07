// SVG path 'd'의 절대 좌표 명령 M·L·Q·Z만 Ctx2D 경로로 (web ui/cursors.ts의 커서 그림용)
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Art
{
    public static class SvgPath
    {
        public static void Trace(Ctx2D c, string d)
        {
            var tok = new List<string>(); var cur = "";
            foreach (var ch in d)
            {
                if (char.IsLetter(ch)) { if (cur != "") tok.Add(cur); tok.Add(ch.ToString()); cur = ""; }
                else if (ch == ' ' || ch == ',') { if (cur != "") tok.Add(cur); cur = ""; }
                else cur += ch;
            }
            if (cur != "") tok.Add(cur);
            c.BeginPath();
            int i = 0; string cmd = "M";
            double N() => double.Parse(tok[i++], CultureInfo.InvariantCulture);
            while (i < tok.Count)
            {
                if (char.IsLetter(tok[i][0])) cmd = tok[i++];
                switch (cmd)
                {
                    case "M": c.MoveTo(N(), N()); cmd = "L"; break;
                    case "L": c.LineTo(N(), N()); break;
                    case "Q": { double a = N(), b = N(), x = N(), y = N(); c.QuadraticCurveTo(a, b, x, y); break; }
                    case "Z": c.ClosePath(); break;
                    default: throw new FormatException("SVG 명령 " + cmd);
                }
            }
        }
    }
}
