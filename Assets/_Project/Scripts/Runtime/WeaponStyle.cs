// u0.17.0 무기 공격 과장 갈래: 휘두르기(마체테·벌목도·쇠지렛대) · 내려찍기(곡괭이·대형 벌목도) · 찌르기(작살 계열·착암기) · 총기
using Game.Core;

namespace Game.Runtime
{
    public static class WeaponStyle
    {
        public const string Swing = "swing", Slam = "slam", Thrust = "thrust", Gun = "gun";
        public static string Of(BaseItemDef b, string weaponType)
        {
            var t = b?.WeaponType ?? weaponType; var f = b?.Form;
            if (t == "firearm") return Gun;
            if (f == "rock_drill") return Thrust;
            if (f == "crowbar") return Swing;
            if (f == "great_cleaver" || t == "pickaxe") return Slam;
            if (t == "harpoon") return Thrust;
            return Swing;
        }
    }
}
