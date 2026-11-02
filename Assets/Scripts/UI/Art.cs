using System.Collections.Generic;
using UnityEngine;
namespace HoaSon.UI
{
    // Loads hand-painted art from Resources/Art and caches sprites (with 9-slice borders where needed).
    public static class Art
    {
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        static readonly HashSet<string> missing=new HashSet<string>();

        public static Sprite Get(string path,float border=0)
        {
            string key=path+"|"+border;
            Sprite s;
            if(sprites.TryGetValue(key,out s))return s;
            var tex=Resources.Load<Texture2D>("Art/"+path);
            if(tex==null)
            {
                if(missing.Add(path))Debug.LogWarning("Missing art: "+path);
                sprites[key]=null;
                return null;
            }
            tex.wrapMode=TextureWrapMode.Clamp;
            Vector4 b=border>0?new Vector4(border,border,border,border):Vector4.zero;
            s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,b);
            s.name=path;
            sprites[key]=s;
            return s;
        }
        public static bool Has(string path){return Resources.Load<Texture2D>("Art/"+path)!=null;}
        public static Sprite UI(string name,float border=0){return Get("UI/"+name,border);}

        public static Font Font(string name)
        {
            Font f;
            if(fonts.TryGetValue(name,out f)&&f!=null)return f;
            f=Resources.Load<Font>("Fonts/"+name);
            if(f==null)f=UnityEngine.Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},32);
            fonts[name]=f;
            return f;
        }
        public static Font Body{get{return Font("BeVietnamPro-Bold");}}
        public static Font Heavy{get{return Font("BeVietnamPro-ExtraBold");}}
        public static Font Light{get{return Font("BeVietnamPro-SemiBold");}}
        public static Font Title{get{return Font("AlegreyaSC-ExtraBold");}}

        // Palette shared by every screen.
        public static readonly Color Ink=Hex(0x1C1A17),Paper=Hex(0xEADBB8),PaperDark=Hex(0xCDBA92),Red=Hex(0xA8322A),Jade=Hex(0x3E7A5E),
            Indigo=Hex(0x2F4E7A),Gold=Hex(0xC8963E),Bright=Hex(0xF2C14E),Purple=Hex(0x6B4A8A),Blood=Hex(0x7A1F1F),Cream=Hex(0xF6F0E2),
            Muted=Hex(0x9C937D),Hp=Hex(0xC2443A),BlockBlue=Hex(0x5E8CC8),Green=Hex(0x8CC85A);
        public static Color Hex(int rgb,float a=1){return new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);}

        public static string GroupKey(string group)
        {
            switch(group){case "Bộ":return "bo";case "Thủ":return "thu";case "Khí":return "khi";default:return "kiem";}
        }
        public static Color GroupColor(string group)
        {
            switch(group){case "Bộ":return Jade;case "Thủ":return Indigo;case "Khí":return Gold;default:return Red;}
        }
        public static string IntentIcon(Enemy e)
        {
            if(e==null||e.hp<=0)return "intent_unknown";
            switch(e.kind)
            {
                case "attack":return "intent_attack";
                case "bleed":return "intent_bleed";
                case "poison":return "intent_poison";
                case "guard":return "intent_guard";
                case "evade":return "intent_evade";
                case "area":return "intent_area";
                case "counter":return "intent_counter";
                case "overload":return "intent_overload";
                case "final":return "intent_final";
                case "recover":return "intent_recover";
                default:return "intent_unknown";
            }
        }
        public static string EnemyArt(string id){return "Chars/enemy_"+id;}
        public static Color HexS(string hex,Color fallback)
        {
            int v;
            return !string.IsNullOrEmpty(hex)&&int.TryParse(hex,System.Globalization.NumberStyles.HexNumber,null,out v)?Hex(v):fallback;
        }
        // Enemies without their own portrait reuse a related figure, recoloured.
        public static Sprite Enemy(EnemyDef d)
        {
            return Get(EnemyArt(d.id))??(string.IsNullOrEmpty(d.art)?null:Get(EnemyArt(d.art)));
        }
        public static Color EnemyTint(EnemyDef d){return Get(EnemyArt(d.id))!=null?Color.white:HexS(d.tint,Color.white);}
        public static Sprite ItemIcon(ItemDef it){return Get("UI/item_"+it.id)??(string.IsNullOrEmpty(it.icon)?null:UI(it.icon));}
        public static Color ItemTint(ItemDef it){return Get("UI/item_"+it.id)!=null?Color.white:HexS(it.tint,Color.white);}
        public static Color RarityColor(string r)
        {
            if(r!=null&&r.Length==2&&r[0]=='t')return Hex(System.Convert.ToInt32(ItemsV3.TierHex[r[1]-'0'],16));
            switch(r){case "rare":return Hex(0x4F8FD0);case "legendary":return Hex(0xE8A93C);case "cursed":return Hex(0x9A4AC0);case "starter":return Hex(0x9A8A70);default:return Hex(0xB8A27A);}
        }
        public static string RarityName(string r)
        {
            if(r!=null&&r.Length==2&&r[0]=='t')return ItemsV3.TierName[r[1]-'0'];
            switch(r){case "rare":return "Hiếm";case "legendary":return "Truyền thuyết";case "cursed":return "Nguyền rủa";case "starter":return "Khởi đầu";default:return "Thường";}
        }
        public static string SectName(string s){switch(s){case "mai":return "Mai Hoa";case "tung":return "Tùng Phong";case "trieu":return "Triều Dương";default:return "";}}
        public static string SetBonus(string s)
        {
            switch(s){case "mai":return "Mở trận: mọi địch mang sẵn 1 Hoa Ấn.";case "tung":return "Mỗi chu kỳ mới: +3 Đỡ Đòn.";case "trieu":return "Mở trận: +2 Kiếm Ý.";default:return "";}
        }
        public static string ItemLine(ItemDef it)
        {
            if(ItemsV3.Is(it.id))return ItemsV3.Line(it);
            string sect=SectName(it.sect);
            return "<color=#"+ColorUtility.ToHtmlStringRGB(RarityColor(it.rarity))+">"+RarityName(it.rarity)+"</color>"+(sect!=""?" · "+sect:"")+" · "+it.width+"×"+it.height;
        }
    }
}
