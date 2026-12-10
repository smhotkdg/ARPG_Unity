// u0.18.0 상호작용 실험: 규칙 하나를 실제 오브젝트로 맞춰 일으킨다 (테스트 · 개발 콘솔 interact · 갤러리 실험실 · 조합 Demo).
// 결과는 실제 길(겹침 → 규칙)과 같다. 오브젝트를 놓은 뒤 겹침 검사를 한 번 돌린다.
using System;
using Game.Core;

namespace Game.Sim
{
    public partial class InteractEngine
    {
        /// <summary>규칙 id를 (x,y)에서 일으킨다. 일어났으면 true</summary>
        public bool Demo(string id, double x, double y)
        {
            var before = Stats.Rules.TryGetValue(id, out var c0) ? c0 : 0;
            var p = w.Player;
            var east = new Vec(1, 0);
            SkillObject Tor(double ox = 0) => SpawnTornado("tornado", x + ox, y, east, 40, 1.1, 0, 4, 0.5, 1);
            switch (id)
            {
                case "fire_tornado": Tor(); Touch(x, y, 0.3, 0, "fire"); break;
                case "storm_tornado": Tor(); Touch(x, y, 0.3, 0, "lightning"); break;
                case "blizzard": Tor(); Touch(x, y, 0.3, 0, "cold"); break;
                case "plague_cyclone": Tor(); SpawnSwarm("locust_swarm", x, y, 25, 4, 0, 0.9, 1); Step(); break;
                case "sand_storm": Tor(); Touch(x, y, 0.3, 0, "earth"); break;
                case "mega_tornado": Tor(-0.5); Tor(0.5); Step(); break;
                case "void_vortex": Tor(); SpawnVoid("void_orb", new Vec(x, y), new Vec(x, y), 8, 2, 3, 2.2, 130, 10, 10); Step(); break;
                case "supercell": SpawnCloud("thundercloud", 55, 4, 0.8, 4).X = x; Objects[Objects.Count - 1].Y = y; Tor(); Step(); break;
                case "conduction_field": SpawnPuddle("puddle_water", "rain_bolt", x, y, 1.6, 5); Touch(x, y, 0.3, 0, "lightning"); break;
                case "inferno_field": SpawnPuddle("puddle_oil", "oil_flask", x, y, 1.6, 5); Touch(x, y, 0.3, 0, "fire"); break;
                case "fuse_chain": SpawnExplosive("dynamite_line", x, y, 5, 1.2, 80); SpawnExplosive("dynamite_line", x + 1, y, 5, 1.2, 80); Touch(x, y, 0.3, 0, "fire"); break;
                case "black_ice": SpawnPuddle("puddle_water", "rain_bolt", x, y, 1.6, 5); Touch(x, y, 0.3, 0, "cold"); break;
                case "prism_split":
                    {
                        SpawnPrism("prism_totem", x, y, 4, 0.8, 30, 1.5);
                        var d = new Vec(x - p.X, y - p.Y); var l = Math.Max(1e-6, JsMath.Hypot(d.X, d.Y));
                        var b = SpawnBeam("sun_beam", new Vec(d.X / l, d.Y / l), 22, l + 1, 0.6, 0, 0.5, 0.15);
                        Step(); break;
                    }
                case "refraction":
                    {
                        SpawnMarker("ice", "frost_comet", x, y, 1, 4, "ice", "cold");
                        var d = new Vec(x - p.X, y - p.Y); var l = Math.Max(1e-6, JsMath.Hypot(d.X, d.Y));
                        SpawnBeam("sun_beam", new Vec(d.X / l, d.Y / l), 22, l + 1, 0.6, 0, 0.5, 0.15);
                        Step(); break;
                    }
                case "blood_whirl": Tor(); SpawnWave("blood_river", x - 0.2, y, east, 110, 1.2, 4, 5); Step(); break;
                case "burning_swarm": SpawnSwarm("locust_swarm", x, y, 25, 4, 0, 0.9, 1); Touch(x, y, 0.3, 0, "fire"); break;
                case "orbit_storm":
                    {
                        SpawnOrbs("orbit_orbs", 1, 45, 1.3, 4, 0);
                        var orb = Objects[Objects.Count - 1]; orb.X = x; orb.Y = y; orb.OrbitR = 0; orb.Host = null;
                        Tor(); Step(); break;
                    }
                case "meteor_blast": SpawnPuddle("puddle_oil", "oil_flask", x, y, 1.6, 5); SpawnMarker("meteor", "meteor_shower", x, y, 1, 0.5, "meteor", "fire"); Step(); break;
                case "tailwind":
                    {
                        SpawnGust(x, y, 3);
                        var pr = w.FirePlayerProjectile(new Vec(x - 0.4, y), east, 12, 6, (m, _) => { }, 0.35, 0, "bullet");
                        pr.X = x; pr.Y = y;
                        Step(); break;
                    }
                case "ten_plagues": Note("ten_plagues", x, y); return true;
                default: return false;
            }
            return (Stats.Rules.TryGetValue(id, out var c1) ? c1 : 0) > before;
        }

        /// <summary>겹침 검사만 한 번 (테스트·실험실)</summary>
        public void Step() { if (frameT != w.Time) { frameT = w.Time; framePairs = 0; frameTouches = 0; } if (!Disabled) Pairs(); }
    }
}
