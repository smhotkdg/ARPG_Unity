// 스킬 문양·색 (skills.json icon 키 → 글리프)
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public static class SkillArt
    {
        /// <summary>스킬 아이콘 글리프 (skills.json icon 키)</summary>
        public static readonly Dictionary<string, string> ICON_GLYPH = new Dictionary<string, string>
        {
            ["whirl"] = "❂", ["cleave"] = "⚔", ["sweep"] = "〰", ["smash"] = "⚒", ["quake"] = "≋", ["shock"] = "◈", ["thrust"] = "↣", ["bash"] = "⚒", ["shield"] = "⛨", ["rend"] = "✂",
            ["arrow"] = "➶", ["fist"] = "✊", ["leap"] = "⤒", ["charge"] = "⛨", ["hook"] = "⚓", ["tremor"] = "◎", ["execute"] = "☠", ["counter"] = "⛉", ["rush"] = "≫",
            ["rain"] = "☂", ["barrage"] = "⋙", ["boom"] = "✹", ["trap"] = "⊛", ["disengage"] = "↶", ["mark"] = "⌖", ["cry"] = "✶", ["taunt"] = "❗", ["banner"] = "⚑", ["axe"] = "⚚",
            ["rage"] = "♨", ["iron"] = "⛊", ["blood"] = "❦", ["berserk"] = "✺", ["haste"] = "➹", ["blade"] = "†", ["flow"] = "∞", ["eye"] = "◉",
            ["bloodreap"] = "☾", ["venomspear"] = "☣", ["ember"] = "♨", ["frostshot"] = "❄", ["flamecleave"] = "🜂", ["groundslam"] = "⛰", ["frenzy"] = "✹", ["icecrush"] = "❅", ["venomslash"] = "☠",
            ["sunstrike"] = "☀", ["brand"] = "⛧", ["sandwhirl"] = "🌀", ["incendiary"] = "✸", ["frostvolley"] = "❆", ["dart"] = "➵", ["ricochet"] = "↯", ["flare"] = "✦", ["charge2"] = "✴",
            ["sentry"] = "⛯", ["familiar"] = "❁", ["ironwill"] = "⛨", ["tonic"] = "⚗", ["emberexp"] = "🔥", ["venomexp"] = "☘", ["bloodexp"] = "❣", ["tide"] = "≈", ["reload"] = "↻", ["medic"] = "✚", ["trigger"] = "⚙", ["alchemy"] = "⚗",
        };
        public static string Glyph(string id) { var d = GameData.GetSkill(id); return d.Icon != null && ICON_GLYPH.TryGetValue(d.Icon, out var g) ? g : d.Name.Substring(0, 1); }
        /// <summary>u0.19.2 스킬 아이콘 그림 (Art/Cartoon/icons/skill_&lt;icon&gt;). 없으면 null → 문양 글자</summary>
        public static Sprite Icon(string id)
        {
            var d = GameData.GetSkill(id);
            return d?.Icon == null ? null : ArtLib.CartoonSprite("skill_" + d.Icon);
        }
        public static string ColorCss(string id) => GameData.GetSkill(id).Color ?? "#888888";
        /// <summary>웹 radial-gradient(색 → #1a1418) 대신: 색과 바탕을 섞은 단색</summary>
        public static Color Bg(string css) => Color.Lerp(Coords.Css(string.IsNullOrEmpty(css) ? "#ffffff" : css), new Color32(0x1a, 0x14, 0x18, 255), 0.45f);
        public static Color BgOf(string id) => Bg(ColorCss(id));
    }
}
