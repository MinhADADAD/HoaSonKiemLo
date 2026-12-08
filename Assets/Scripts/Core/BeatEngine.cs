using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HoaSon
{
    // ---------------------------------------------------------------------------------------------
    // Khung 5 Nhịp (design v3). One turn = a frame of 5 beats. The player lays cards on beats; each
    // enemy pins its hits to beats in advance (telegraphed). On "Xuất chiêu" the frame resolves beat
    // by beat:
    //  · a card resolves on its LAST beat; a multi-beat card is "charging" on the beats before it
    //  · enemy hit on a beat with a defence card → blocked/dodged; on an attack's firing beat → trade
    //    (both sides take full damage, combo is not broken); on an idle/charging/discard beat → full hit
    //  · Thế (posture): Phá Thế to 0 → Thất Thế: the enemy's next hit is cancelled, +30% damage taken
    //    for the rest of the turn
    //  · Kiếm pháp: learned moves whose card slots appear consecutively (no gap) trigger a bonus on the
    //    last card's beat
    // Qi refills every turn; the whole deck is reshuffled and 7 cards drawn every turn; the discard
    // slot costs 1 beat and draws a replacement.
    // ---------------------------------------------------------------------------------------------
    public class BeatCardStat
    {
        public int beats=1,dmg,hits=1,blk,bp,cost,qi,adv,parry,weaken;
        public bool aoe,dodge,pierce,strip,reveal,defend;
        public float bpMul=1,reflect,open;
        public string kind="atk"; // atk / def / dodge / move / qi / util
    }
    public class BeatSlot
    {
        public string kind="card"; // card / discard
        public Card card;          // null for discard
        public int start;          // 1-based first beat
        public int beats=1;
        public int End{get{return start+beats-1;}}
    }
    public class BeatHit
    {
        public int enemy,beat,damage,amount;
        public string kind,name; // attack/area/counter/bleed/poison/overload/guard/evade
        public bool Harms{get{return damage>0;}}
    }
    public class BeatEvent
    {
        public int beat,enemy=-1,amount;
        public string kind,text,id; // id: card / kiếm pháp id (for its animation) · kind: fire / move / hit / trade / block / dodge / break / guard / evade / cancel / kill / status
        // state right after this event, so the UI can drain HP bars beat by beat
        public int heroHp,heroBlock;
        public int[] foeHp,foePost,foeBlock;
    }
    /// <summary>
    /// ĐỘNG CƠ TRẬN ĐẤU KHUNG 5 NHỊP (không vẽ gì, chỉ tính toán). Một lượt đánh diễn ra như sau:
    ///   1. <see cref="Begin"/>/<c>NewTurn</c>: rút 7 lá, chọn độ dài khung (mặc định 5 Nhịp), kẻ địch "báo đòn" lên các Nhịp.
    ///   2. Người chơi xếp lá lên các Nhịp: <see cref="CanPlace"/> kiểm tra, <see cref="Place"/> đặt, <see cref="RemoveAt"/> gỡ.
    ///   3. <see cref="Preview"/> cho xem trước kết quả mà không đổi trạng thái thật.
    ///   4. <see cref="Execute"/> "Xuất Chiêu": chạy lần lượt từng Nhịp, lá bài ra đòn, kẻ địch đánh, tính sát thương/đỡ/né.
    /// Dữ liệu một trận nằm ở <c>s</c> (Combat); kế hoạch xếp bài ở <c>plan</c>; các đòn kẻ địch báo ở <c>hits</c>.
    /// </summary>
    public class BeatEngine
    {
        public const int BaseFrame=5,MaxFrame=9,HandSize=7,BaseQi=3;
        // frame length this turn (Thất Tinh Bộ Pháp Đồ / Thiên Cơ Đồng Hồ +, Vô Gian / Tâm Ma Kính −);
        // with Tiên Cơ Lệnh beat 1 is the hidden "Nhịp 0" that enemies can never hit
        public int Frame=BaseFrame;
        public bool HiddenBeat;
        public const float MoveK=1.2f,OpenX=1.3f,ChainK=.1f;
        // Kiếm Ý (D2, 03/11): earned by reading a damaging blow right (card dodge, full block, surviving a trade);
        // the next damaging kiếm pháp gets ×(1 + YiStep × Kiếm Ý) and spends it all
        public const int YiMax=5;public const float YiStep=.15f; // kiếm pháp: finisher = 1.2× move damage; every card in the chain +10% per card of the move
        public readonly GameData data;
        public readonly Run run;
        public readonly Combat s;
        public readonly List<BeatSlot> plan=new List<BeatSlot>();
        /// <summary>Chỉ các ô kế hoạch có LÁ BÀI (bỏ các ô "bỏ bài"). Trước đây câu lệnh này lặp lại ở 6 nơi.</summary>
        IEnumerable<BeatSlot> CardSlots(){return plan.Where(p=>p.card!=null);}
        public readonly List<BeatHit> hits=new List<BeatHit>();
        public List<BeatEvent> lastEvents=new List<BeatEvent>();
        public int turn,maxQi=BaseQi,Revision;
        public bool revealed,eyeUsed;
        public int[] cancel=new int[0];

        public BeatEngine(GameData d,Run r,Combat c){data=d;run=r;s=c;}
        // Học Kiếm (07/11): a scripted fight sets these before Begin(). Given a turn number they return the hand ids /
        // the enemy blows for that turn, or null to fall back to the normal shuffle / intent roll.
        public Func<int,string[]> ScriptHand;
        public Func<int,List<BeatHit>> ScriptHits;

        // --------------------------------------------------------------------------- card table
        // Heavy cards that only exist in the 5-beat frame (registered into GameData at load)
        public static bool BeatOnly(string id){return id=="phavan3"||id=="hoangtao3"||id=="kiemtam4";}
        public static void RegisterCards(GameData d)
        {
            if(d.cards.Any(c=>c.id=="phavan3"))return;
            var list=d.cards.ToList();
            list.Add(new CardDef{id="phavan3",name="Phá Vân Trảm",group="Kiếm",keyword="Trọng kích",stance="Áp",rarity="rare",damage=20,breakPower=10,text="3 Nhịp: gây 20.",description="Chém dồn lực ba nhịp."});
            list.Add(new CardDef{id="hoangtao3",name="Hoành Tảo Thiên Quân",group="Kiếm",keyword="Diện rộng",stance="Áp",rarity="rare",damage=13,breakPower=6,text="3 Nhịp: gây 13 lên mọi địch.",description="Quét ngang cả trận địa."});
            list.Add(new CardDef{id="kiemtam4",name="Kiếm Tâm Nhất Kích",group="Kiếm",keyword="Tuyệt kích",stance="Áp",rarity="rare",damage=34,breakPower=14,text="4 Nhịp: gây 34, xuyên Đỡ.",description="Dồn trọn kiếm tâm vào một nhát."});
            d.cards=list.ToArray();
        }
        /// <summary>
        /// BẢNG CHỈ SỐ của từng lá bài ở khung 5 Nhịp (sát thương dmg, phá thế bp, đỡ blk, số Nhịp chiếm beats, tốn Nội Lực cost...).
        /// Mỗi dòng <c>case</c> là một lá: đọc như một bảng dữ liệu. Sau bảng, nếu <paramref name="up"/> (đã nâng cấp) thì cộng thêm:
        /// sát thương +⅓ (tối thiểu +2), đỡ +3, phản +2... Lá không có số nào để tăng thì có quy tắc riêng ở cuối hàm.
        /// </summary>
        public static BeatCardStat Stat(string id,bool up)
        {
            var t=new BeatCardStat();
            switch(id)
            {
                case "truc":t.dmg=5;t.bp=3;t.pierce=true;break;
                case "diem":t.dmg=3;t.bp=3;t.weaken=3;break;
                case "hoi":t.dmg=3;t.blk=3;t.bp=2;break;
                case "thuong":t.dmg=4;t.bp=7;t.strip=true;break;
                case "hoanh":t.beats=2;t.dmg=8;t.bp=4;t.aoe=true;break;
                case "ha":t.beats=2;t.dmg=11;t.bp=7;break;
                case "lientram":t.dmg=2;t.hits=3;t.bp=1;break;
                case "maidiem":t.dmg=3;t.hits=2;t.bp=2;break;
                case "kiemkhi":t.dmg=9;t.bp=4;t.cost=1;t.pierce=true;break;
                case "pha":t.beats=2;t.dmg=9;t.bp=14;break;
                case "tan":t.kind="move";t.adv=3;break;
                case "bo":t.kind="def";t.blk=3;t.bpMul=1.5f;break;
                case "thoai":t.kind="dodge";t.dodge=true;break;
                case "phi":t.kind="dodge";t.dodge=true;break;
                case "thietban":t.kind="dodge";t.dodge=true;t.dmg=3;break;
                case "gat":t.kind="def";t.blk=7;t.parry=3;break;
                case "ta":t.kind="def";t.blk=6;t.parry=6;break;
                case "tru":t.kind="def";t.beats=2;t.blk=12;break;
                case "tulang":t.kind="def";t.blk=0;t.reflect=.5f;break;
                case "tinh":t.kind="def";t.blk=2;break;
                case "dieu":t.kind="qi";t.qi=2;break;
                case "tu":t.kind="qi";t.qi=2;break;
                case "tamnhan":t.kind="util";t.reveal=true;t.open=OpenX;break;
                case "phavan3":t.beats=3;t.dmg=20;t.bp=10;t.cost=1;break;
                case "hoangtao3":t.beats=3;t.dmg=13;t.bp=6;t.aoe=true;t.cost=1;break;
                case "kiemtam4":t.beats=4;t.dmg=34;t.bp=14;t.cost=2;t.pierce=true;break;
                default:t.dmg=4;t.bp=2;break;
            }
            if(t.kind=="dodge"||t.kind=="def")t.defend=true;
            // 09/11: mọi lá vàng (nhóm Khí) đều tốn đúng 1 Nội Lực và chiếm 1 Nhịp → lá không ghi số ở góc; Điều Tức/Tụ Khí tốn 1 cộng 2 (lời 1)
            if(GoldCard(id))t.cost=1;
            if(up)
            {
                if(t.dmg>0)t.dmg+=t.hits>1?1:Math.Max(2,t.dmg/3);
                if(t.blk>0)t.blk+=3;
                if(t.parry>0)t.parry+=2;
                if(t.adv>0)t.adv+=2;
                if(t.qi>0)t.qi+=1;
                if(t.bp>0)t.bp+=2;
                // fix: these cards had no number the generic rules above could raise, so upgrading them did nothing
                if(t.reflect>0)t.reflect=.75f;          // Tứ Lạng Bạt Thiên Cân: dội 75%
                if(t.bpMul>1)t.bpMul=1.75f;             // Hoành Bộ: đòn kế +75% Phá Thế
                if(t.weaken>0)t.weaken+=1;              // Điểm Kiếm: đòn địch kế −4
                if(id=="thoai")t.blk=4;                 // Thoái Bộ: thêm đỡ 4 trước đòn diện rộng
                if(id=="phi")t.adv=3;                   // Phi Bộ: đòn tấn công kế +3
                if(t.reveal)t.open=1.5f;                // Tâm Nhãn: lộ sơ hở +50% thay vì +30%
            }
            return t;
        }
        /// <summary>Chỉ số của một lá cụ thể trong bộ bài: bảng gốc <see cref="Stat(string,bool)"/> cộng hiệu ứng của Ấn Kim (+50% sát thương) và Thời Sa Lậu (bớt 1 Nhịp).</summary>
        public BeatCardStat Stat(Card c)
        {
            var t=Stat(c.id,c.upgraded);
            if(c.sealed1&&t.dmg>0)t.dmg=Mathf.RoundToInt(t.dmg*1.5f);       // Ấn Kim
            if(t.beats>=2&&ItemsV3.Count(act,39)>0)t.beats=Math.Max(1,t.beats-1); // Thời Sa Lậu
            return t;
        }
        public static bool GoldCard(string id){return id=="dieu"||id=="tu"||id=="tinh"||id=="tamnhan"||id=="kiemkhi";}
        public static string Text(string id,bool up)
        {
            var t=Stat(id,up);var parts=new List<string>();
            switch(t.kind)
            {
                case "atk":
                    parts.Add("Gây <color=#A8322A>"+t.dmg+"</color>"+(t.hits>1?" × "+t.hits:"")+(t.aoe?" lên MỌI địch":"")+(t.pierce?", xuyên Đỡ":"")+(t.strip?", xóa Đỡ/Né":""));
                    if(id=="ha")parts.Add("gấp đôi khi địch Thất Thế");
                    if(t.blk>0)parts.Add("+"+t.blk+" Hộ Thể");
                    if(t.weaken>0)parts.Add("đòn địch kế −"+t.weaken);
                    break;
                case "def":
                    if(t.blk>0)parts.Add((t.beats>1?"Mỗi nhịp chiếm: đỡ ":"Nhịp này: đỡ ")+"<color=#2F4E7A>"+t.blk+"</color>");
                    if(t.parry>0)parts.Add("đỡ được thì phản "+t.parry);
                    if(t.reflect>0)parts.Add("Nhịp này: dội "+Mathf.RoundToInt(t.reflect*100)+"% đòn về địch");
                    if(t.bpMul>1)parts.Add("đòn kế +"+Mathf.RoundToInt((t.bpMul-1)*100)+"% Phá Thế");
                    break;
                case "dodge":parts.Add("Nhịp này: né đòn trực diện");if(t.blk>0)parts.Add("đòn diện rộng: đỡ <color=#2F4E7A>"+t.blk+"</color>");if(t.adv>0)parts.Add("đòn tấn công kế +"+t.adv);if(t.dmg>0)parts.Add("gây "+t.dmg);break;
                case "move":parts.Add("Đòn tấn công kế +"+t.adv);break;
                case "qi":parts.Add("+"+t.qi+" Nội Lực lượt này");break;
                case "util":parts.Add("Mục tiêu lộ sơ hở: +"+Mathf.RoundToInt((t.open-1)*100)+"% sát thương nhận (1 lần/trận, dùng xong rời bộ bài đến hết trận)");break;
            }
            if(t.cost>0)parts.Add("tốn "+t.cost+" Nội Lực");
            if(t.bp>0)parts.Add("<color=#8A5A10>"+t.bp+"</color> Phá Thế");
            string head=t.beats>1?(t.kind=="def"?t.beats+" Nhịp, đỡ ở mọi nhịp chiếm. ":t.beats+" Nhịp, ra đòn ở nhịp cuối. "):"";
            return head+string.Join(" · ",parts)+".";
        }
        // How many more cards (after this one) complete a learned move if this card is appended to the plan tail; -1 = none.
        public int StepsAfter(Card c)
        {
            var tail=CardSlots().Select(p=>p.card.id).ToList();tail.Add(c.id);
            int best=-1;
            foreach(var id in KnownMoves())
            {
                var m=data.moves.FirstOrDefault(x=>x.id==id);if(m==null||m.slots.Length>Frame)continue;
                for(int k=Math.Min(tail.Count,m.slots.Length);k>=1;k--)
                {
                    bool ok=true;
                    for(int j=0;j<k&&ok;j++)if(!m.slots[j].Split('|').Contains(tail[tail.Count-k+j]))ok=false;
                    if(ok){int left=m.slots.Length-k;if(best<0||left<best)best=left;break;}
                }
            }
            return best;
        }

        // --------------------------------------------------------------------------- setup
        public static string Tier(Enemy e,GameData d,Run r)
        {
            if(e.boss)return r.chapter>=d.chapters.Length-1?"final":"boss";
            return e.elite?"elite":"normal";
        }
        public static readonly Dictionary<string,float> HpMul=new Dictionary<string,float>{{"normal",2.3f},{"elite",2.4f},{"boss",1.75f},{"final",1.6f}};
        public static readonly Dictionary<string,int> HitsPerTurn=new Dictionary<string,int>{{"normal",1},{"elite",2},{"boss",3},{"final",4}};
        public const float DmgMul=.85f;
        public static float ChapterGrowth=1.5f;
        public static float EliteChapterHp(Run r){return 1+.09f*(r==null?0:r.chapter);} // phần +9%/chương trong Ascension.HpScale
        // Bước 1 (04/11): dạng 2 của boss chương 3 hồi 40% (bức tường ch.2 → ch.3), từ chương 4 giữ 60%
        public static float PhaseTwoHeal(Run r){return r!=null&&r.chapter==2?.4f:.6f;}

        /// <summary>Bắt đầu trận: tăng máu kẻ địch theo cấp (thường/tinh anh/thủ lĩnh) và chương, cộng Hộ Thể khởi đầu từ đồ, rồi mở lượt 1.</summary>
        public void Begin()
        {
            foreach(var e in s.enemies)
            {
                string tier=Tier(e,data,run);
                // item scaling is multiplicative, so enemy HP grows per chapter too (provisional, from the balance sim)
                // Bước 1 (04/11): tinh anh hệ số 2,4 và KHÔNG nhận +9%/chương (CombatEngine đã nhân sẵn qua Ascension.HpScale, chia ra ở đây
                // để chế độ đánh cũ giữ nguyên). Mục tiêu: tinh anh chắc hơn quái thường nhưng luôn dưới boss dạng 1.
                float eliteFix=tier=="elite"?1f/EliteChapterHp(run):1f;
                e.maxHp=e.hp=Mathf.RoundToInt(e.hp*eliteFix*HpMul[tier]*Mathf.Pow(ChapterGrowth,run.chapter));
                e.block=0;e.dodge=0;
            }
            cancel=new int[s.enemies.Count];
            int start=0;
            if(Inventory.Equipped(run,"mirror"))start+=Inventory.Boosted(data,run,"mirror")?9:6;
            if(Inventory.Equipped(run,"bracer"))start+=Inventory.Boosted(data,run,"bracer")?7:4;
            s.log.Clear();
            Log("Khung 5 Nhịp: đặt lá lên các Nhịp, đọc mốc đòn của địch, rồi Xuất Chiêu.");
            NewTurn();
            s.block=start;
        }
        public void Log(string t){s.log.Add(t);if(s.log.Count>120)s.log.RemoveAt(0);}

        /// <summary>
        /// Mở một lượt mới: xoá kế hoạch cũ, hồi Nội Lực, thu toàn bộ bài về rồi xáo (mỗi lượt xáo lại cả bộ) và rút 7 lá,
        /// tính độ dài khung (5 Nhịp ± đồ, trong khoảng 3–8), rồi cho kẻ địch báo đòn (<c>RollIntents</c>).
        /// </summary>
        void NewTurn()
        {
            turn++;Revision++;
            plan.Clear();
            s.block=0;s.dodge=0;
            maxQi=BaseQi-ItemsV3.Count(ItemsV3.Active(data,run),30);
            s.maxQi=maxQi;s.qi=maxQi;
            // the whole deck comes back and is reshuffled every turn
            s.draw.AddRange(s.hand);s.draw.AddRange(s.discard);s.draw.AddRange(s.chain);
            s.hand.Clear();s.discard.Clear();s.chain.Clear();
            // Tâm Nhãn's opening works once per fight, so it leaves the deck instead of clogging later hands.
            // (D1, 03/11: no blow is hidden any more, so the final-boss exception of fix L3 is gone too.)
            if(eyeUsed)s.draw.RemoveAll(c=>c.id=="tamnhan");
            for(int i=s.draw.Count-1;i>0;i--){int j=Dice.Next(ref s.rng,i+1);var t=s.draw[i];s.draw[i]=s.draw[j];s.draw[j]=t;}
            for(int i=0;i<HandSize&&s.draw.Count>0;i++){s.hand.Add(s.draw[0]);s.draw.RemoveAt(0);}
            var scripted=ScriptHand!=null?ScriptHand(turn):null;
            if(scripted!=null)
            {
                s.draw.AddRange(s.hand);s.hand.Clear();
                foreach(var id in scripted){var c=s.draw.FirstOrDefault(x=>x.id==id);if(c!=null)s.draw.Remove(c);else c=new Card(id);s.hand.Add(c);}
            }
            act=ItemsV3.Active(data,run);
            int f=BaseFrame+C(30)+2*C(47)+(turn==1?C(47):0)-C(54)-C(58);
            HiddenBeat=C(61)>0;
            Frame=Mathf.Clamp(f,3,8)+(HiddenBeat?1:0);
            RollIntents();
            var scriptedHits=ScriptHits!=null?ScriptHits(turn):null;
            if(scriptedHits!=null){hits.Clear();hits.AddRange(scriptedHits.Where(h=>h.beat>=1&&h.beat<=Frame&&h.enemy<s.enemies.Count));}
            revealed=false;
            Log("— Lượt "+turn+" —");
        }

        public const float EvadeChance=.4f; // chance a turn that an enemy with an evade move also telegraphs a Né
        /// <summary>
        /// Kẻ địch "báo đòn": với mỗi kẻ còn sống, chọn ngẫu nhiên các Nhịp khác nhau để ra đòn (thường 1, tinh anh 2, thủ lĩnh 3,
        /// thủ lĩnh cuối 4; thường đi một mình đánh 2). Sát thương = sát thương gốc × độ khó × hệ số cấp. Người chơi thấy trước
        /// các đòn này trên thanh thời gian để xếp bài đỡ/né đúng Nhịp.
        /// </summary>
        void RollIntents()
        {
            hits.Clear();
            var bal=run.balance??BalanceProfile.Legacy();
            for(int i=0;i<s.enemies.Count;i++)
            {
                var e=s.enemies[i];if(e.hp<=0)continue;
                var def=data.Enemy(e.id);
                string tier=Tier(e,data,run);
                int n=HitsPerTurn[tier];
                if(tier=="normal"&&s.enemies.Count(z=>z.hp>0)==1)n=2; // a lone grunt swings twice
                if(e.phase>=2)n++;                                    // boss second form: one more blow per turn
                float formX=(tier=="boss"?1.15f:tier=="normal"?1.2f:1f)*(e.phase>=2?1.2f:1f); // review: normal fights were over in ~2 turns with no damage taken
                var beats=Enumerable.Range(HiddenBeat?2:1,HiddenBeat?Frame-1:Frame).ToList();
                var shown=def.intents.Where(x=>x.kind!="evade").ToArray();
                if(shown.Length==0)shown=def.intents;
                for(int k=0;k<n&&beats.Count>0;k++)
                {
                    int b=beats[Dice.Next(ref s.rng,beats.Count)];beats.Remove(b);
                    // cycle through the visible intents; avoid two non-damaging intents in one turn
                    var it=shown[(e.intentIndex++)%shown.Length];
                    if(it.damage<=0&&hits.Any(h=>h.enemy==i&&!h.Harms))it=def.intents.FirstOrDefault(x=>x.damage>0)??it;
                    int dmg=it.damage>0?Math.Max(1,Mathf.RoundToInt(bal.Damage(it.damage)*DmgMul*formX*(tier=="final"?.8f:1f)*Ascension.DamageScale(run,e))):0;
                    hits.Add(new BeatHit{enemy=i,beat=b,damage=dmg,amount=it.amount,kind=it.kind,name=it.name});
                }
                // D1 (03/11): an evade move is still an EXTRA roll on top of the blows (40% a turn, as before), but it is
                // telegraphed on the timeline now instead of being secret — the player can plan around it
                var ev=def.intents.FirstOrDefault(x=>x.kind=="evade");
                if(ev!=null&&beats.Count>0&&Dice.Next(ref s.rng,100)<EvadeChance*100)
                {int eb=beats[Dice.Next(ref s.rng,beats.Count)];beats.Remove(eb);hits.Add(new BeatHit{enemy=i,beat=eb,damage=0,amount=Math.Max(1,ev.amount),kind="evade",name=ev.name});}
            }
            hits.Sort((a,b)=>a.beat.CompareTo(b.beat));
        }
        // D1 (03/11): không còn đòn nào bị giấu — thủ lĩnh cuối cũng hiện đủ mọi đòn trên đường thời gian ngay từ lượt 1.
        // (Hàm Hidden() luôn trả false và các nhánh "đòn ẩn" trong giao diện đã được gỡ ngày 23/11.)

        // --------------------------------------------------------------------------- planning
        public int Beats(Card c){return Stat(c).beats;}
        /// <summary>Các Nhịp start … start+beats−1 có nằm trong khung và còn trống (chưa có lá nào chiếm) không?</summary>
        public bool Free(int start,int beats)
        {
            if(start<1||start+beats-1>Frame)return false;
            for(int b=start;b<start+beats;b++)if(plan.Any(p=>b>=p.start&&b<=p.End))return false;
            return true;
        }
        /// <summary>Nhịp bắt đầu đầu tiên còn đủ <paramref name="beats"/> Nhịp trống liên tiếp; −1 nếu không còn chỗ.</summary>
        public int FirstFree(int beats)
        {
            for(int b=1;b<=Frame;b++)if(Free(b,beats))return b;
            return -1;
        }
        public IEnumerable<string> KnownMoves(){foreach(var id in run.learned)yield return id;if(!string.IsNullOrEmpty(run.ultimate)&&!run.learned.Contains(run.ultimate))yield return run.ultimate;}
        public int UsedBeats{get{return plan.Sum(p=>p.beats);}}
        public int PlannedCost{get{return CardSlots().Sum(p=>Stat(p.card).cost)+Moves().Sum(m=>m.cost);}}
        public int PlannedQi{get{return maxQi+CardSlots().Sum(p=>Stat(p.card).qi);}}
        // fix: a kiếm pháp that costs Nội Lực (Triều Dương) could be completed with too little Nội Lực and only fizzle
        // during the frame, with no warning while planning — the timeline now shows this flag
        public bool QiShort{get{return PlannedCost>PlannedQi;}}

        /// <summary>
        /// Có đặt được lá thứ handIndex trên tay lên Nhịp at không (at = −1: tự tìm chỗ trống đầu tiên)?
        /// Trả về chuỗi rỗng "" nếu được, ngược lại trả LÝ DO bằng tiếng Việt để giao diện hiện cho người chơi
        /// ("Không còn đủ 2 Nhịp trống.", "Thiếu Nội Lực."...). Ba điều kiện: lá có thật · đủ Nhịp trống liên tiếp · đủ Nội Lực.
        /// </summary>
        public string CanPlace(int handIndex,int at=-1)
        {
            if(handIndex<0||handIndex>=s.hand.Count)return "Không có lá này.";
            var c=s.hand[handIndex];int b=Beats(c);
            if(at>0){if(!Free(at,b))return "Nhịp "+at+" đã có lá hoặc không đủ "+b+" Nhịp.";}
            else if(FirstFree(b)<0)return "Không còn đủ "+b+" Nhịp trống.";
            var st=Stat(c);
            if(st.cost>0&&PlannedCost+st.cost>PlannedQi+st.qi)return "Thiếu Nội Lực.";
            return "";
        }
        /// <summary>Đặt lá thứ handIndex lên Nhịp at (−1 = chỗ trống đầu tiên): nhấc khỏi tay, thêm vào kế hoạch, sắp theo thứ tự Nhịp. Trả về false nếu <see cref="CanPlace"/> không cho.</summary>
        public bool Place(int handIndex,int at=-1)
        {
            if(CanPlace(handIndex,at)!="")return false;
            var c=s.hand[handIndex];int b=Beats(c);
            int start=at>0?at:FirstFree(b);
            s.hand.RemoveAt(handIndex);
            plan.Add(new BeatSlot{card=c,start=start,beats=b});
            plan.Sort((x,y)=>x.start.CompareTo(y.start));
            Revision++;
            return true;
        }
        // Discard slot: costs one beat, the card goes to the discard pile and a new one is drawn.
        public bool Discard(int handIndex,int at=-1)
        {
            if(handIndex<0||handIndex>=s.hand.Count)return false;
            int start=at>0?(Free(at,1)?at:-1):FirstFree(1);
            if(start<0)return false;
            var c=s.hand[handIndex];s.hand.RemoveAt(handIndex);s.discard.Add(c);
            if(s.draw.Count>0){s.hand.Add(s.draw[0]);s.draw.RemoveAt(0);}
            plan.Add(new BeatSlot{kind="discard",start=start,beats=1});
            plan.Sort((x,y)=>x.start.CompareTo(y.start));
            Log("Bỏ "+data.Card(c.id).name+", rút 1 lá (tốn Nhịp "+start+").");
            Revision++;
            return true;
        }
        // Remove a planned slot. Cards behind it slide back one by one to keep the same relative order.
        public bool RemoveAt(int idx,bool slide=true)
        {
            if(idx<0||idx>=plan.Count)return false;
            var p=plan[idx];
            if(p.kind=="discard")return false; // the discard already happened
            plan.RemoveAt(idx);
            s.hand.Add(p.card);
            if(slide)
            {
                for(int i=idx;i<plan.Count;i++)
                {
                    var q=plan[i];int st=q.start;
                    while(st>1&&FreeIgnoring(st-1,q.beats,q))st--;
                    q.start=st;
                }
            }
            Revision++;
            return true;
        }
        bool FreeIgnoring(int start,int beats,BeatSlot self)
        {
            if(start<1||start+beats-1>Frame)return false;
            for(int b=start;b<start+beats;b++)if(plan.Any(p=>p!=self&&b>=p.start&&b<=p.End))return false;
            return true;
        }
        public void Clear()
        {
            for(int i=plan.Count-1;i>=0;i--)if(plan[i].kind=="card")RemoveAt(i,false);
        }
        public BeatSlot At(int beat){return plan.FirstOrDefault(p=>beat>=p.start&&beat<=p.End);}

        // --------------------------------------------------------------------------- kiếm pháp
        public class MoveHit{public MoveDef move;public int fromSlot,toSlot,cost;}
        public static float ChainMul(MoveDef m){return 1+ChainK*m.slots.Length;}
        // what a kiếm pháp does in the 5-beat frame (shown on the timeline, in tooltips and in Kiếm Phổ)
        public static string MoveEffect(MoveDef m)
        {
            switch(m.effect)
            {
                case "opener":return "Đòn kế trong lượt ×1.5";
                case "guard":return "Hộ Thể cả lượt";
                case "flower":return m.hits+" đòn liên tiếp";
                case "dodge":return "Hủy hành động kế của mọi địch (kể cả đòn diện rộng)";
                case "counter":return "Hộ Thể + phản lại sát thương đỡ được";
                case "greatcounter":return "Hộ Thể lớn + phản lại sát thương đỡ được";
                case "bloom":return "×1.5 nếu địch dưới 50% máu";
                case "accurate":return "Xuyên toàn bộ Đỡ";
                case "draw":return "Hồi 2 Nội Lực ngay";
                case "area":return "Đánh mọi địch";
                case "hide":return "Đòn kế nhận vào −50%";
                case "diverse":return "+15% mỗi nhóm chiêu khác nhau trong lượt";
                case "allflowers":return "+25% mỗi kiếm pháp trong lượt";
            }
            return m.pierce>0?"Xuyên "+Mathf.RoundToInt(m.pierce*100)+"% Đỡ":m.breakPower>=15?"Phá Thế cực mạnh":"";
        }
        public List<MoveHit> Moves()
        {
            var res=new List<MoveHit>();
            var known=KnownMoves().Select(id=>data.moves.FirstOrDefault(m=>m.id==id)).Where(m=>m!=null&&m.slots.Length<=Frame).OrderByDescending(m=>m.slots.Length).ToList();
            int i=0;
            while(i<plan.Count)
            {
                MoveDef hit=null;
                foreach(var m in known)
                {
                    if(i+m.slots.Length>plan.Count)continue;
                    bool ok=true;
                    for(int k=0;k<m.slots.Length&&ok;k++)
                    {
                        var p=plan[i+k];
                        if(p.card==null||!m.slots[k].Split('|').Contains(p.card.id))ok=false;
                        else if(k>0&&plan[i+k-1].End+1!=p.start)ok=false; // no gap between cards
                    }
                    if(ok){hit=m;break;}
                }
                if(hit!=null){res.Add(new MoveHit{move=hit,fromSlot=i,toSlot=i+hit.slots.Length-1,cost=hit.cost});i+=hit.slots.Length;}
                else i++;
            }
            return res;
        }
        public class MoveNext{public MoveDef move;public int have;public string need;}
        // kiếm pháp the current plan tail is building toward (have = cards already in place)
        public List<MoveNext> NextMoves()
        {
            var list=new List<MoveNext>();
            var cards=CardSlots().ToList();
            foreach(var id in KnownMoves())
            {
                var m=data.moves.FirstOrDefault(x=>x.id==id);if(m==null||m.slots.Length>Frame)continue;
                for(int k=Math.Min(cards.Count,m.slots.Length-1);k>=1;k--)
                {
                    bool ok=true;
                    for(int j=0;j<k&&ok;j++)if(!m.slots[j].Split('|').Contains(cards[cards.Count-k+j].card.id))ok=false;
                    if(ok){list.Add(new MoveNext{move=m,have=k,need=string.Join("/",m.slots[k].Split('|').Select(x=>data.Card(x).name))});break;}
                }
            }
            return list.OrderByDescending(x=>x.have).ThenByDescending(x=>x.move.damage).ToList();
        }
        // Moves the player is one or two cards away from, given the current plan tail (for hints).
        public List<string> NextSteps()
        {
            var list=new List<string>();
            var cards=CardSlots().ToList();
            foreach(var id in KnownMoves())
            {
                var m=data.moves.FirstOrDefault(x=>x.id==id);if(m==null||m.slots.Length>Frame)continue;
                for(int k=Math.Min(cards.Count,m.slots.Length-1);k>=1;k--)
                {
                    bool ok=true;
                    for(int j=0;j<k&&ok;j++)if(!m.slots[j].Split('|').Contains(cards[cards.Count-k+j].card.id))ok=false;
                    if(ok){list.Add(m.name+": "+string.Join("/",m.slots[k].Split('|').Select(x=>data.Card(x).name)));break;}
                }
            }
            return list;
        }

        // --------------------------------------------------------------------------- resolve
        public class Outcome{public int dealt,taken,kills,breaks,yiGain,yiSpent;public List<BeatEvent> events=new List<BeatEvent>();}

        /// <summary>
        /// XEM TRƯỚC kết quả kế hoạch hiện tại mà KHÔNG đổi trận thật: sao chép toàn bộ trạng thái sang một bản nháp
        /// rồi chạy <c>Run(false)</c> trên bản nháp. Giao diện dùng để hiện "gây X, nhận Y" ngay khi người chơi xếp bài.
        /// </summary>
        public Outcome Preview()
        {
            var clone=new BeatEngine(data,run,s.Copy());
            clone.turn=turn;clone.maxQi=maxQi;clone.revealed=revealed;clone.eyeUsed=eyeUsed;clone.cancel=(int[])cancel.Clone();
            clone.Frame=Frame;clone.HiddenBeat=HiddenBeat;clone.act=act;clone.tome=tome;clone.unbeat=unbeat;clone.bloodMul=bloodMul;clone.revived=revived;
            foreach(var p in plan)clone.plan.Add(new BeatSlot{kind=p.kind,card=p.card,start=p.start,beats=p.beats});
            // sao chép các đòn địch đã định để bản chạy thử (Preview) tính đúng, không đụng vào danh sách thật
            foreach(var h in hits)clone.hits.Add(new BeatHit{enemy=h.enemy,beat=h.beat,damage=h.damage,amount=h.amount,kind=h.kind,name=h.name});
            return clone.Run(false);
        }
        /// <summary>XUẤT CHIÊU: chạy kế hoạch thật bằng <c>Run(true)</c> (đổi máu, bài, Nội Lực...), lưu các sự kiện để giao diện diễn hoạt, rồi sang lượt kế nếu trận chưa dứt.</summary>
        public Outcome Execute()
        {
            var o=Run(true);
            lastEvents=o.events;
            Revision++;
            return o;
        }

        // Fight-scoped state for items (Bất Bại Ấn, Hắc Thiên Ma Điển, Huyết Ma Giáp, Bất Tử Hoàng Phù, Kim Thiềm, Liên Thắng Kỳ).
        public int tome,unbeat,fightBreaks,fightKills;
        public float bloodMul=1;
        public bool revived,usedPotion;
        public List<int> act=new List<int>();
        public int C(int n){return ItemsV3.Count(act,n);}

        /// <summary>
        /// TRÁI TIM CỦA TRẬN ĐẤU: diễn một lượt từ Nhịp 1 tới hết khung. <paramref name="real"/>=false là chạy thử cho
        /// <see cref="Preview"/> (không ghi nhật ký, không đổi chỉ số lâu dài, không quay xúc xắc). Hàm dài vì ~66 món đồ
        /// đều có thể chen vào; cấu trúc gồm 7 phần (có tiêu đề "PHẦN n" bên dưới):
        ///   1. chuẩn bị số liệu của lượt · 2. cộng dồn hiệu ứng đồ · 3. các "dụng cụ" nhỏ (chọn mục tiêu, phá thế, gây sát thương)
        ///   4. cách một lá / một kiếm pháp ra đòn · 5. VÒNG LẶP TỪNG NHỊP: lá ra đòn rồi địch đánh · 6. hiệu ứng sau vòng lặp ·
        ///   7. chốt lượt (độc, ghi nhật ký, bỏ bài, mở lượt mới).
        /// Mỗi Nhịp: nếu có lá kết thúc ở Nhịp đó thì lá ra đòn (<c>fireCard</c>), kiếm pháp hoàn tất thì thưởng thêm (<c>fireMove</c>);
        /// sau đó mọi đòn của địch rơi vào Nhịp này được xử lý theo thứ tự: bị huỷ → né → đỡ → trúng.
        /// </summary>
        Outcome Run(bool real)
        {
            // ===== PHẦN 1. CHUẨN BỊ: kết quả trả về, danh sách đồ đang có hiệu lực, Hộ Thể hiện có, ghi sự kiện cho giao diện =====
            var o=new Outcome();
            act=ItemsV3.Active(data,run);
            int guard=s.block;
            Action<BeatEvent> Ev=ev=>{
                ev.heroHp=s.hp;ev.heroBlock=guard;
                ev.foeHp=s.enemies.Select(e=>e.hp).ToArray();
                ev.foePost=s.enemies.Select(e=>e.posture).ToArray();
                ev.foeBlock=s.enemies.Select(e=>e.block).ToArray();
                o.events.Add(ev);
            };
            int n=s.enemies.Count;
            float[] open=Enumerable.Repeat(1f,n).ToArray();
            int weaken=0,adv=0;
            float bpNext=1;
            bool counterMove=false;
            var moves=Moves();
            int qi=PlannedQi;
            var moveAt=new Dictionary<int,MoveHit>();
            foreach(var m in moves)moveAt[m.toSlot]=m;
            var chainAt=new Dictionary<int,float>(); // "Liên chiêu": cards inside a recognised kiếm pháp hit harder
            foreach(var m in moves)for(int k=m.fromSlot;k<=m.toSlot;k++)chainAt[k]=ChainMul(m.move);
            float nextBoost=1;bool halveNext=false;
            if(plan.Any(p=>p.card!=null&&p.card.id=="tamnhan"))revealed=true;

            // ===== PHẦN 2. CỘNG DỒN HIỆU ỨNG ĐỒ: flatAll = cộng thẳng vào mọi đòn; addMul = cộng vào hệ số nhân; mulX = nhân thêm =====
            // ---- item numbers for this turn
            int empty=ItemsV3.EmptyCells(data,run);
            int atkInDeck=run.deck.Count(c=>Stat(c.id,false).kind=="atk");
            float flatAll=Inventory.Weapon(data,run)/2+run.v3knife+unbeat
                +(C(16)>0?C(16)*(atkInDeck/2):0)
                +(C(17)>0?C(17)*Math.Min(5,run.silver/50):0);
            float addMul=1+.05f*C(27)*empty
                +(C(41)>0?run.v3tower:0)+(C(36)>0?run.v3streak:0)+(C(55)>0?run.v3gourd:0)+(C(57)>0?run.v3yin:0)
                +.1f*C(44)*Math.Max(0,16-run.deck.Count)
                +.1f*C(40)*(run.silver/100);
            if(C(8)>0)foreach(var g in ItemsV3.Holders(data,run,8))addMul+=.04f*ItemsV3.Adjacent(data,run,g); // fix: a mirror copying it counts too
            float mulX=Mathf.Pow(3,C(53));
            if(C(59)>0)mulX*=Mathf.Pow(1.1f,empty*C(59));
            if(C(49)>0)mulX*=Mathf.Min(2.5f,Mathf.Pow(1.1f,run.silver/50));
            if(C(25)>0)mulX*=run.v3wine>1?run.v3wine:3;
            if(C(35)>0&&s.hp<run.maxHp*.3f)mulX*=2;
            if(C(34)>0&&turn%6==0)mulX*=Mathf.Pow(4,C(34));
            float takeX=Mathf.Pow(2,C(53));
            float diceP=C(9)>0?Mathf.Min(1,.25f*C(9)*(C(42)>0?2:1)):0;
            int repeats=1+C(46);
            float blkMul=C(56)>0?.5f:1f;
            int hitn=0;float lastHit=0;bool bigDone=false;int echoLeft=3*C(20); // Song Hoàn Đao: at most 3 echoes per turn
            var log=new List<KeyValuePair<int,float>>(); // for Vô Gian Luân Hồi Châu
            var rng=new System.Random(s.rng^turn*7919);

            // ===== PHẦN 3. DỤNG CỤ: target = chọn địch ít máu nhất · brk = trừ Phá Thế, gục thì Thất Thế · hurt = trừ máu thô · deal = một đòn của người chơi (nhân mọi hiệu ứng đồ) =====
            Func<int> target=()=>{int best=-1;for(int j=0;j<n;j++)if(s.enemies[j].hp>0&&(best<0||s.enemies[j].hp<s.enemies[best].hp))best=j;return best;};
            Action<int,int> brk=null;
            brk=(j,bp)=>{
                var e=s.enemies[j];if(bp<=0||e.hp<=0)return;
                e.posture-=bp;if(e.posture>0)return;
                o.breaks++;e.breaks++;e.block=0;e.dodge=0;open[j]=OpenX;cancel[j]++;
                if(real)fightBreaks++;
                Ev(new BeatEvent{kind="break",enemy=j,text="THẤT THẾ"});
                if(Tier(e,data,run)=="final"){int a=Math.Min(e.hp,e.maxHp/10);e.hp-=a;o.dealt+=a;}
                var def=data.Enemy(e.id);
                e.maxPosture=def.posture+(e.boss?Mathf.CeilToInt(def.posture*.25f*e.breaks):0);
                e.posture=e.maxPosture;
            };
            int lastT=-1;
            // raw damage onto an enemy (block, HP, events) — no item scaling
            Func<int,float,int,float,int> hurt=(j,amount,bp,pierce)=>{
                var e=s.enemies[j];if(e.hp<=0)return 0;lastT=j;
                if(float.IsNaN(amount))amount=0;
                int d=Mathf.RoundToInt(Mathf.Clamp(amount,0f,999999f)); // fix L10 (03/11): stacked multipliers could overflow int and turn negative
                if(pierce<1&&e.block>0){int a=Math.Min(Mathf.RoundToInt(e.block*(1-pierce)),d);e.block-=a;d-=a;} // fix: pierce is a share, not all-or-nothing
                int real0=Math.Min(e.hp,d);e.hp-=d;o.dealt+=real0;
                if(d>0)Ev(new BeatEvent{kind="dmg",enemy=j,amount=d});
                brk(j,Mathf.RoundToInt(bp*bpNext));
                if(e.hp<=0&&e.boss&&run.chapter>=2&&e.phase<2)
                {
                    // Dạng 2: from the chapter-3 boss on, the first defeat only breaks the outer form
                    e.phase=2;e.hp=Mathf.RoundToInt(e.maxHp*PhaseTwoHeal(run));e.block=0;e.dodge=0;e.posture=e.maxPosture;cancel[j]=0;open[j]=1;
                    Ev(new BeatEvent{kind="phase",enemy=j,text=data.Enemy(e.id).name});
                    if(real)Log(data.Enemy(e.id).name+" hiện DẠNG 2: hồi 60% Sinh lực, thêm 1 đòn mỗi lượt, đòn mạnh hơn 20%.");
                }
                else if(e.hp<=0){o.kills++;if(real)fightKills++;Ev(new BeatEvent{kind="kill",enemy=j});}
                return d;
            };
            // a player blow: every item multiplier applies (the Balatro part)
            Func<int,float,int,float,bool,int> deal=null;
            deal=(j,amount,bp,pierce,echo)=>{
                var e=s.enemies[j];if(e.hp<=0)return 0;
                if(e.dodge>0){e.dodge--;lastT=j;Ev(new BeatEvent{kind="evade",enemy=j,text="Né"});return 0;}
                hitn++;
                float d=(amount+flatAll+tome)*addMul*mulX*open[j]*bloodMul;
                bloodMul=1;
                if(hitn==1)d+=6*C(4);
                if(hitn==3&&C(10)>0)d*=Mathf.Pow(1.5f,C(10));
                if((hitn==2||hitn==4)&&C(19)>0)d*=Mathf.Pow(1.6f,C(19));
                if(hitn>=3&&C(37)>0)d*=Mathf.Pow(2,C(37));
                d+=2*hitn*C(28);
                if(C(45)>0)d*=Mathf.Pow(hitn,C(45));
                if(diceP>0&&real)for(int roll=0;roll<1+C(66);roll++)if(rng.NextDouble()<diceP)d*=2; // Bát Quái Quy Giáp: every chance item rolls again · fix L7 (03/11): the preview never rolls, so it cannot be used to fish for a ×2
                if(C(64)>0&&!bigDone&&d>=20){d*=Mathf.Pow(3,C(64));bigDone=true;}                        // Tuyệt Kích Ấn
                int dealt=hurt(j,d,bp,pierce);
                lastHit=d;log.Add(new KeyValuePair<int,float>(j,d));
                if(C(56)>0)tome+=C(56);
                if(echo&&echoLeft>0){echoLeft--;for(int r=0;r<repeats;r++)if(e.hp>0){int h0=hitn;deal(j,amount*.3f,0,pierce,false);hitn=h0;}} // nerf: 30%, 3/turn, echoes don't advance the 'nth blow' count
                return dealt;
            };

            // ===== PHẦN 4. RA ĐÒN: fireCard = một lá bài tác dụng · fireMove = một kiếm pháp (chuỗi lá đúng công thức) tác dụng thêm =====
            bool firstCardDone=false,firstOneBeatDone=false,firstMoveDone=false;
            var cardSlots=CardSlots().ToList();
            var lastSlot=cardSlots.Count>0?cardSlots[cardSlots.Count-1]:null;
            Action<BeatSlot,int,float> fireCard=null;
            fireCard=(slot,beat,scale)=>{
                var c=slot.card;var st=Stat(c);
                if(st.adv>0)adv+=st.adv;
                if(st.bpMul>1)bpNext=st.bpMul;
                if(st.weaken>0)weaken+=st.weaken;
                if(st.reveal&&!eyeUsed){int j=target();if(j>=0){open[j]=st.open>0?st.open:OpenX;eyeUsed=true;Ev(new BeatEvent{beat=beat,kind="reveal",enemy=j,text="Lộ sơ hở"});}}
                var grp=data.Card(c.id).group;
                int blk=Mathf.RoundToInt((st.blk+(grp=="Thủ"?2*C(2):0))*blkMul);
                if(grp=="Bộ"&&C(5)>0)guard+=Mathf.RoundToInt(4*C(5)*blkMul);
                // Trống Trận (fix): checked live — a blow that was cancelled, or whose enemy already fell, is no trade
                bool liveHit=hits.Any(h=>h.beat==beat&&h.Harms&&s.enemies[h.enemy].hp>0&&cancel[h.enemy]<=0);
                float drum=C(26)>0&&liveHit?Mathf.Pow(2,C(26)):1;
                if(st.kind=="atk"&&C(63)>0&&st.beats>=2)drum*=Mathf.Pow(3,C(63));   // Trọng Kiếm Hoàn (fix: counts the real beats, so Thời Sa Lậu and it no longer stack)
                if(st.kind=="atk"&&C(65)>0&&beat==Frame)drum*=Mathf.Pow(3,C(65));                       // Long Ngâm Kiếm Tuệ
                float cm;float chain=chainAt.TryGetValue(plan.IndexOf(slot),out cm)?cm:1;
                float dmg=st.dmg>0?(st.dmg+(st.kind=="atk"?3*C(1):0)+(slot.beats>=2||st.beats>=2?run.v3whet*Math.Sign(C(7)):0))*scale*drum*chain*(st.kind=="atk"?nextBoost:1):0;
                if(dmg>0&&st.kind=="atk")nextBoost=1;
                if(C(22)>0&&grp=="Thủ"&&blk>0)dmg+=blk*scale;
                if(dmg>0)
                {
                    int total=0;
                    for(int h=0;h<st.hits;h++)
                    {
                        float pc=st.pierce?1f:0f;
                        if(st.aoe){int h0=hitn,top=hitn;for(int j=0;j<n;j++)if(s.enemies[j].hp>0){if(st.strip){s.enemies[j].block=0;s.enemies[j].dodge=0;}hitn=h0;total+=deal(j,dmg+adv,st.bp,pc,true);top=Math.Max(top,hitn);}hitn=top;}
                        else{int j=target();if(j<0)break;if(st.strip){s.enemies[j].block=0;s.enemies[j].dodge=0;}total+=deal(j,dmg+(h==0?adv:0)+(c.id=="ha"&&open[j]>1?dmg:0),st.bp,pc,true);}
                    }
                    if(st.kind=="atk"){adv=0;bpNext=1;}
                    Ev(new BeatEvent{beat=beat,kind="fire",enemy=st.aoe?-2:lastT,amount=total,text=data.Card(c.id).name,id=c.id});
                }
                else Ev(new BeatEvent{beat=beat,kind="fire",text=data.Card(c.id).name,id=c.id});
                if(st.blk>0&&st.kind=="atk")guard+=blk;
                if(real&&C(7)>0&&st.beats>=2)run.v3whet=Math.Min(10,run.v3whet+1);
            };
            Action<MoveDef,int> fireMove=(m,beat)=>{
                int dealt=0;
                if(m.damage>0)
                {
                    float per=m.damage*MoveK/Math.Max(1,m.hits)*Mathf.Pow(1.8f,C(21))*(m.slots.Length>=3?Mathf.Pow(3,C(62)):1); // Bá Đao Phù
                    int tj=target();
                    if(m.effect=="bloom"&&tj>=0&&s.enemies[tj].hp<s.enemies[tj].maxHp*.5f)per*=1.5f;                      // truy sát
                    if(m.effect=="diverse")per*=1+.15f*CardSlots().Select(p=>data.Card(p.card.id).group).Distinct().Count();
                    if(m.effect=="allflowers")per*=1+.25f*moves.Count;
                    if(s.yi>0){per*=1+YiStep*s.yi;o.yiSpent+=s.yi;Ev(new BeatEvent{beat=beat,kind="movefx",text="Kiếm Ý ×"+(1+YiStep*s.yi).ToString("0.##")});s.yi=0;} // D2: a damaging kiếm pháp spends all Kiếm Ý
                    int nh=Math.Max(1,m.hits);float pc=m.effect=="accurate"?1f:m.pierce;
                    for(int h=0;h<nh;h++)
                    {
                        int bph=m.breakPower*(h+1)/nh-m.breakPower*h/nh; // fix: integer division used to drop the remainder (Mai Vũ 9 → 5)
                        if(m.effect=="area"){int h0=hitn,top=hitn;for(int j=0;j<n;j++)if(s.enemies[j].hp>0){hitn=h0;dealt+=deal(j,per,bph,0f,true);top=Math.Max(top,hitn);}hitn=top;}
                        else{int j=target();if(j<0)break;dealt+=deal(j,per,bph,pc,true);}
                    }
                }
                if(m.block>0)guard+=Mathf.RoundToInt(m.block*blkMul);
                if(m.effect=="counter"||m.effect=="greatcounter")counterMove=true;
                string fx="";
                if(m.effect=="opener"){nextBoost=1.5f;fx="Đòn kế ×1.5";}
                if(m.effect=="dodge"){for(int j=0;j<n;j++)if(s.enemies[j].hp>0)cancel[j]++;fx="Né đòn kế";}
                if(m.effect=="hide"){halveNext=true;fx="Đòn kế nhận −50%";}
                if(m.effect=="draw"){qi+=2;fx="+2 Nội Lực";}
                if(m.effect=="counter"||m.effect=="greatcounter")fx="Phản đòn";
                Ev(new BeatEvent{beat=beat,kind="move",enemy=m.effect=="area"?-2:lastT,amount=dealt,text=m.name,id=m.id});
                if(fx!="")Ev(new BeatEvent{beat=beat,kind="movefx",text=fx});
                if(real)Log("Kiếm pháp: "+m.name+(dealt>0?" · "+dealt+" sát thương":"")+(m.block>0?" · +"+m.block+" Hộ Thể":""));
                if(real&&C(41)>0&&m.slots.Length>=3)run.v3tower+=.05f*C(41);
            };

            // ===== PHẦN 5. VÒNG LẶP TỪNG NHỊP (1 → Frame). Mỗi Nhịp: (a) lá bài kết thúc ở Nhịp này ra đòn, (b) kiếm pháp hoàn tất thì thưởng thêm,
            // (c) các đòn của địch đã báo ở Nhịp này lần lượt rơi xuống. Dừng sớm khi hết địch hoặc người chơi gục. =====
            int endBeat=0; // last beat actually played (the frame stops once every enemy is down)
            for(int beat=1;beat<=Frame;beat++)
            {
                if(s.enemies.All(e=>e.hp<=0))break;
                endBeat=beat;
                var slot=At(beat);
                bool firing=slot!=null&&slot.kind=="card"&&slot.End==beat;
                bool idle=slot==null&&!(HiddenBeat&&beat==1);
                BeatCardStat st=slot!=null&&slot.card!=null?Stat(slot.card):null;
                bool attacked=false;
                if(firing)
                {
                    if(st.cost>0&&qi<st.cost){Ev(new BeatEvent{beat=beat,kind="fizzle",text="Thiếu Nội Lực"});}
                    else
                    {
                        qi-=st.cost;
                        if(st.qi>0){Ev(new BeatEvent{beat=beat,kind="qi",amount=st.qi});}
                        attacked=st.kind=="atk"&&st.dmg>0;
                        fireCard(slot,beat,1);
                        if(!firstCardDone){firstCardDone=true;if(C(13)>0&&turn%3==0)for(int r=0;r<C(13);r++)fireCard(slot,beat,1);}
                        if(!firstOneBeatDone&&st.beats==1){firstOneBeatDone=true;if(C(14)>0)for(int r=0;r<repeats;r++)fireCard(slot,beat,.5f*C(14));}
                        if(slot==lastSlot&&C(29)>0)for(int r=0;r<repeats*C(29);r++)fireCard(slot,beat,.5f);
                        // kiếm pháp bonus on the last card of a recognised move
                        int si=plan.IndexOf(slot);
                        MoveHit mh;
                        if(moveAt.TryGetValue(si,out mh))
                        {
                            var m=mh.move;
                            if(m.cost>qi)Ev(new BeatEvent{beat=beat,kind="fizzle",text=m.name+": thiếu Nội Lực"});
                            else
                            {
                                qi-=m.cost;
                                fireMove(m,beat);if(m.damage>0)attacked=true;
                                if(!firstMoveDone){firstMoveDone=true;if(C(38)>0)for(int r=0;r<repeats*C(38);r++)fireMove(m,beat);}
                            }
                        }
                    }
                }
                // Cửu U Huyền Linh Ấn: an idle beat strikes on its own
                if(idle&&C(60)>0&&lastHit>0)
                {
                    int j=target();
                    if(j>=0){hurt(j,lastHit*.5f*C(60),0,0f);s.hp-=3;o.taken+=3;Ev(new BeatEvent{beat=beat,kind="fire",enemy=j,text="Cửu U"});}
                }
                // enemy hits landing on this beat
                foreach(var h in hits.Where(x=>x.beat==beat).ToList())
                {
                    var e=s.enemies[h.enemy];
                    if(e.hp<=0)continue;
                    if(cancel[h.enemy]>0){cancel[h.enemy]--;Ev(new BeatEvent{beat=beat,kind="cancel",enemy=h.enemy,text="Đòn bị hủy"});continue;}
                    if(h.kind=="guard"){e.block+=h.amount;Ev(new BeatEvent{beat=beat,kind="guard",enemy=h.enemy,amount=h.amount});continue;}
                    if(h.kind=="evade"){e.dodge+=Math.Max(1,h.amount);Ev(new BeatEvent{beat=beat,kind="evade",enemy=h.enemy,text="Ẩn bộ"});continue;}
                    float dmgF=Math.Max(0,h.damage-weaken)*takeX;weaken=0;
                    if(h.kind=="counter"&&attacked)dmgF*=2; // counters punish trading on that beat
                    int dmg=Mathf.RoundToInt(dmgF);
                    string how="hit";
                    if(st!=null&&slot.kind=="card")
                    {
                        if(st.dodge&&h.kind!="area"){dmg=0;how="dodge";}
                        else if(st.dodge&&st.blk>0){int a=Math.Min(Mathf.RoundToInt(st.blk*blkMul),dmg);dmg-=a;how=dmg==0?"block":"hit";} // Thoái Bộ+ vs area
                        else if(st.kind=="def")
                        {
                            int blk=Mathf.RoundToInt((st.blk+(data.Card(slot.card.id).group=="Thủ"?2*C(2):0))*blkMul);
                            if(st.reflect>0&&e.hp>0){int back=Mathf.RoundToInt(dmg*st.reflect);hurt(h.enemy,back,0,1f);dmg-=back;}
                            int a=Math.Min(blk,dmg);dmg-=a;how=dmg==0?"block":"hit";
                            if(st.parry>0&&a>0)hurt(h.enemy,st.parry,2,1f);
                        }
                        else if(firing&&attacked){how="trade";if(C(11)>0)dmg=Mathf.RoundToInt(dmg*Mathf.Pow(.7f,C(11)));}
                    }
                    else if(idle&&C(51)>0&&h.kind!="area")
                    {
                        hurt(h.enemy,dmg*.5f,0,1f);dmg=0;how="dodge"; // Vô Ảnh Bộ
                    }
                    if(dmg>0&&halveNext){dmg=(dmg+1)/2;halveNext=false;}
                    if(dmg>0&&guard>0){int a=Math.Min(guard,dmg);guard-=a;dmg-=a;if(counterMove&&e.hp>0)hurt(h.enemy,a,0,1f);if(dmg==0)how="block";}
                    if(dmg>0&&C(58)>0&&e.hp>0)hurt(h.enemy,dmg*C(58),0,1f); // Tâm Ma Kính
                    s.hp-=dmg;o.taken+=dmg;
                    if(dmg>0&&C(50)>0)bloodMul=Mathf.Min(8,bloodMul*2);
                    // fix L6 (03/11): a dodge avoids the status; a fully blocked blow that deals damage avoids it too;
                    // a 0-damage status blow (Pha độc, Pha sương độc) can only be dodged — blocking it still poisons
                    bool shrugged=how=="dodge"||(how=="block"&&h.damage>0);
                    if(h.kind=="poison"&&!shrugged)s.poison+=Math.Max(1,h.amount);
                    if(h.kind=="bleed"&&!shrugged)s.bleed+=Math.Max(1,h.amount);
                    Ev(new BeatEvent{beat=beat,kind=how,enemy=h.enemy,amount=dmg,text=h.name,id=h.kind});
                    if(s.hp<=0&&C(48)>0&&!revived){revived=true;s.hp=Mathf.RoundToInt(run.maxHp*.3f);Ev(new BeatEvent{beat=beat,kind="revive",text="Bất Tử Hoàng Phù"});}
                    // D2 Kiếm Ý: a damaging blow read right — dodged with a card (not Vô Ảnh Bộ's idle dodge), fully blocked,
                    // or traded and survived — gives +1 (max 5). 0-damage intents and cancelled blows never count.
                    if(h.damage>0&&s.yi<YiMax&&((how=="dodge"&&!idle)||how=="block"||(how=="trade"&&s.hp>0)))
                    {s.yi++;o.yiGain++;Ev(new BeatEvent{beat=beat,kind="yi",amount=s.yi,text="Kiếm Ý"});}
                }
                foreach(var ev in o.events)if(ev.beat==0)ev.beat=beat;
                if(s.hp<=0)break;
            }
            // ===== PHẦN 6. SAU VÒNG LẶP: hiệu ứng cuối lượt của đồ (Vô Gian Luân Hồi Châu), rồi độc / chảy máu gây sát thương =====
            // Vô Gian Luân Hồi Châu: from the 5th blow, the whole turn's blows play again
            bool won=s.enemies.All(e=>e.hp<=0);if(endBeat==0)endBeat=1;
            if(C(54)>0&&hitn>=5&&s.hp>0&&!won)
            {
                foreach(var kv in log.ToList())
                {
                    int j=s.enemies[kv.Key].hp>0?kv.Key:target();if(j<0)break;
                    hurt(j,kv.Value,0,0f);
                }
                Ev(new BeatEvent{beat=endBeat,kind="move",enemy=-1,text="Vô Gian Luân Hồi"});
            }
            // end of turn: damage over time, Xích Luyện Thần Kiếm's price
            int selfd=2*C(45);
            if(s.hp>0&&!won&&(s.poison>0||s.bleed>0||selfd>0)) // fight already won: no damage-over-time tick
            {
                int dot=s.poison+s.bleed+selfd;s.hp-=dot;o.taken+=dot;
                Ev(new BeatEvent{beat=endBeat,kind="status",amount=dot,text=selfd>0&&s.poison+s.bleed==0?"Xích Luyện":"Độc/Xuất huyết"});
                s.poison=Math.Max(0,s.poison-1);s.bleed=Math.Max(0,s.bleed-1);
                if(s.hp<=0&&C(48)>0&&!revived){revived=true;s.hp=Mathf.RoundToInt(run.maxHp*.3f);}
            }
            foreach(var ev in o.events)if(ev.beat==0)ev.beat=endBeat;
            // ===== PHẦN 7. CHỐT LƯỢT: giữ lại Hộ Thể còn dư; nếu là lượt thật thì ghi nhật ký, bỏ các lá đã dùng vào chồng bỏ, mở lượt mới =====
            s.block=Math.Max(0,guard);
            if(real)
            {
                unbeat=C(15)>0?(o.taken<=0?unbeat+2*C(15):0):0;
                s.playerDamage+=o.dealt;
                Log("Lượt "+turn+": gây "+o.dealt+", nhận "+o.taken+(o.breaks>0?", Thất Thế ×"+o.breaks:"")+".");
                foreach(var p in plan)if(p.card!=null)s.discard.Add(p.card);
                plan.Clear();
                foreach(var e in s.enemies){e.block=0;e.dodge=0;} // a hidden dodge only lasts for its own turn
                if(s.hp>0&&s.enemies.Any(e=>e.hp>0))NewTurn();
            }
            return o;
        }

        // Potions in the beat frame are instant (no beat cost).
        public bool Potion(int i)
        {
            if(i<0||i>=run.potions.Count||run.potions[i]<=0)return false;
            run.potions[i]--;
            usedPotion=true;if(C(36)>0)run.v3streak=0; // Liên Thắng Kỳ resets
            if(i==0){s.bleed=0;s.hp=Math.Min(run.maxHp,s.hp+8);Log("Kim Sang Dược: xóa Xuất Huyết, +8 Sinh lực.");}
            if(i==1){maxQi+=2;s.qi=maxQi;s.maxQi=maxQi;Log("Hồi Khí Đan: +2 Nội Lực lượt này.");}
            if(i==2){s.block+=8;Log("Thanh Tâm Hoàn: +8 Hộ Thể lượt này.");}
            if(i==3){s.poison=0;Log("Giải Độc Đan: xóa Độc.");}
            Revision++;
            return true;
        }
    }
}
