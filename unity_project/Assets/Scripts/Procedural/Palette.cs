using System.Collections.Generic;
using UnityEngine;

namespace IceCreamWorld.Procedural
{
    /// <summary>Brand pastel palette and the colour of every flavour, sauce and topping.</summary>
    public static class Palette
    {
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        public static readonly Color Strawberry = Hex("#FF6F91");
        public static readonly Color StrawberryDeep = Hex("#E8385F");
        public static readonly Color Cream = Hex("#FFF6E8");
        public static readonly Color Mint = Hex("#9FE6C8");
        public static readonly Color Sky = Hex("#8FD3FF");
        public static readonly Color Peach = Hex("#FFC7A1");
        public static readonly Color Lilac = Hex("#D7B5FF");
        public static readonly Color Lemon = Hex("#FFE37A");
        public static readonly Color Cocoa = Hex("#6B4031");
        public static readonly Color Waffle = Hex("#E9B26A");
        public static readonly Color WaffleDark = Hex("#C98A45");
        public static readonly Color White = Hex("#FFFFFF");
        public static readonly Color Leaf = Hex("#58C46B");
        public static readonly Color Wood = Hex("#D9A066");
        public static readonly Color Steel = Hex("#D6DEE8");
        public static readonly Color Glass = new(0.85f, 0.95f, 1f, 0.35f);
        public static readonly Color Ink = Hex("#3A2430");

        /// <summary>Ice cream / mixture colour per flavour id (matches Flutter item ids without prefix).</summary>
        public static readonly Dictionary<string, Color> Flavor = new()
        {
            { "strawberry", Hex("#FF9EB5") },
            { "vanilla", Hex("#FFF3D6") },
            { "chocolate", Hex("#8B5A44") },
            { "banana", Hex("#FFE9A0") },
            { "mint", Hex("#B5F0D6") },
            { "caramel", Hex("#E8B070") },
            { "orange", Hex("#FFB25E") },
            { "watermelon", Hex("#FF7A85") },
            { "mango", Hex("#FFC94D") },
            { "pistachio", Hex("#C3E39A") },
            { "lemon", Hex("#FFF18A") },
            { "blueberry", Hex("#A9A6FF") },
            { "milk", Hex("#FFFDF6") },
            { "cheesecake", Hex("#FFE3C8") },
        };

        public static readonly Dictionary<string, Color> Sauce = new()
        {
            { "chocolate", Hex("#5C3424") },
            { "strawberry", Hex("#E8385F") },
            { "caramel", Hex("#D98A2B") },
            { "blueberry", Hex("#6F5BD8") },
        };

        public static Color FlavorColor(string id) => Flavor.TryGetValue(id, out var c) ? c : Cream;
        public static Color SauceColor(string id) => Sauce.TryGetValue(id, out var c) ? c : Cocoa;

        public static readonly Color[] Rainbow =
        {
            Hex("#FF5C7A"), Hex("#FFB13B"), Hex("#FFE14D"), Hex("#6BD88A"), Hex("#5EC8FF"), Hex("#B07CFF"),
        };

        public static Color Shade(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);
        public static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);
    }
}
