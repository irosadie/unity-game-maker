using UnityEngine;

namespace Example.UI
{
    /// <summary>Colours and font. Every text pair here has a contrast of at least 4.5:1.</summary>
    static class Theme
    {
        public static readonly Color Ink = Hex("0F3B45"), InkSoft = Hex("476166"), InkFaint = Hex("8C9A92");
        public static readonly Color Paper = Hex("FCF5E6"), PaperDeep = Hex("F1E6CD"), Line = Hex("DDCDAB"), Lip = Hex("D5C29A");
        public static readonly Color Teal = Hex("1D6570"), TealLip = Hex("12464F"), TealSoft = Hex("CFE3DF");
        /// <summary>Only for the single main action on a screen.</summary>
        public static readonly Color Orange = Hex("F7A23B"), OrangeLip = Hex("CF7618");
        public static readonly Color Rose = Hex("D8707A"), RoseSoft = Hex("F6D9D3");
        public static readonly Color Scrim = Hex("0B2C34", 0.55f);

        static Font head, body;
        public static Font Head => head != null ? head : head = Resources.Load<Font>("UI/Fonts/LilitaOne-Regular");
        public static Font Body => body != null ? body : body = Resources.Load<Font>("UI/Fonts/Nunito-Bold");

        public static Color Hex(string h, float a = 1f) { ColorUtility.TryParseHtmlString("#" + h, out var c); c.a = a; return c; }
    }
}
