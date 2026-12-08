using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HoaSon
{
    [Serializable] public class CardDef
    {
        public string id,name,group,description,keyword="",text="",textUp="",imprint="",rarity="common";
        public int damage,block,qi,breakPower,dodge;
        public string stance;
    }
    [Serializable] public class MoveDef
    {
        public string id,name,group,stance,link,effect,description;
        public string[] slots;
        public int damage,block,breakPower,beats,cost,reverse,hits=1;
        public float pierce;
        public bool ultimate;
    }
    [Serializable] public class ItemDef
    {
        public string id,name,description,tag,rarity="common",sect="",icon="",tint="";
        public int width,height,power,price;
        public bool Cursed{get{return rarity=="cursed";}}
        public int SellPrice{get{return Cursed?0:Math.Max(5,price*2/5);}}
    }
    [Serializable] public class IntentDef
    {
        public string name,kind;
        public int beats,damage,amount;
    }
    [Serializable] public class EnemyDef
    {
        public string id,name,art="",tint="";
        public int hp,posture,block,dodge;
        public bool elite,boss;
        public IntentDef[] intents;
    }
    [Serializable] public class ChapterDef
    {
        public string name,story,boss,elite;
        public int floors=10;
        public string[] easy,hard;
    }
    [Serializable] public class GameData
    {
        public CardDef[] cards;
        public MoveDef[] moves;
        public ItemDef[] items;
        public EnemyDef[] enemies;
        public ChapterDef[] chapters;
        [NonSerialized] public BalanceRules balance;
        public CardDef Card(string id)
        {
            return cards.First(x=>x.id==id);
        }
        public MoveDef Move(string id)
        {
            return moves.First(x=>x.id==id);
        }
        public ItemDef Item(string id)
        {
            return items.First(x=>x.id==id);
        }
        public EnemyDef Enemy(string id)
        {
            return enemies.First(x=>x.id==id);
        }
        public static GameData Load()
        {
            var d=JsonUtility.FromJson<GameData>(Resources.Load<TextAsset>("content").text);
            d.balance=BalanceRules.Load();
            ItemsV3.Register(d);
            if(Journey.BeatMode)BeatEngine.RegisterCards(d); // heavy 3–4 beat cards exist only in the 5-beat frame
            return d;
        }
    }
    [Serializable] public class Card
    {
        public string id;
        public bool upgraded;
        public bool sealed1; // Ấn Kim (Bút Khắc Ấn / Thất Bảo Khắc Đao): ×1.5 damage in the 5-beat frame
        public Card(string i)
        {
            id=i;
        }
    }
    [Serializable] public class Gear
    {
        public string id;
        public int x=-1,y=-1;
        public bool rotated;
        public Gear(string i,int a=-1,int b=-1)
        {
            id=i;
            x=a;
            y=b;
        }
    }
    [Serializable] public class Run
    {
        // Null means a pre-balance save: retain its original rules until New Run.
        public BalanceProfile balance;
        public int seed,rng,hp=80,maxHp=80,silver=55,pages=0,chapter=0,row=0,lane=1,expansion=0,wins=0;
        // layout 0 = pre-v2 save (7x3 map); v2 maps use 4 lanes and chapter-specific floor counts.
        public int layout,ascension,combats,elites;
        public List<string> seenEvents=new List<string>();
        public List<string> shopStock=new List<string>();
        // Map links between floor r and r+1: per neighbour pair p (lanes p,p+1) 0 = none, 1 = p→p+1, 2 = p+1→p. Straight links always exist.
        public List<int> diag=new List<int>();
        public bool active=true,escort;
        public string ultimate="ngu",pack="Cơ bản";
        public List<Card> deck=new List<Card>();
        public List<string> learned=new List<string>
        {
            "thanh","bach","tung"
        }
        ;
        public List<Gear> gear=new List<Gear>();
        public List<int> potions=new List<int>
        {
            1,1,1,1
        }
        ;
        public List<string> route=new List<string>();
        public List<int> path=new List<int>();
        public List<string> shopSold=new List<string>();
        // Hành trang v3 run state (5-beat frame)
        public int rerolls,v3water,v3knife,v3whet,bagLock=-1;
        public float v3yin,v3wine,v3streak,v3gourd,v3tower;
    }
    [Serializable] public class Enemy
    {
        public string id,intentName,kind;
        public int hp,maxHp,posture,maxPosture,block,dodge,flowers,countdown,damage,amount,intentIndex,reverse,phase=1,breaks,counterStages;
        public bool boss,elite,acted,delayed,opening,marked;
        public string adaptation="";
        public int adaptationCooldown,lastAdaptNamed,lastIntent=-1,repeats,flank,redirect;
        public bool extraOpening;
        public Enemy Copy() { return (Enemy)MemberwiseClone(); }
    }
    [Serializable] public class Combat
    {
        public int hp,qi=2,maxQi=5,yi,heart,reverse,block,dodge,poison,bleed,injury,seal,swap=1,cycle,actions,counter,guardReward,ward;
        public string stance="Tàng",buff="",lastMove="",lastGroup="";
        public bool pouchUsed,jadeUsed,hidden,tasselUsed,previousLong,firstNamed,silkUsed,qibookUsed;
        public int heals;
        // v3 card mechanics: pending effects carried between actions.
        public int advance,parry,hold,pendingQi,dodgeAll,breaths;
        public bool parryYi,recallUsed,eyeUsed,shatter,extendOpening;
        public List<Card> hand=new List<Card>(),draw=new List<Card>(),discard=new List<Card>(),chain=new List<Card>();
        public List<Enemy> enemies=new List<Enemy>();
        public List<string> history=new List<string>(),unique=new List<string>(),log=new List<string>();
        public int rng;
        public int namedActions;
        public int playerDamage;
        public Combat Copy()
        {
            var c=(Combat)MemberwiseClone();
            c.hand=CopyCards(hand); c.draw=CopyCards(draw); c.discard=CopyCards(discard); c.chain=CopyCards(chain);
            c.enemies=enemies.Select(e=>e.Copy()).ToList();
            c.history=new List<string>(history); c.unique=new List<string>(unique); c.log=new List<string>(log);
            return c;
        }
        static List<Card> CopyCards(List<Card> cards)
        {
            return cards.Select(x=>new Card(x.id){upgraded=x.upgraded,sealed1=x.sealed1}).ToList();
        }
    }
    /// <summary>
    /// BỘ NGẪU NHIÊN CỦA GAME (thuật toán xorshift32). Không dùng Random của hệ thống: mỗi lượt chơi giữ MỘT số "hạt giống" (run.rng),
    /// mỗi lần cần số ngẫu nhiên thì biến đổi hạt giống rồi lấy ra một số. Cùng hạt giống ban đầu → cùng chuỗi kết quả, nên
    /// bản đồ, bài rơi, đồ rơi đều tái hiện được (dùng để kiểm thử và để lưu/đọc game không bị "đổi vận").
    /// </summary>
    public static class Dice
    {
        /// <summary>
        /// Số nguyên ngẫu nhiên trong [0, max). <paramref name="seed"/> được truyền theo tham chiếu (ref) nên bị cập nhật ngay trong hàm:
        /// ba phép dịch bit + XOR (13, 17, 5) xáo trộn 32 bit của hạt giống; kết quả = hạt giống mới chia lấy dư cho max.
        /// </summary>
        public static int Next(ref int seed,int max)
        {
            uint n=(uint)seed;
            n^=n<<13;
            n^=n>>17;
            n^=n<<5;
            seed=(int)n;
            return (int)(n%(uint)max);
        }
    }
    public static class Inventory
    {
        // 5-beat frame: the backpack grows every chapter (5×4 → 8×6); Hư Không Kiếm Hạp freezes it.
        static Vector2Int BagV3(Run r){int ch=r.bagLock>=0?r.bagLock:r.chapter;return ItemsV3.Bag[Mathf.Clamp(ch,0,ItemsV3.Bag.Length-1)];}
        public static int W(Run r)
        {
            if(Journey.BeatMode)return BagV3(r).x;
            return r.expansion>=3?5:4;
        }
        public static int H(Run r)
        {
            if(Journey.BeatMode)return BagV3(r).y;
            return r.expansion>=2?5:4;
        }
        public static bool Locked(Run r,int x,int y)
        {
            if(Journey.BeatMode)return false;
            return r.expansion==0&&(x==0||x==3)&&(y==0||y==3);
        }
        public static Vector2Int Size(GameData d,Gear g)
        {
            var i=d.Item(g.id);
            return new Vector2Int(g.rotated?i.height:i.width,g.rotated?i.width:i.height);
        }
        /// <summary>
        /// Món đồ g có đặt VỪA vào balo với góc trên-trái ở ô (x, y), theo hướng xoay cho trước không? Ba điều kiện:
        /// (1) nằm trọn trong lưới, (2) không đè ô bị khoá, (3) không chồng lên món khác. Bỏ qua chính g (đang được kéo)
        /// và các món chưa đặt (x &lt; 0, đang nằm trong kho chờ xếp).
        /// </summary>
        public static bool Fits(GameData d,Run r,Gear g,int x,int y,bool rotated)
        {
            var probe=new Gear(g.id){rotated=rotated};   // bản thử: chỉ để lấy kích thước theo hướng xoay
            var size=Size(d,probe);
            if(x<0||y<0||x+size.x>W(r)||y+size.y>H(r))return false;
            for(int a=x;a<x+size.x;a++)
                for(int b=y;b<y+size.y;b++)
                {
                    if(Locked(r,a,b))return false;
                    foreach(var other in r.gear)
                    {
                        if(other==g||other.x<0)continue;
                        var otherSize=Size(d,other);
                        bool overlaps=a>=other.x&&a<other.x+otherSize.x&&b>=other.y&&b<other.y+otherSize.y;
                        if(overlaps)return false;
                    }
                }
            return true;
        }
        public static bool Equipped(Run r,string id)
        {
            return r.gear.Any(g=>g.id==id&&g.x>=0);
        }
        // A sword connector is the cell immediately before its hilt, rotated with the blade.
        public static bool Linked(GameData d,Run r,string id)
        {
            foreach(var sword in r.gear.Where(g=>g.x>=0&&d.Item(g.id).tag=="sword"))
            {
                int x=sword.x+(sword.rotated?-1:0),y=sword.y+(sword.rotated?0:-1);
                if(r.gear.Any(g=>g.id==id&&g.x==x&&g.y==y))return true;
            }
            return false;
        }
        public static int Weapon(GameData d,Run r)
        {
            int best=r.gear.Where(g=>g.x>=0&&d.Item(g.id).tag=="sword").Select(g=>d.Item(g.id).power+(Boosted(d,r,g)?2:0)).DefaultIfEmpty(0).Max();
            if(Equipped(r,"bloodpill"))best+=d.Item("bloodpill").power;
            return best;
        }
        public static IEnumerable<Vector2Int> Cells(GameData d,Gear g)
        {
            var s=Size(d,g);
            for(int a=0;a<s.x;a++)for(int b=0;b<s.y;b++)yield return new Vector2Int(g.x+a,g.y+b);
        }
        public static Gear At(GameData d,Run r,int x,int y)
        {
            return r.gear.FirstOrDefault(g=>g.x>=0&&Cells(d,g).Any(c=>c.x==x&&c.y==y));
        }
        // Jade rule: a jade empowers whichever item occupies the cell immediately to the right of each of its cells.
        public static bool Boosted(GameData d,Run r,Gear target)
        {
            if(target==null||target.x<0||d.Item(target.id).tag=="jade")return false;
            foreach(var j in r.gear.Where(g=>g.x>=0&&d.Item(g.id).tag=="jade"))
            {
                var s=Size(d,j);
                for(int b=0;b<s.y;b++)if(At(d,r,j.x+s.x,j.y+b)==target)return true;
            }
            return false;
        }
        public static bool Boosted(GameData d,Run r,string id)
        {
            return r.gear.Any(g=>g.id==id&&g.x>=0&&Boosted(d,r,g));
        }
        public static bool Touch(GameData d,Gear a,Gear b)
        {
            if(a==b||a.x<0||b.x<0)return false;
            var cb=Cells(d,b).ToList();
            return Cells(d,a).Any(p=>cb.Any(q=>Math.Abs(p.x-q.x)+Math.Abs(p.y-q.y)==1));
        }
        // Sect set: two equipped items of the same sect sharing an edge.
        public static bool SetActive(GameData d,Run r,string sect)
        {
            var list=r.gear.Where(g=>g.x>=0&&d.Item(g.id).sect==sect).ToList();
            for(int i=0;i<list.Count;i++)for(int j=i+1;j<list.Count;j++)if(Touch(d,list[i],list[j]))return true;
            return false;
        }
        public static int PotionCap(GameData d,Run r)
        {
            return 4+(Equipped(r,"pouch")?2:0);
        }
        public static int PotionCount(Run r){return r.potions.Sum();}
        public static bool AddPotion(GameData d,Run r,int i)
        {
            if(PotionCount(r)>=PotionCap(d,r))return false;
            r.potions[i]++;
            return true;
        }
        public static int Swords(GameData d,Run r){return r.gear.Count(g=>d.Item(g.id).tag=="sword");}
        /// <summary>
        /// TỰ XẾP một món đồ vào balo: thử mọi ô và cả hai hướng xoay, chấm điểm từng chỗ hợp lệ (<see cref="PlacementScore"/>) rồi chọn
        /// chỗ điểm cao nhất. Trả về false (món ở lại kho chờ) nếu hết chỗ, hoặc nếu đã mang một kiếm rồi (chỉ được mang một kiếm).
        /// </summary>
        public static bool AutoPlace(GameData d,Run r,Gear g)
        {
            var item=d.Item(g.id);
            if(item.tag=="sword"&&r.gear.Any(o=>o!=g&&o.x>=0&&d.Item(o.id).tag=="sword"))return false;
            int bestX=-1,bestY=-1,bestScore=int.MinValue;
            bool bestRotated=false;
            for(int rot=0;rot<2;rot++)
                for(int y=0;y<H(r);y++)
                    for(int x=0;x<W(r);x++)
                    {
                        if(!Fits(d,r,g,x,y,rot==1))continue;
                        int score=PlacementScore(d,r,item,x,y,rot);
                        if(score>bestScore){bestScore=score;bestX=x;bestY=y;bestRotated=rot==1;}
                    }
            if(bestX<0)return false;
            g.x=bestX;g.y=bestY;g.rotated=bestRotated;
            return true;
        }
        /// <summary>
        /// Điểm của một chỗ đặt. Mặc định ưu tiên ô gần góc trên-trái và không xoay. Thưởng thêm để các cặp đồ "ăn ý" nằm đúng chỗ:
        /// tua kiếm (tassel) +1000 nếu nằm ngay trước chuôi kiếm, ngọc (jade) +500 nếu ô bên phải có một món khác để cộng sức mạnh.
        /// </summary>
        static int PlacementScore(GameData d,Run r,ItemDef item,int x,int y,int rot)
        {
            int score=-(y*W(r)+x)-rot;
            if(item.tag=="tassel")
            {
                foreach(var sword in r.gear.Where(o=>o.x>=0&&d.Item(o.id).tag=="sword"))
                    if(x==sword.x+(sword.rotated?-1:0)&&y==sword.y+(sword.rotated?0:-1))score+=1000;
            }
            if(item.tag=="jade")
            {
                var right=At(d,r,x+1,y);
                if(right!=null&&d.Item(right.id).tag!="jade")score+=500;
            }
            return score;
        }
    }

    // ------------------------------------------------------------------ Ngôn ngữ (09/11)
    // The game is written in Vietnamese. English is applied where text is SHOWN (K.Txt, tooltips), never to data or
    // logic: game rules keep comparing Vietnamese names. Resources/Lang/en.txt holds "vi<TAB>en" lines for every
    // displayed fragment; a built string ("Dự kiến: gây 12 · nhận 7") is translated fragment by fragment,
    // longest fragment first, so numbers and names in between stay in place.
    public static class Loc
    {
        static int lang=-2;
        public static bool En
        {
            get
            {
                if(lang==-2){int v=-1;try{v=PlayerPrefs.GetInt("lang",-1);}catch{}
                    if(v<0){string sys="";try{sys=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;}catch{}v=sys=="vi"?0:1;}
                    lang=v;}
                return lang==1;
            }
            set{lang=value?1:0;try{PlayerPrefs.SetInt("lang",lang);}catch{}cache.Clear();}
        }
        static Dictionary<string,string> exact,lower;
        static List<string> order;      // keys, longest first
        static readonly Dictionary<string,string> cache=new Dictionary<string,string>();
        public static int Count{get{Load();return exact.Count;}}
        public static IEnumerable<string> Keys{get{Load();return exact.Keys;}}
        static void Load()
        {
            if(exact!=null)return;
            exact=new Dictionary<string,string>();lower=new Dictionary<string,string>();
            var ta=Resources.Load<TextAsset>("Lang/en");
            if(ta!=null)foreach(var raw in ta.text.Split('\n'))
            {
                var line=raw.TrimEnd('\r');int tab=line.IndexOf('\t');
                if(tab<=0)continue;
                exact[line.Substring(0,tab)]=line.Substring(tab+1);
            }
            // case-insensitive fallback prefers the normally-cased key ("Lượt"→"Turn" over "LƯỢT"→"TURN")
            foreach(var kv in exact.OrderBy(kv=>Upper(kv.Key)?1:0)){var lk=kv.Key.ToLowerInvariant();if(!lower.ContainsKey(lk))lower[lk]=kv.Value;}
            order=exact.Keys.OrderByDescending(k=>k.Length).ToList();
        }
        // English number agreement for fragments glued around a number: "1 cards" → "1 card", "2 Beat" → "2 Beats"
        static readonly System.Text.RegularExpressions.Regex one=new System.Text.RegularExpressions.Regex(@"(?<![\d.,])\b1 (card|hit|item|technique|Beat|fight|cell|run|boss|win|more pick|Silver)s?\b");
        static readonly System.Text.RegularExpressions.Regex many=new System.Text.RegularExpressions.Regex(@"(?<![\d.,])\b(0|[2-9]|\d{2,}) (card|hit|item|technique|Beat|fight|cell|run|win|Elite|pick)\b(?!s)");
        static string Plural(string s)
        {
            s=one.Replace(s,m=>"1 "+m.Groups[1].Value);
            s=many.Replace(s,m=>m.Groups[1].Value+" "+m.Groups[2].Value+"s");
            return s;
        }
        // strings that still look Vietnamese after translation; the QA capture writes them to QA/en-missing.txt
        public static readonly HashSet<string> Missing=new HashSet<string>();
        public static bool Record; public static readonly HashSet<string> Seen=new HashSet<string>(); // QA: every source→English pair shown, written to QA/en-all.txt
        static readonly System.Text.RegularExpressions.Regex viChar=new System.Text.RegularExpressions.Regex("[àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđĐÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂƠƯẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼẾỀỂỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪỬỮỰỲỴỶỸ]");
        static readonly System.Text.RegularExpressions.Regex viWord=new System.Text.RegularExpressions.Regex(@"\b(Mua|Balo|chia|cho|sau|trong|Xoay|Tinh|Nhanh|Kho|QUAY|Trang|Luyen|Thoat|Tiep|Choi|nhan|khi|hoac|va|cua|mot|cac|Nhap|Bam)\b");
        public static bool Leftover(string s){return !string.IsNullOrEmpty(s)&&(viChar.IsMatch(s)||viWord.IsMatch(s));}
        static bool Upper(string s){bool any=false;foreach(var c in s){if(char.IsLower(c))return false;if(char.IsUpper(c))any=true;}return any;}
        static bool Letter(char c){var u=char.GetUnicodeCategory(c);return char.IsLetter(c)||u==System.Globalization.UnicodeCategory.NonSpacingMark;}
        public static string T(string s)
        {
            if(string.IsNullOrEmpty(s)||!En)return s;
            string r;if(cache.TryGetValue(s,out r)){if(Record)Seen.Add(s+"\t"+r);return r;}
            Load();
            if(exact.Count==0)return s;
            if(!exact.TryGetValue(s,out r))
            {
                // longest fragment first; a matched fragment becomes a placeholder so shorter keys can't split it
                var w=new System.Text.StringBuilder(s);string lw=s.ToLowerInvariant();
                var parts=new List<string>();
                if(lw.Length==s.Length)foreach(var k in order)
                {
                    if(k.Length>w.Length)continue;
                    string lk=k.ToLowerInvariant();int at=0;
                    while((at=lw.IndexOf(lk,at,StringComparison.Ordinal))>=0)
                    {
                        int end=at+lk.Length;
                        bool okL=at==0||!Letter(w[at-1])||!Letter(k[0]),okR=end>=w.Length||!Letter(w[end])||!Letter(k[k.Length-1]);
                        if(okL&&okR)
                        {
                            string hit=w.ToString(at,lk.Length),en;
                            if(!exact.TryGetValue(hit,out en)){en=lower[lk];if(Upper(hit)&&hit.Length>1)en=en.ToUpperInvariant();}
                            char ph=(char)(0xE000+parts.Count);parts.Add(en);
                            w.Remove(at,lk.Length).Insert(at,ph);lw=lw.Substring(0,at)+ph+lw.Substring(end);
                            at++;
                        }
                        else at++;
                        if(parts.Count>6000)break;
                    }
                }
                var o=new System.Text.StringBuilder();
                foreach(var c in w.ToString()){int i=c-0xE000;o.Append(i>=0&&i<parts.Count?parts[i]:c.ToString());}
                r=Plural(o.ToString());
            }
            if(cache.Count>20000)cache.Clear();
            if(Leftover(r)&&Missing.Count<4000)Missing.Add(r);
            if(Record&&Seen.Count<20000)Seen.Add(s+"\t"+r);
            cache[s]=r;return r;
        }
    }
}
