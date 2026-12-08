using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace HoaSon.UI
{
    // Loads hand-painted art from Resources/Art and caches sprites (with 9-slice borders where needed).
    public static class Art
    {
        // Khoá bộ nhớ đệm sprite = (đường dẫn, viền 9-slice). Dùng struct thay vì nối chuỗi path+"|"+border
        // để mỗi lần gọi Art.Get không sinh rác (Art.UI được gọi hàng trăm lần mỗi lần dựng màn).
        struct SpriteKey:System.IEquatable<SpriteKey>
        {
            readonly string path;readonly float border;
            public SpriteKey(string p,float b){path=p;border=b;}
            public bool Equals(SpriteKey o){return border==o.border&&path==o.path;}
            public override bool Equals(object o){return o is SpriteKey&&Equals((SpriteKey)o);}
            public override int GetHashCode(){return path.GetHashCode()*31+border.GetHashCode();}
        }
        static readonly Dictionary<SpriteKey,Sprite> sprites=new Dictionary<SpriteKey,Sprite>();
        static readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        static readonly HashSet<string> missing=new HashSet<string>();
        static readonly Dictionary<string,bool> hasCache=new Dictionary<string,bool>();   // Has(): có file hình hay không (không đổi khi đang chạy)

        public static Sprite Get(string path,float border=0)
        {
            var key=new SpriteKey(path,border);
            Sprite s;
            if(sprites.TryGetValue(key,out s))return s;
            // Hình pixel nằm ở Resources/ArtPixel. Resources/Art chỉ còn UI/vignette.png (lớp tối viền dùng chung, cần lọc mượt nên không để trong
            // ArtPixel); toàn bộ hình "Tranh vẽ" đã gỡ ngày 07/12/2026.
            Texture2D tex=Pix.On?Resources.Load<Texture2D>("ArtPixel/"+path):null;
            bool pixel=tex!=null;
            if(tex==null)tex=Resources.Load<Texture2D>("Art/"+path);
            if(tex==null)
            {
                if(missing.Add(path))Debug.LogWarning("Missing art: "+path);
                sprites[key]=null;
                return null;
            }
            tex.wrapMode=TextureWrapMode.Clamp;
            if(pixel)tex.filterMode=FilterMode.Point;
            Vector4 b=border>0?new Vector4(border,border,border,border):Vector4.zero;
            s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,b);
            s.name=path;
            if(pixel&&(path.StartsWith("Chars/")||path.StartsWith("Rim/")))lowRes.Add(s);
            sprites[key]=s;
            return s;
        }
        public static void ClearCache(){sprites.Clear();missing.Clear();lowRes.Clear();}
        // hình nhân vật pixel lưu ở cỡ ô (1 điểm ảnh = 12 px của hình gốc): nơi nào tính theo px hình gốc thì chia cho số này
        static readonly HashSet<Sprite> lowRes=new HashSet<Sprite>();
        public static float Unit(Sprite s){return s!=null&&lowRes.Contains(s)?12f:1f;}
        public static bool Has(string path)
        {
            bool ok;if(hasCache.TryGetValue(path,out ok))return ok;
            ok=Resources.Load<Texture2D>("ArtPixel/"+path)!=null||Resources.Load<Texture2D>("Art/"+path)!=null;
            hasCache[path]=ok;return ok;
        }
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
        // (08/12) Các tên màu dưới đây được các màn hình khác dùng từ đợt đổi giao diện 07/12; khi trả giao diện về bản cũ,
        // chúng được gán lại theo bảng màu cũ: chữ trên nền giấy dùng màu mực, ô danh sách dùng nền giấy, màu nhấn dùng đỏ son cũ.
        public static readonly Color TextOnDark=Hex(0x1C1A17),TextOnLight=Hex(0x1C1A17);
        public static readonly Color ThemeSon=Hex(0xA8322A),ThemeSonBright=Hex(0xE8584A);
        public static readonly Color ThemePanel=new Color(0.918f,0.859f,0.722f,0.9f);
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

    // ===================================================================================================
    // CHẾ ĐỘ PIXEL (10/11/2026). Mọi thứ của bản pixel nằm riêng để dễ sao lưu / gỡ bỏ:
    //   · hình:      Assets/Resources/ArtPixel/{Bg,Chars,Rim,Cards,UI}  (sinh bằng Tools/pixel/make_pixel_art.py)
    //   · hiệu ứng:  Assets/Resources/ArtPixel/FX/*.png + index.txt     (xuất từ pixelfx, MIT — Tools/pixel/export_fx.mjs)
    //   · hào quang: Assets/Resources/ArtPixel/FX/aura_*.png + aura.txt
    // 07/12/2026: đã gỡ chế độ "Tranh vẽ" (hình gốc trong Resources/Art) cùng nút trong Cài đặt → Đồ họa; game luôn chạy Pixel.
    // ===================================================================================================
    public static class Pix
    {
        public const float Cell=6;          // 1 ô pixel = 6 px màn hình (lưới 320×180)
        public static int Version;          // không còn đổi chế độ nên không tăng nữa; giữ lại vì nơi tự giữ sprite vẫn so số này
        public static bool On{get{return true;}}   // luôn Pixel (bỏ cả giá trị set_pixel cũ trong PlayerPrefs)
        public static float Snap(float v){return Mathf.Round(v/Cell)*Cell;}

        public class Sheet{public string name;public int w,h,n,cols,fps;public bool loop;public float px,py;public Sprite[] frames;}
        static Dictionary<string,Sheet> sheets;
        static void Load()
        {
            if(sheets!=null)return;
            sheets=new Dictionary<string,Sheet>();
            foreach(var file in new[]{"index","aura"})
            {
                var ta=Resources.Load<TextAsset>("ArtPixel/FX/"+file);if(ta==null)continue;
                foreach(var raw in ta.text.Split('\n'))
                {
                    var c=raw.TrimEnd('\r').Split('\t');if(c.Length<9)continue;
                    try
                    {
                        var inv=System.Globalization.CultureInfo.InvariantCulture;
                        sheets[c[0]]=new Sheet{name=c[0],w=int.Parse(c[1],inv),h=int.Parse(c[2],inv),n=int.Parse(c[3],inv),cols=int.Parse(c[4],inv),fps=Mathf.Max(1,int.Parse(c[5],inv)),loop=c[6]=="1",px=float.Parse(c[7],inv),py=float.Parse(c[8],inv)};
                    }
                    catch(System.Exception e){Debug.LogWarning("Pix: bỏ qua dòng lỗi trong "+file+".txt ("+c[0]+"): "+e.Message);}
                }
            }
        }
        public static bool Has(string name){Load();return sheets.ContainsKey(name);}
        public static Sheet Get(string name)
        {
            Load();Sheet s;if(!sheets.TryGetValue(name,out s))return null;
            if(s.frames!=null)return s.frames.Length>0?s:null;
            var tex=Resources.Load<Texture2D>("ArtPixel/FX/"+name);
            if(tex==null){s.frames=new Sprite[0];return null;}
            tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
            var list=new List<Sprite>();
            for(int i=0;i<s.n;i++)
            {
                int cx=(i%s.cols)*s.w,cy=tex.height-(i/s.cols+1)*s.h;
                if(cx+s.w>tex.width||cy<0)break;
                list.Add(Sprite.Create(tex,new Rect(cx,cy,s.w,s.h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect));
            }
            s.frames=list.ToArray();s.n=s.frames.Length;
            return s.n>0?s:null;
        }
        // Phát một hiệu ứng: `at` là điểm gốc của hiệu ứng trên màn 1920×1080 (đòn cận chiến: bàn chân người ra đòn;
        // va chạm: điểm trên sàn ngay dưới chỗ chạm). flip = quay mặt sang trái (đòn của địch). life>0: tự tắt sau ngần ấy giây.
        public static PixAnim Play(Transform layer,string name,Vector2 at,bool flip=false,float delay=0,float life=0,float scale=Cell)
        {
            if(!On||layer==null)return null;
            var s=Get(name);if(s==null)return null;
            float w=s.w*scale,h=s.h*scale;
            float left=Snap(at.x-(flip?s.w-s.px:s.px)*scale),top=Snap(at.y-s.py*scale);
            var img=K.Img(layer,s.frames[0],left,top,w,h);
            if(flip)img.rectTransform.localScale=new Vector3(-1,1,1);
            var a=img.gameObject.AddComponent<PixAnim>();a.sheet=s;a.img=img;a.delay=delay;a.life=life;
            if(delay>0)img.enabled=false;
            return a;
        }
        // Làm thô một hình sinh bằng code (đốm sáng, vòng, cánh hoa…) về lưới cw×ch ô, alpha chia `levels` mức.
        public static Texture2D Crunch(Texture2D src,int cw,int ch,int levels)
        {
            int W=src.width,H=src.height;var sp=src.GetPixels32();var dp=new Color32[cw*ch];
            for(int y=0;y<ch;y++)for(int x=0;x<cw;x++)
            {
                int x0=x*W/cw,x1=Mathf.Max(x0+1,(x+1)*W/cw),y0=y*H/ch,y1=Mathf.Max(y0+1,(y+1)*H/ch);
                float r=0,g=0,b=0,a=0;int n=0;
                for(int yy=y0;yy<y1;yy++)for(int xx=x0;xx<x1;xx++){var c=sp[yy*W+xx];float ca=c.a/255f;r+=c.r*ca;g+=c.g*ca;b+=c.b*ca;a+=ca;n++;}
                float al=a/Mathf.Max(1,n);float q=Mathf.Round(al*levels)/levels;
                dp[y*cw+x]=a>0?new Color32((byte)(r/a),(byte)(g/a),(byte)(b/a),(byte)Mathf.RoundToInt(q*255)):new Color32(0,0,0,0);
            }
            var tex=new Texture2D(cw,ch,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Point;
            tex.SetPixels32(dp);tex.Apply();
            return tex;
        }
    }
    // Chạy các khung hình của một sprite sheet trên một Image. Hiệu ứng một lần thì tự hủy khi hết; hiệu ứng lặp chạy tới khi hết `life` (0 = mãi mãi).
    public class PixAnim:MonoBehaviour
    {
        public Pix.Sheet sheet;public Image img;public float delay,life,speed=1;
        float t;int shown=-1;
        void Update()
        {
            if(sheet==null||img==null||sheet.frames==null||sheet.n==0)return;
            float dt=Time.unscaledDeltaTime*(sheet.loop&&life<=0?1:Tw.Speed)*speed;
            if(delay>0){delay-=dt;if(delay>0)return;img.enabled=true;}
            t+=dt;
            if(life>0&&t>=life){Destroy(gameObject);return;}
            int f=Mathf.FloorToInt(t*sheet.fps);
            if(f>=sheet.n){if(sheet.loop)f%=sheet.n;else{Destroy(gameObject);return;}}
            if(f!=shown){shown=f;img.sprite=sheet.frames[f];}
        }
    }
}
