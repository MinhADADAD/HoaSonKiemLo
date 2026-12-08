using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace HoaSon
{
    [Serializable] public class Meta
    {
        public int runs,bosses,victories,ascension,tutorial; // tutorial: 1 = Học Kiếm finished once
    }
    public class Journey
    {
        private string profile;
        public GameData data;
        public Run run;
        public CombatEngine battle;
        // Khung 5 Nhịp: when on, combat runs on BeatEngine (sharing battle.s as its state).
        public BeatEngine beat;
        public string fightNote=""; // shown as a banner when the 5-beat combat screen opens (Huyết Tế Đao, Bút Khắc Ấn)
        public static bool ForceBeat; // Học Kiếm always runs on the 5-beat frame, whatever the setting
        public static bool BeatMode{get{if(ForceBeat)return true;try{return PlayerPrefs.GetInt("beat5",1)==1;}catch{return true;}}set{try{PlayerPrefs.SetInt("beat5",value?1:0);}catch{}}}
        public Meta meta=new Meta();
        public string screen="menu",notice="",node="",outcome="";
        public bool bossFight;
        public string[] rewards=new string[0];
        public List<string[]> rewardGroups=new List<string[]>();
        public string rewardTitle="";
        public int bonusSilver;
        public int ascension;
        public const int Lanes=4;
        public ChapterDef Chapter{get{return data.chapters[run.chapter];}}
        public int Rows{get{return run==null?7:Math.Max(3,Chapter.floors);}}
        public int eventIndex;
        public int pack;
        public string difficulty="normal";
        public string SavePath
        {
            get
            {
                return Path.Combine(profile,"journey-v3.json");
            }
        }
        public Journey(GameData d,string folder=null)
        {
            data=d;
            profile=folder;
            if(string.IsNullOrWhiteSpace(profile)) profile=Application.persistentDataPath;
            if(string.IsNullOrWhiteSpace(profile)) profile=Path.Combine(Directory.GetCurrentDirectory(),"SaveData");
            Directory.CreateDirectory(profile);
            try
            {
                string p=Path.Combine(profile,"kiem-cac.json");
                if(File.Exists(p))meta=JsonUtility.FromJson<Meta>(File.ReadAllText(p));
            }
            catch(Exception e)
            {
                // file hỏng/không đọc được: vẫn vào game với tiến trình mặc định, nhưng GHI LOG để biết vì sao mất tiến trình
                Debug.LogException(e);
            }
        }
        public void SaveMeta()
        {
            File.WriteAllText(Path.Combine(profile,"kiem-cac.json"),JsonUtility.ToJson(meta));
        }
        public void Save()
        {
            if(run==null||!run.active)return;
            string tmp=SavePath+".tmp";
            File.WriteAllText(tmp,JsonUtility.ToJson(run));
            File.Copy(tmp,SavePath,true);
            File.Delete(tmp);
        }
        public bool Load()
        {
            QuitTutorial();
            try
            {
                if(!File.Exists(SavePath))return false;
                run=JsonUtility.FromJson<Run>(File.ReadAllText(SavePath));
                // JsonUtility writes a default object for a null profile; version 0 marks a legacy run.
                if(run.balance!=null&&run.balance.version<1)run.balance=null;
                if(!run.active||run.deck.Count<12)return false;
                if(run.layout<2)
                {
                    // Pre-v2 saves keep deck, gear and chapter; the chapter map is redrawn in the new structure.
                    run.layout=2;
                    if(run.maxHp<80)run.maxHp=80;
                    Map();
                }
                if(run.diag.Count!=Rows*(Lanes-1))GenEdges();
                screen="map";
                notice="Đã khôi phục tại ranh giới tuyến đường.";
                return true;
            }
            catch
            {
                notice="Không đọc được bản lưu.";
                return false;
            }
        }
        /// <summary>
        /// Bắt đầu một chuyến đi mới ("Hạ sơn"): tạo dữ liệu lượt chơi (Run), bộ bài khởi đầu, hành trang và bản đồ chương 1.
        /// </summary>
        /// <param name="seed">Hạt giống ngẫu nhiên. 0 = lấy theo đồng hồ. Cùng seed cho cùng bản đồ và cùng thứ tự rơi bài/đồ,
        /// nên các bài test dùng seed cố định để kết quả lặp lại được.</param>
        public void New(int seed=0)
        {
            QuitTutorial();
            if(seed==0)seed=(int)(DateTime.UtcNow.Ticks&0x7fffffff);
            if(seed==0)seed=12345;
            run=new Run
            {
                seed=seed,rng=seed,
                balance=data.balance.profiles.First(p=>p.id==difficulty).Copy(),
                layout=2,
                ascension=Math.Max(0,Math.Min(ascension,meta.ascension))
            };

            // 1. Bộ bài khởi đầu 16 lá. Ở khung 5 Nhịp: đổi một lá Tấn Bộ thành Hạ Trảm (thêm một đòn đánh) và
            // đổi MỘT trong hai lá Điều Tức thành Kiếm Khí (07/12): Điều Tức gần như không có việc ở khung 5 Nhịp (Nội Lực luôn dư,
            // bộ khởi đầu không có lá nào cần tiêu Nội Lực), giả lập cho thấy thay một lá thì trận nhẹ hơn. Kiếm Khí cho Nội Lực một chỗ tiêu.
            // Vẫn giữ MỘT Điều Tức vì tuyệt kỹ khởi đầu Ngũ Phong Quy Nhất cần đúng lá này (test L5).
            // Xem GHI-CHU-BO-BAI-KHOI-DAU-2026-12-07.md.
            run.deck=StarterDeck.Select(x=>new Card(x)).ToList();
            if(BeatMode)
            {
                run.deck[6].id="ha";
                run.deck[15].id="kiemkhi";
            }

            // 2. Gói khởi đầu mở khoá sau khi chơi nhiều: thay vài lá và cho học sẵn một kiếm pháp.
            if(pack==1&&meta.runs>0)
            {
                run.deck[0].id="hoi";
                run.learned.Add("mai");
                run.pack="Mai Hoa Sơ Lộ";
            }
            if(pack==2&&meta.bosses>0)
            {
                run.deck[0].id="tu";
                run.deck[4].id="ha";
                // Gói này giữ nguyên hai Điều Tức của bộ cũ (Triều Dương Quán Kiếm và Triều Dương Phá Vân đều cần Điều Tức trong chuỗi).
                if(BeatMode)run.deck[15].id="dieu";
                run.learned.Add("trieu");
                run.pack="Triều Dương Sơ Tức";
            }
            if(run.ascension>=5)run.potions[1]=0;   // độ khó từ cấp 5: bỏ sẵn một chai thuốc

            // 3. Hành trang: khung 5 Nhịp bắt đầu gần như trống (chỉ Kiếm Gỗ Luyện Tập); chế độ cũ có 4 món.
            if(BeatMode)run.gear.Add(new Gear(ItemsV3.Id(1),0,0));
            else
            {
                run.gear.Add(new Gear("sword",1,1));
                run.gear.Add(new Gear("tassel",1,0));
                run.gear.Add(new Gear("jade",2,0));
                run.gear.Add(new Gear("mirror",2,1));
            }

            // 4. Sinh bản đồ chương 1, sang màn bản đồ và lưu ngay.
            Map();
            screen="map";
            notice="Hạ sơn. Chuẩn bị hành trang trước khi chọn đường.";
            Save();
        }
        /// <summary>Mã 16 lá bài khởi đầu (hai lá giống nhau là hai bản sao).</summary>
        static readonly string[] StarterDeck=
        {
            "hoanh","hoanh","truc","truc","thuong","diem","tan","tan","thoai","thoai","bo","gat","gat","hoi","dieu","dieu"
        };
        int Roll(int n){return Dice.Next(ref run.rng,Math.Max(1,n));}
        T Pick<T>(IList<T> list){return list[Roll(list.Count)];}
        /// <summary>
        /// Khung cố định của một chương: những tầng KHÔNG ngẫu nhiên, để nhịp độ chương luôn ổn định.
        /// Tầng 0 luôn là trận thường, tầng cuối là thủ lĩnh, ngay trước đó là nghỉ ngơi. Kho báu (và tinh anh ở chương ngắn)
        /// nằm ở tầng giữa. Trả về mảng loại nút theo tầng (null = tầng "tự do", sẽ bốc ngẫu nhiên) và tầng của cửa hàng.
        /// </summary>
        /// <param name="rows">Số tầng của chương (chương ngắn ≤ 6 tầng, vừa 7–8, dài hơn thì kho báu ở giữa).</param>
        /// <param name="shopRow">Trả ra: tầng đặt cửa hàng.</param>
        public string[] Template(int rows,out int shopRow)
        {
            var fixedKinds=new string[rows];
            fixedKinds[0]="combat";
            fixedKinds[rows-1]="boss";
            fixedKinds[rows-2]="rest";
            if(rows<=6){fixedKinds[2]="elite";fixedKinds[3]="treasure";shopRow=1;}
            else if(rows<=8){fixedKinds[4]="treasure";shopRow=5;}
            else{fixedKinds[rows/2]="treasure";shopRow=rows/2-1;}
            return fixedKinds;
        }
        /// <summary>
        /// Bốc ngẫu nhiên loại nút cho một ô ở tầng tự do, theo TRỌNG SỐ: trận thường 45, sự kiện 22, cửa hàng 6,
        /// nghỉ ngơi 10 (chỉ từ tầng 3 và chưa sát cuối), thầy kiếm 14 (từ tầng 2; chế độ cũ chỉ 5), tinh anh (từ tầng 3,
        /// trọng số theo độ khó, mỗi tầng tối đa một tinh anh). Trọng số lớn = dễ gặp hơn.
        /// Hai tham số thêm để KHÔNG lặp nút: <paramref name="avoid"/> = các loại nút đặc biệt (mọi loại trừ trận thường) đang nằm ngay phía trên,
        /// bị loại khỏi lần bốc; <paramref name="noShop"/> = tầng ngay trước cửa hàng cố định thì không bốc thêm cửa hàng.
        /// </summary>
        string FreeNode(int row,int rows,bool eliteTaken,HashSet<string> avoid,bool noShop)
        {
            var kinds=new List<string>();
            var weights=new List<int>();
            Action<string,int> add=(kind,weight)=>{if(avoid.Contains(kind)||(noShop&&kind=="shop"))return;kinds.Add(kind);weights.Add(weight);};
            add("combat",45);
            add("event",22);
            add("shop",6);
            if(row>=3&&!eliteTaken)add("elite",Ascension.EliteWeight(run));
            if(row>=3&&row<rows-3)add("rest",10);
            if(row>=2)add("mentor",BeatMode?14:5);   // thầy kiếm = cửa hàng kiếm pháp lớn

            // Quay số trong tổng trọng số rồi trừ dần: rơi vào khoảng của nút nào thì chọn nút đó.
            int roll=Roll(weights.Sum());
            for(int i=0;i<kinds.Count;i++)
            {
                if(roll<weights[i])return kinds[i];
                roll-=weights[i];
            }
            return "combat";
        }
        /// <summary>
        /// SINH BẢN ĐỒ của chương hiện tại (phần "thiết kế màn chơi"). Bản đồ là lưới <see cref="Rows"/> tầng × 4 làn;
        /// mỗi ô là một loại nút: "combat", "event", "shop", "elite", "rest", "mentor", "treasure" hoặc "boss". Các bước:
        ///   1. <see cref="Template"/> cho các tầng cố định (đầu, kho báu, nghỉ, thủ lĩnh).
        ///   2. Tầng tự do: mỗi ô bốc theo trọng số (<see cref="FreeNode"/>); tầng cửa hàng có shop ở hai làn giữa.
        ///   3. Tránh tầng "cả 4 ô giống hệt" (đỡ nhàm: đổi ô đầu tiên sang loại khác). Đồng thời không để hai nút đặc biệt giống nhau
        ///      (sự kiện, thầy kiếm, cửa hàng, nghỉ, tinh anh) nối liền nhau: xem <see cref="SpecialAbove"/>.
        ///   4. Bảo đảm tối thiểu 2 tinh anh (<see cref="EnsureMinimumElites"/>), rồi nối đường đi (<see cref="GenEdges"/>).
        /// Lưu kết quả vào run.route (mảng phẳng: ô của tầng row, làn lane nằm ở chỉ số row×4+lane).
        /// </summary>
        public void Map()
        {
            run.route.Clear();
            run.path.Clear();
            run.row=0;
            run.lane=1;
            run.combats=0;
            int rows=Rows,shopRow;
            var fixedRows=Template(rows,out shopRow);
            for(int row=0;row<rows;row++)
            {
                bool eliteInRow=false;
                var line=new string[Lanes];
                for(int lane=0;lane<Lanes;lane++)
                {
                    string kind=fixedRows[row];
                    if(kind==null)
                    {
                        bool isShopSlot=row==shopRow&&(lane==1||lane==2);
                        kind=isShopSlot?"shop":FreeNode(row,rows,eliteInRow,SpecialAbove(row,lane),row+1==shopRow);
                        if(kind=="elite")eliteInRow=true;
                    }
                    line[lane]=kind;
                }
                bool allSame=line.All(k=>k==line[0]);
                if(fixedRows[row]==null&&allSame)
                {
                    // Phá tầng "cả 4 ô giống hệt" bằng cách đổi ô đầu, nhưng vẫn không để trùng loại với nút ngay phía trên.
                    var above=SpecialAbove(row,0);
                    string swap=line[0]=="event"?"combat":"event";
                    if(above.Contains(swap))swap=row>=2&&line[0]!="mentor"&&!above.Contains("mentor")?"mentor":null;
                    if(swap!=null)line[0]=swap;
                }
                run.route.AddRange(line);
            }
            EnsureMinimumElites(rows,fixedRows,shopRow);
            GenEdges();
        }
        /// <summary>
        /// Các loại nút ĐẶC BIỆT (mọi loại trừ trận thường) ở tầng liền trên, cùng làn hoặc làn kề. Đường nối chỉ đi thẳng hoặc chéo sang
        /// làn kề, nên đây chính là mọi nút có thể dẫn thẳng tới ô (row, lane). Dùng để không đặt hai nút đặc biệt giống nhau liền nhau.
        /// </summary>
        HashSet<string> SpecialAbove(int row,int lane)
        {
            var kinds=new HashSet<string>();
            if(row<=0)return kinds;
            for(int l=Math.Max(0,lane-1);l<=Math.Min(Lanes-1,lane+1);l++)
            {
                string k=run.route[(row-1)*Lanes+l];
                if(k!="combat")kinds.Add(k);
            }
            return kinds;
        }
        /// <summary>Có tinh anh ở tầng liền trên hoặc liền dưới, cùng làn hoặc làn kề không? (để không đặt hai tinh anh nối liền nhau)</summary>
        bool EliteNear(int row,int lane)
        {
            int total=run.route.Count/Lanes;
            for(int r=row-1;r<=row+1;r+=2)
            {
                if(r<0||r>=total)continue;
                for(int l=Math.Max(0,lane-1);l<=Math.Min(Lanes-1,lane+1);l++)
                    if(run.route[r*Lanes+l]=="elite")return true;
            }
            return false;
        }
        /// <summary>
        /// Chương dài (&gt; 6 tầng) phải có ít nhất 2 tinh anh. Nếu bốc ngẫu nhiên chưa đủ thì đặt thêm vào tầng tự do
        /// (thử tối đa 120 lần, không đặt sát một tinh anh khác), mỗi tầng chỉ một tinh anh để người chơi luôn có đường tránh.
        /// </summary>
        void EnsureMinimumElites(int rows,string[] fixedRows,int shopRow)
        {
            int need=rows>6?2:0;
            for(int tries=0;tries<120&&run.route.Count(k=>k=="elite")<need;tries++)
            {
                int row=3+Roll(rows-6),lane=Roll(Lanes);
                if(fixedRows[row]!=null||row==shopRow)continue;
                if(Enumerable.Range(0,Lanes).Any(l=>run.route[row*Lanes+l]=="elite"))continue;
                if(EliteNear(row,lane))continue;
                run.route[row*Lanes+lane]="elite";
            }
        }
        /// <summary>Loại nút của ô (tầng row, làn lane) trên bản đồ hiện tại.</summary>
        public string Node(int row,int lane){return run.route[row*Lanes+lane];}
        /// <summary>
        /// Nối đường giữa các tầng. Mỗi nút luôn có đường đi thẳng xuống nút cùng làn ở tầng sau; ngoài ra mỗi cặp làn kề nhau
        /// có tối đa MỘT đường chéo (trái→phải hoặc phải→trái, không bao giờ cắt nhau). Kết quả lưu ở run.diag:
        /// với mỗi tầng có 3 số (cho 3 cặp làn kề): 0 = không có đường chéo, 1 = chéo "làn a → a+1", 2 = chéo "làn a+1 → a".
        /// </summary>
        public void GenEdges()
        {
            int rows=Rows,shopRow;
            Template(rows,out shopRow);
            run.diag.Clear();
            for(int row=0;row<rows;row++)
            {
                var diagonals=new int[Lanes-1];
                if(row<rows-1)RollDiagonals(row,shopRow,diagonals);   // tầng cuối không đi tiếp đâu nữa
                run.diag.AddRange(diagonals);
            }
        }
        /// <summary>Quay đường chéo cho một tầng (30% không chéo, 30% chéo phải, 40% chéo trái) rồi sửa lại cho đúng luật.</summary>
        void RollDiagonals(int row,int shopRow,int[] diagonals)
        {
            for(int pair=0;pair<Lanes-1;pair++)
            {
                int roll=Roll(10);
                diagonals[pair]=roll<3?0:roll<6?1:2;
            }
            if(MergedRow(row+1))return;   // tầng sau toàn một loại nút: đi lối nào cũng như nhau, khỏi sửa

            // Luật 1: cửa hàng ở tầng sau phải tới được từ MỌI làn (ép hai đường chéo ngoài cùng hướng vào giữa).
            if(row+1==shopRow){diagonals[0]=1;diagonals[Lanes-2]=2;}

            // Luật 2: tinh anh phải có thể né. Nếu một nút đối diện thẳng với tinh anh mà chưa có lối chéo ra bên cạnh, thêm một lối.
            for(int lane=0;lane<Lanes;lane++)
            {
                if(Node(row+1,lane)!="elite")continue;
                bool reachFromLeft=lane>0&&diagonals[lane-1]==2;
                bool reachFromRight=lane<Lanes-1&&diagonals[lane]==1;
                if(reachFromLeft||reachFromRight)continue;
                if(lane<Lanes-1)diagonals[lane]=1;else diagonals[lane-1]=2;
            }
        }
        /// <summary>Từ làn a ở tầng row có đi được sang làn b ở tầng row+1 không? (đi thẳng luôn được; chéo thì tra run.diag)</summary>
        public bool Edge(int row,int a,int b)
        {
            if(a==b)return true;
            if(run.diag.Count<(row+1)*(Lanes-1))return Math.Abs(a-b)<=1;   // bản lưu cũ chưa có đường chéo: cho đi kề
            if(b==a+1)return run.diag[row*(Lanes-1)+a]==1;
            if(b==a-1)return run.diag[row*(Lanes-1)+b]==2;
            return false;
        }
        /// <summary>Tầng này có cả 4 ô cùng một loại nút không? (khi đó bản đồ coi như một nút duy nhất, đi lối nào cũng được)</summary>
        public bool MergedRow(int row)
        {
            if(run==null||row<0||(row+1)*Lanes>run.route.Count)return false;
            for(int lane=1;lane<Lanes;lane++)
                if(run.route[row*Lanes+lane]!=run.route[row*Lanes])return false;
            return true;
        }
        /// <summary>
        /// Người chơi có được bước vào ô (row, lane) không? Phải đúng tầng đang đứng; ở tầng 0 hoặc khi tầng gộp thì đi tự do,
        /// còn lại phải có đường nối từ làn hiện tại (<see cref="Edge"/>).
        /// </summary>
        public bool CanEnter(int row,int lane)
        {
            bool inRange=run!=null&&row>=0&&row<Rows&&lane>=0&&lane<Lanes;
            if(!inRange||row!=run.row)return false;
            return row==0||MergedRow(row)||MergedRow(row-1)||Edge(row-1,run.lane,lane);
        }
        /// <summary>
        /// Bước vào một ô trên bản đồ và chuyển sang màn tương ứng: trận đấu (thường/tinh anh/thủ lĩnh), cửa hàng,
        /// kho báu (chọn một món đồ), hoặc màn nghỉ ngơi / thầy kiếm / sự kiện. Không làm gì nếu <see cref="CanEnter"/> không cho phép.
        /// </summary>
        public void Enter(int row,int lane)
        {
            if(!CanEnter(row,lane))return;
            run.lane=lane;
            run.path.Add(lane);
            node=Node(row,lane);
            run.shopSold.Clear();
            notice="";
            bonusSilver=0;
            if(node=="combat"||node=="elite"||node=="boss")
            {
                Fight(ChooseEnemies());
            }
            else if(node=="shop")
            {
                Stock();
                screen="shop";
            }
            else if(node=="treasure")
            {
                rewardTitle="Bảo rương";
                Offer(Items(3,true));
                notice="Bảo rương cũ dưới gốc tùng. Chọn một vật.";
            }
            else
            {
                screen=node;   // "rest", "mentor", "event": màn trùng tên với loại nút
                if(node=="event")eventIndex=NextEvent();
            }
        }
        /// <summary>
        /// Chọn danh sách kẻ địch cho trận sắp đánh: thủ lĩnh của chương, một tinh anh ngẫu nhiên, hoặc một nhóm thường.
        /// 3 trận thường đầu mỗi chương lấy từ nhóm "dễ", sau đó từ nhóm "khó"; có sự kiện hộ tống thì thêm một địch dễ.
        /// </summary>
        List<string> ChooseEnemies()
        {
            var chapter=Chapter;
            bossFight=node=="boss";
            var ids=new List<string>();
            if(bossFight)
            {
                ids.Add(chapter.boss);
            }
            else if(node=="elite")
            {
                ids.Add(Pick(chapter.elite.Split('|')));
            }
            else
            {
                var pool=run.combats<3?chapter.easy:chapter.hard;
                ids.AddRange(Pick(pool).Split('+'));   // một nhóm có thể ghi "a+b" = nhiều địch cùng lúc
                run.combats++;
                if(run.escort)
                {
                    ids.Add(Pick(chapter.easy).Split('+')[0]);
                    run.escort=false;
                }
            }
            return ids;
        }
        void Fight(IEnumerable<string> ids)
        {
            battle=new CombatEngine(data,run,CombatEngine.Start(data,run,ids));
            beat=null;
            if(BeatMode)
            {
                string pre=ItemsV3.BeforeFight(data,run);
                beat=new BeatEngine(data,run,battle.s);beat.Begin();
                if(hardElite)foreach(var e in battle.s.enemies){e.maxHp=e.hp=Mathf.RoundToInt(e.hp*1.5f);}
                if(pre!="")beat.Log(pre+".");
                fightNote=pre;
            }
            screen="combat";
        }
        // ------------------------------------------------------------------ rewards
        public bool Owns(string id){return run.gear.Any(g=>g.id==id);}
        public const int SkipCardSilver=12;
        /// <summary>
        /// Rút n lá bài khác nhau làm phần thưởng/hàng bán (trả về dạng "card:mã"). Lá trong "túi" xuất hiện nhiều lần
        /// thì dễ trúng hơn (xem <see cref="CardPool"/>). Ở khung 5 Nhịp luôn có ít nhất một lá Kiếm (đòn đánh) để người chơi
        /// không bị chọn toàn bài phòng thủ: nếu chưa có, lá cuối bị đổi thành một lá Kiếm ngẫu nhiên.
        /// </summary>
        public string[] Cards(int n)
        {
            var pool=CardPool();
            var list=new List<string>();
            while(list.Count<n&&pool.Count>0)
            {
                var picked=Pick(pool);
                pool.RemoveAll(x=>x==picked);   // đã rút thì bỏ mọi bản sao khỏi túi: không trùng lá
                list.Add("card:"+picked);
            }
            if(BeatMode&&list.Count>0&&!list.Any(x=>data.Card(x.Substring(5)).group=="Kiếm"))
            {
                var swords=data.cards.Where(c=>c.group=="Kiếm").Select(c=>c.id).ToList();
                list[list.Count-1]="card:"+Pick(swords);
            }
            return list.ToArray();
        }
        /// <summary>
        /// "Túi bốc thăm": mỗi lá bài được bỏ vào túi nhiều bản sao tuỳ độ hiếm; càng nhiều bản sao càng dễ bốc trúng.
        /// Khung 5 Nhịp: lá Kiếm 4 bản, lá Khí 2, lá khác 1, bài chỉ có ở 5 Nhịp 3 (thử nghiệm cho thấy trước đây ra quá nhiều bài Bộ/Thủ).
        /// Chế độ cũ: lá thường 2 bản, lá hiếm 1 bản, và không có bài chỉ-5-Nhịp.
        /// </summary>
        List<string> CardPool()
        {
            var pool=new List<string>();
            foreach(var card in data.cards)
            {
                int copies;
                if(BeatMode)
                {
                    copies=card.group=="Kiếm"?4:card.group=="Khí"?2:1;
                    if(BeatEngine.BeatOnly(card.id))copies=3;
                }
                else
                {
                    if(BeatEngine.BeatOnly(card.id))continue;
                    copies=card.rarity=="rare"?1:2;
                }
                for(int k=0;k<copies;k++)pool.Add(card.id);
            }
            return pool;
        }
        List<string> ItemPool(params string[] rarities)
        {
            bool swordFull=Inventory.Swords(data,run)>=2;
            return data.items.Where(i=>rarities.Contains(i.rarity)&&!Owns(i.id)&&!(swordFull&&i.tag=="sword")).Select(i=>i.id).ToList();
        }
        /// <summary>
        /// Rút n món đồ khác nhau từ danh mục 66 món của khung 5 Nhịp (trả về dạng "item:mã").
        /// Mỗi món: (1) quay bậc hiếm theo bảng rơi của chương (ch.1 ra nhiều bậc thấp, chương sau bậc cao hơn),
        /// (2) cộng thêm <paramref name="bump"/> bậc (tinh anh +1, thủ lĩnh +2), tối đa bậc 6, (3) chọn ngẫu nhiên một món cùng bậc
        /// chưa có trong danh sách. Tối đa 200 lần thử để không bao giờ lặp vô hạn khi hết món.
        /// </summary>
        public string[] V3Items(int n,int bump)
        {
            var dropWeights=ItemsV3.Drop[Mathf.Clamp(run.chapter,0,4)];
            var list=new List<string>();
            int guard=0;
            while(list.Count<n&&guard++<200)
            {
                // quay bậc: trừ dần trọng số cho tới khi rơi vào một bậc
                int total=dropWeights.Sum(),roll=Roll(total),tier=0;
                while(roll>=dropWeights[tier]){roll-=dropWeights[tier];tier++;}
                tier=Math.Min(6,tier+bump);
                var pool=ItemsV3.All.Where(v=>v.tier==tier&&!list.Contains(ItemsV3.Id(v.n))&&!(v.n==61&&Owns(ItemsV3.Id(61)))).ToList();
                if(pool.Count==0)continue;
                list.Add(ItemsV3.Id(Pick(pool).n));
            }
            return list.Select(i=>"item:"+i).ToArray();
        }
        public void OnGain(Gear g)
        {
            if(ItemsV3.Num(g.id)==59&&run.bagLock<0)run.bagLock=run.chapter; // Hư Không Kiếm Hạp: the bag stops growing
        }
        public string[] Items(int n,bool rare)
        {
            if(BeatMode)return V3Items(n,rare?1:0);
            var list=new List<string>();
            var rares=ItemPool("rare");
            if(rare&&rares.Count>0)list.Add(Pick(rares));
            var pool=ItemPool("common","common","rare").Where(i=>!list.Contains(i)).ToList();
            // commons appear twice in the pool: roughly 60/40 common to rare.
            pool.AddRange(ItemPool("common").Where(i=>!list.Contains(i)));
            while(list.Count<n&&pool.Count>0){var i=Pick(pool);pool.RemoveAll(x=>x==i);list.Add(i);}
            return list.Select(i=>"item:"+i).ToArray();
        }
        public string[] Legendary(int n)
        {
            if(BeatMode)return V3Items(n,2);
            var pool=ItemPool("legendary");var list=new List<string>();
            while(list.Count<n&&pool.Count>0){var i=Pick(pool);pool.Remove(i);list.Add("item:"+i);}
            return list.ToArray();
        }
        /// <summary>
        /// Mở màn phần thưởng với một hoặc nhiều "nhóm" lựa chọn (ví dụ nhóm đồ rồi nhóm bài); nhóm rỗng bị bỏ qua.
        /// Không có nhóm nào thì coi như xong và sang tầng kế.
        /// </summary>
        public void Offer(params string[][] groups)
        {
            rewardGroups=groups.Where(g=>g!=null&&g.Length>0).ToList();
            if(rewardGroups.Count==0){Complete();return;}
            rewards=rewardGroups[0];
            screen="reward";
        }
        /// <summary>
        /// Xét kết quả trận đấu; gọi sau mỗi lần Xuất Chiêu. Ba khả năng:
        ///   • Học Kiếm (màn hướng dẫn): không bao giờ thua, xong khi hạ được đối thủ tập (<see cref="CheckTutorialFight"/>);
        ///   • hết Sinh lực: Ngọc Phù Hộ Mệnh cứu một lần, không thì thua (<see cref="OnHeroDown"/>);
        ///   • hạ hết kẻ địch: tính thưởng theo loại trận (<see cref="OnFightWon"/>).
        /// </summary>
        public void CheckCombat()
        {
            if(screen!="combat")return;
            if(tutorial!=null){CheckTutorialFight();return;}
            if(battle.s.hp<=0){OnHeroDown();return;}
            if(battle.s.enemies.All(e=>e.hp<=0))OnFightWon();
        }
        /// <summary>Học Kiếm: ngã thì sư huynh đỡ dậy (hồi 30); hạ đối thủ tập thì ghi nhận đã học xong và sang màn kết thúc.</summary>
        void CheckTutorialFight()
        {
            if(battle.s.hp<=0)
            {
                battle.s.hp=30;
                beat.Log("Học Kiếm: sư huynh đỡ bạn dậy, hồi 30 Sinh lực.");
            }
            if(battle.s.enemies.All(e=>e.hp<=0))
            {
                tutorial.won=true;
                meta.tutorial=1;
                SaveMeta();
                ForceBeat=false;
                screen="tutorial_end";
            }
        }
        /// <summary>Hết Sinh lực: nếu có Ngọc Phù Hộ Mệnh trong balo thì nó vỡ và cứu (hồi 15), nếu không chuyến đi kết thúc (thua).</summary>
        void OnHeroDown()
        {
            var charm=run.gear.FirstOrDefault(g=>g.id=="amulet"&&g.x>=0);   // x>=0: món đang nằm trong balo (không phải trong kho chờ)
            if(charm!=null)
            {
                run.gear.Remove(charm);
                battle.s.hp=15;
                battle.Log("Ngọc Phù Hộ Mệnh vỡ: hồi 15 Sinh lực.");
                notice="Ngọc Phù Hộ Mệnh đã vỡ.";
                return;
            }
            run.hp=0;
            End(false);
        }
        /// <summary>
        /// Thắng trận: (1) mang Sinh lực và hạt giống ngẫu nhiên từ trận về lượt chơi, tính hiệu ứng "sau thắng" của đồ (khung 5 Nhịp),
        /// (2) phát thưởng riêng cho từng loại trận: thủ lĩnh, tinh anh hoặc trận thường.
        /// </summary>
        void OnFightWon()
        {
            run.hp=Math.Min(run.maxHp,battle.s.hp);
            run.rng=battle.s.rng;
            run.wins++;
            string itemNote=BeatMode?ItemsV3.AfterWin(data,run,beat):"";
            string noteSuffix=itemNote!=""?" "+itemNote+".":"";   // đoạn ghi chú nối vào cuối thông báo thưởng
            if(bossFight)RewardBossWin(noteSuffix);
            else if(node=="elite")RewardEliteWin(noteSuffix);
            else RewardNormalWin(noteSuffix);
        }
        /// <summary>
        /// Thưởng hạ thủ lĩnh: +65 Bạc (35 có thể tăng nhờ đồ, +30 cố định), tăng Sinh lực tối đa, mở rộng Hành Trang (chế độ cũ),
        /// rồi chọn 1 trong 2 đồ Vàng và 3 lá bài. Hạ thủ lĩnh cuối cùng = thắng cả chuyến đi.
        /// </summary>
        void RewardBossWin(string noteSuffix)
        {
            meta.bosses++;
            SaveMeta();
            if(run.chapter>=data.chapters.Length-1){End(true);return;}
            int bossSilver=BeatMode?ItemsV3.GoldGain(data,run,35,beat):35;
            run.silver+=bossSilver;
            run.silver+=30;
            run.maxHp+=BossMaxHpGain;
            run.hp+=BossMaxHpGain;
            string gridNote=run.expansion<3?" · Hành Trang mở rộng":"";
            if(run.expansion<3)run.expansion++;
            notice="Hạ thủ lĩnh: +"+bossSilver+" Bạc, +30 Bạc, +"+BossMaxHpGain+" Sinh lực tối đa"
                +(BeatMode?" · Balo lớn thêm ở chương sau":gridNote)+"."+noteSuffix;
            rewardTitle="Chiến lợi phẩm thủ lĩnh";
            Offer(Legendary(2),Cards(3));
        }
        /// <summary>
        /// Thưởng hạ tinh anh: 25–35 Bạc + 15, 60% có thêm một chai thuốc, rồi chọn đồ và bài.
        /// Riêng "cao thủ ẩn danh" (sự kiện 14) thì thêm một món Vàng.
        /// </summary>
        void RewardEliteWin(string noteSuffix)
        {
            int silver=25+Roll(11);
            if(BeatMode)silver=ItemsV3.GoldGain(data,run,silver,beat);
            run.silver+=silver;
            run.silver+=15;
            run.elites++;
            bool gotPotion=Roll(100)<60&&Inventory.AddPotion(data,run,Roll(4));
            notice="Hạ tinh anh: +"+silver+" Bạc, +15 Bạc"+(gotPotion?", +1 dược phẩm":"")+"."+noteSuffix;
            rewardTitle="Chiến lợi phẩm tinh anh";
            if(hardElite)
            {
                hardElite=false;
                rewardTitle="Cao thủ ẩn danh tâm phục";
                Offer(Items(3,true),new[]{"item:"+TierItem(4)},Cards(3));
                return;
            }
            Offer(Items(3,true),Cards(3));
        }
        /// <summary>Thưởng trận thường: 12–18 Bạc, 35% có thuốc, chọn 1 trong 3 bài; khung 5 Nhịp có 50% thêm lựa chọn đồ.</summary>
        void RewardNormalWin(string noteSuffix)
        {
            int silver=12+Roll(7)+bonusSilver;
            if(BeatMode)silver=ItemsV3.GoldGain(data,run,silver,beat);
            run.silver+=silver;
            bool gotPotion=Roll(100)<35&&Inventory.AddPotion(data,run,Roll(4));
            notice="Thắng trận: +"+silver+" Bạc"+(gotPotion?", +1 dược phẩm":"")+"."+noteSuffix;
            rewardTitle="Chiến thắng";
            if(BeatMode&&Roll(2)==0)Offer(Items(3,false),Cards(3));
            else Offer(Cards(3));
        }
        /// <summary>
        /// Người chơi chọn một phần thưởng. <paramref name="id"/> có dạng "card:mã", "item:mã", "potion:số", "silver",
        /// hoặc "" (bỏ qua; ở khung 5 Nhịp bỏ qua một nhóm bài được 12 Bạc vì bộ bài gọn thì dễ rút trúng chiêu).
        /// Sau đó: còn nhóm thưởng kế thì hiện nhóm đó, hết thì sang tầng kế (<see cref="Complete"/>).
        /// </summary>
        public void Reward(string id)
        {
            if(id.StartsWith("card:"))run.deck.Add(new Card(id.Substring(5)));
            if(id.StartsWith("item:"))
            {
                var gear=new Gear(id.Substring(5));
                run.gear.Add(gear);
                OnGain(gear);
                notice=data.Item(gear.id).name+(Inventory.AutoPlace(data,run,gear)?" đã vào Hành Trang.":" nằm trong kho chờ xếp.");
            }
            if(id.StartsWith("potion:"))Inventory.AddPotion(data,run,int.Parse(id.Substring(7)));
            if(id=="silver")run.silver+=25;

            bool skippedCards=id==""&&BeatMode&&rewards!=null&&rewards.Length>0&&rewards[0].StartsWith("card:");
            if(skippedCards)
            {
                run.silver+=SkipCardSilver;
                notice="Bỏ qua thẻ: +"+SkipCardSilver+" Bạc (bộ bài gọn rút trúng chiêu dễ hơn).";
            }

            if(rewardGroups.Count>0)rewardGroups.RemoveAt(0);
            if(rewardGroups.Count>0){rewards=rewardGroups[0];return;}
            rewards=new string[0];
            Complete();
        }
        public void SkipRewards(){while(screen=="reward")Reward("");}
        /// <summary>
        /// Hoàn thành nút hiện tại và quay về bản đồ. Vừa xong thủ lĩnh thì sang chương mới (hồi một ít Sinh lực, sinh bản đồ mới),
        /// ngược lại thì xuống tầng kế. Luôn lưu game ở ranh giới này, nên thoát giữa chừng sẽ khôi phục tại đây.
        /// </summary>
        public void Complete()
        {
            if(node=="boss")
            {
                run.chapter++;
                if(BeatMode&&ItemsV3.Count(ItemsV3.Active(data,run),52)>0)ItemsV3.SealRandom(run);
                int heal=Ascension.ChapterHeal(run);
                run.hp=Math.Min(run.maxHp,run.hp+heal);
                Map();
                notice="Qua chương."+(heal>0?" Dưỡng thương +"+heal+" Sinh lực.":"");
            }
            else run.row++;
            node="";
            screen="map";
            Save();
        }
        /// <summary>Giá một lá bài ở cửa hàng: hiếm 55, lá Kiếm/Thủ 35, còn lại 25 Bạc; rồi nhân hệ số độ khó (Ascension).</summary>
        public int CardPrice(string id)
        {
            var card=data.Card(id);
            int basePrice=card.rarity=="rare"?55:card.group=="Kiếm"||card.group=="Thủ"?35:25;
            return Ascension.Price(run,basePrice);
        }
        /// <summary>Giá một món đồ: giá gốc của món nhân hệ số độ khó; đồ 5 Nhịp còn chịu thêm giảm giá của vật phẩm (Túi Gấm Thương Nhân −10%).</summary>
        public int ItemPrice(string id)
        {
            int price=Ascension.Price(run,data.Item(id).price);
            return BeatMode&&ItemsV3.Is(id)?ItemsV3.ShopPrice(data,run,price):price;
        }
        public int ExpandPrice{get{return Ascension.Price(run,40+run.expansion*30);}}
        public int RemovePrice{get{return Ascension.Price(run,40);}}
        public int PotionPackPrice{get{return Ascension.Price(run,25);}}
        // Cửa hàng (15/11): lá bài gộp chung một kệ với vật phẩm. Mỗi ô có ShopCardChance% ra thẻ (tối đa ShopCardMax thẻ), còn lại là vật phẩm.
        public const int ShopCardChance=25,ShopCardMax=2,ShopExtraSlots=3;
        public int ShopGoodsSlots{get{return (BeatMode?ItemsV3.ShopSlots(data,run):3)+ShopExtraSlots;}}
        /// <summary>
        /// Bày hàng lên KỆ CHUNG của cửa hàng (thẻ và đồ trộn lẫn, thẻ chỉ thỉnh thoảng mới có). Các bước:
        ///   1. Số ô = <see cref="ShopGoodsSlots"/>; quay xem có bao nhiêu ô là thẻ (<see cref="RollCardCount"/>).
        ///   2. Lấy đúng số thẻ đó (hàng bán gọi "c"+mã) và lấp phần còn lại bằng đồ (gọi "i"+mã).
        ///   3. Xáo trộn để thẻ không luôn nằm đầu kệ, rồi ghi vào run.shopStock.
        /// </summary>
        void StockGoods()
        {
            int slots=ShopGoodsSlots;
            int cardCount=RollCardCount(slots);
            // Cards(3) luôn ép lá cuối thành Kiếm nếu chưa có; chỉ lấy các lá đầu để thẻ trong shop không bị lệch.
            string[] cards=cardCount>0?Cards(3).Take(cardCount).ToArray():new string[0];
            string[] items=Items(slots-cards.Length,false);
            var goods=cards.Select(c=>"c"+c.Substring(5)).Concat(items.Select(i=>"i"+i.Substring(5))).ToList();   // Substring(5) bỏ tiền tố "card:"/"item:"
            Shuffle(goods);
            run.shopStock.AddRange(goods);
        }
        /// <summary>Quay số thẻ trên kệ: mỗi ô thử một lần với xác suất <see cref="ShopCardChance"/>%, dừng khi đủ <see cref="ShopCardMax"/>.</summary>
        int RollCardCount(int slots)
        {
            int cardCount=0;
            for(int i=0;i<slots;i++)
                if(cardCount<ShopCardMax&&Roll(100)<ShopCardChance)cardCount++;
            return cardCount;
        }
        /// <summary>Xáo trộn danh sách tại chỗ (Fisher–Yates) bằng bộ ngẫu nhiên của lượt chơi, nên cùng seed cho cùng thứ tự.</summary>
        void Shuffle<T>(IList<T> list)
        {
            for(int i=list.Count-1;i>0;i--)
            {
                int j=Roll(i+1);
                T tmp=list[i];list[i]=list[j];list[j]=tmp;
            }
        }
        /// <summary>
        /// Làm mới toàn bộ hàng khi bước vào cửa hàng: kệ chung thẻ + đồ, ba kiếm pháp (khung 5 Nhịp), và đặt lại số lần Đổi hàng.
        /// Hàng lưu trong run.shopStock dưới dạng chuỗi có tiền tố: "c…" thẻ, "i…" đồ, "m…" kiếm pháp.
        /// </summary>
        public void Stock()
        {
            run.shopStock.Clear();
            StockGoods();
            if(BeatMode)StockMoves();
            run.rerolls=0;
        }
        /// <summary>
        /// Đổi hàng (khung 5 Nhịp): trả tiền để thay TOÀN BỘ kệ thẻ + đồ bằng hàng mới (kiếm pháp giữ nguyên).
        /// Giá tăng dần mỗi lần đổi trong cùng một lần ghé. Trả về false nếu không đủ Bạc.
        /// </summary>
        public bool Reroll()
        {
            int price=ItemsV3.RerollPrice(data,run);
            if(!Pay(price))return false;
            run.rerolls++;
            run.shopStock.RemoveAll(x=>x[0]=='i'||x[0]=='c');
            run.shopSold.RemoveAll(x=>x[0]=='i'||x[0]=='c');
            StockGoods();
            notice="Đổi hàng"+(price>0?" · −"+price+" Bạc":" miễn phí")+".";
            return true;
        }
        public int RestHeal{get{return Mathf.RoundToInt(run.maxHp*Ascension.RestShare(run));}}
        public void Rest()
        {
            run.hp=Math.Min(run.maxHp,run.hp+RestHeal);
            Complete();
        }
        public bool Purge(Gear g)
        {
            if(g==null||!data.Item(g.id).Cursed)return false;
            run.gear.Remove(g);
            notice="Đã trừ bỏ "+data.Item(g.id).name+".";
            Complete();
            return true;
        }
        // ---- kiếm pháp are bought with Bạc (shop: 3 offers · mentor: everything, 15% off). Short of money?
        // stake any amount on the wheel: win chance = stake / price × 0.9 (max 90%). Win = learn it, lose = stake gone.
        public bool KnowsMove(MoveDef m){return m.ultimate?run.ultimate==m.id:run.learned.Contains(m.id);}
        // effect value: most effects +8; "accurate" (full pierce) is priced like pierce 1.0 and "dodge" (cancels every enemy's next action) +20
        public static float EffectValue(MoveDef m){return string.IsNullOrEmpty(m.effect)?0:m.effect=="accurate"||m.effect=="dodge"?20:8;}
        public static float MovePower(MoveDef m){return m.damage*1.2f+m.block+m.breakPower*.6f+EffectValue(m)+m.pierce*20;}
        public int MovePrice(MoveDef m,bool mentor=false)
        {
            float v=MovePower(m);
            float p=m.ultimate?140+v*2.6f:30+v*3.2f-(m.slots.Length-2)*8;
            p*=.8f;                       // kiếm pháp should be affordable within a few fights
            if(mentor)p*=.85f;
            return Math.Max(25,(int)(Math.Round(p/5)*5));
        }
        public const float WheelEdge=.9f,WheelMax=.9f;
        public static float WheelChance(int stake,int price){return Mathf.Clamp(stake*WheelEdge/Math.Max(1,price),0f,WheelMax);}
        public List<MoveDef> ShopMoves()
        {
            var ids=run.shopStock.Where(x=>x[0]=='m').Select(x=>x.Substring(1)).ToList();
            if(ids.Count==0&&BeatMode){StockMoves();ids=run.shopStock.Where(x=>x[0]=='m').Select(x=>x.Substring(1)).ToList();}
            return ids.Select(id=>data.moves.FirstOrDefault(m=>m.id==id)).Where(m=>m!=null).ToList();
        }
        /// <summary>
        /// Chọn 3 kiếm pháp để bán: hai cái ngẫu nhiên chưa học; cái thứ ba có 35% là tuyệt kỹ (nếu còn),
        /// không thì lại là một kiếm pháp thường.
        /// </summary>
        void StockMoves()
        {
            var normal=data.moves.Where(m=>!KnowsMove(m)&&!m.ultimate).ToList();
            var ultimates=data.moves.Where(m=>m.ultimate&&!KnowsMove(m)).ToList();
            var picks=new List<MoveDef>();
            for(int i=0;i<2&&normal.Count>0;i++)
            {
                var move=normal[Roll(normal.Count)];
                picks.Add(move);
                normal.Remove(move);
            }
            if(ultimates.Count>0&&Roll(100)<35)picks.Add(ultimates[Roll(ultimates.Count)]);
            else if(normal.Count>0)picks.Add(normal[Roll(normal.Count)]);
            run.shopStock.AddRange(picks.Select(m=>"m"+m.id));
        }
        void LearnFree(MoveDef m){if(m.ultimate)run.ultimate=m.id;else if(!run.learned.Contains(m.id))run.learned.Add(m.id);}
        /// <summary>Mua (học) một kiếm pháp bằng Bạc. Ở cửa hàng thì đánh dấu đã bán; ở thầy kiếm thì không (thầy dạy hết).</summary>
        public bool BuyMove(string id,bool mentor)
        {
            var move=data.Move(id);
            if(KnowsMove(move))return false;
            int price=MovePrice(move,mentor);
            if(!Pay(price))return false;
            if(BeatMode)ItemsV3.OnSpend(data,run,price);
            LearnFree(move);
            if(!mentor)run.shopSold.Add("m"+id);
            notice="Đã học "+move.name+" (−"+price+" Bạc).";
            Save();
            return true;
        }
        /// <summary>
        /// "Vòng quay": thiếu Bạc thì đặt cược một khoản bất kỳ để thử học kiếm pháp. Xác suất thắng = cược ÷ giá × 0,9 (tối đa 90%).
        /// Thắng thì học được; thua thì mất khoản cược. <paramref name="roll"/> ra một số trong [0,1) để giao diện đặt kim quay đúng chỗ;
        /// thắng khi roll &lt; chance.
        /// </summary>
        public bool Gamble(string id,bool mentor,int stake,out float roll,out float chance)
        {
            var move=data.Move(id);
            int price=MovePrice(move,mentor);
            roll=1;
            chance=WheelChance(stake,price);
            if(KnowsMove(move)||stake<1||stake>run.silver)return false;
            run.silver-=stake;
            if(BeatMode)ItemsV3.OnSpend(data,run,stake);
            roll=Roll(100000)/100000f;
            bool win=roll<chance;
            if(win)
            {
                LearnFree(move);
                if(!mentor)run.shopSold.Add("m"+id);
                notice="Vòng quay trúng! Lĩnh hội "+move.name+" với "+stake+" Bạc.";
            }
            else notice="Vòng quay trượt: mất "+stake+" Bạc.";
            Save();
            return win;
        }
        public bool Learn(string id)
        {
            var m=data.Move(id);
            int cost=m.ultimate?2:1;
            if(run.pages<cost||(m.ultimate?run.ultimate==id:run.learned.Contains(id)))return false;
            run.pages-=cost;
            if(m.ultimate)run.ultimate=id;else run.learned.Add(id);
            notice="Đã học "+m.name+".";
            return true;
        }
        // ------------------------------------------------------------------ events
        public const int EventCount=19;
        // Bước 1 (04/11): 5 Nhịp +10 Sinh lực tối đa mỗi thủ lĩnh (máu quái tăng 7–12 lần qua 5 chương, +5 là quá ít); chế độ cũ giữ +5
        public static int BossMaxHpGain{get{return BeatMode?10:5;}}
        public bool hardElite; // event 14: the hidden master fights at +50% HP and drops an extra gold-tier item
        static readonly int[][] EventChapters=
        {
            new[]{0,1,2,3,4},new[]{0,1,2,3,4},new[]{0,1,2},new[]{0,1,2,3,4},new[]{1,2,3,4},new[]{0,1,2},
            new[]{2,3},new[]{1,3,4},new[]{0,1,2,3,4},new[]{1,2,3,4},new[]{0,1},
            // high-risk events (playtest: events repeated too often)
            new[]{0,1,2,3,4},new[]{1,2,3,4},new[]{2,3,4},new[]{1,2,3,4},new[]{0,1,2,3,4},new[]{0,1,2,3,4},new[]{1,2,3,4},new[]{0,1,2,3,4}
        };
        int NextEvent()
        {
            var pool=Enumerable.Range(0,EventCount).Where(i=>EventChapters[i].Contains(run.chapter)).ToList();
            var fresh=pool.Where(i=>!run.seenEvents.Contains(i.ToString())).ToList();
            int pick=Pick(fresh.Count>0?fresh:pool);
            run.seenEvents.Add(pick.ToString());
            return pick;
        }
        Gear Tradeable()
        {
            var list=run.gear.Where(g=>{var it=data.Item(g.id);return it.tag!="sword"&&!it.Cursed&&it.rarity!="legendary";}).ToList();
            return list.Count==0?null:list[0];
        }
        // ---- event wheels: chance events show a wheel; the roll is drawn here so the UI can land the needle on it
        public float lastRoll;
        public class Seg{public float p;public string label;public int mood;public Seg(float p,string l,int m){this.p=p;label=l;mood=m;}} // mood: 1 good, 0 mixed, -1 bad
        public static Seg[] EventWheel(int i)
        {
            switch(i)
            {
                case 11:return new[]{new Seg(.5f,"+60 Bạc",1),new Seg(.5f,"−40 Bạc",-1)};
                case 12:return new[]{new Seg(.5f,"Vật phẩm Vàng",1),new Seg(.5f,"−20 Sinh lực",-1)};
                case 15:return new[]{new Seg(.5f,"+10 Sinh lực tối đa",1),new Seg(.5f,"−12 Sinh lực tối đa",-1)};
                case 16:return new[]{new Seg(1/3f,"+45 Bạc",1),new Seg(1/3f,"Vật phẩm Cam",0),new Seg(1/3f,"−15 Sinh lực",-1)};
                case 18:return new[]{new Seg(.5f,"Nâng cấp 3 thẻ",1),new Seg(.5f,"Mất 1 thẻ",-1)};
            }
            return null;
        }
        int WheelPick(int ev)
        {
            var segs=EventWheel(ev);lastRoll=Roll(100000)/100000f;float acc=0;
            for(int k=0;k<segs.Length;k++){acc+=segs[k].p;if(lastRoll<acc)return k;}
            return segs.Length-1;
        }
        public bool EventCan(int index,bool accept)
        {
            if(!accept)return true;
            if(index==1)return run.potions[0]>0;
            if(index==8)return run.silver>=25;
            if(index==9)return BeatMode?Offering()!=null:Tradeable()!=null&&ItemPool("rare").Count>0;
            if(index==11)return run.silver>=40;
            if(index==16)return run.silver>=20;
            if(index==17)return Offering()!=null;
            if(index==18)return run.deck.Count>12;
            return true;
        }
        Gear Offering(){return run.gear.Where(g=>ItemsV3.Is(g.id)).OrderBy(g=>data.Item(g.id).price).FirstOrDefault()??(BeatMode?null:Tradeable());}
        // one random item of a given tier (5-beat catalogue) or a classic fallback
        string TierItem(int t)
        {
            if(BeatMode)
            {
                var pool=ItemsV3.All.Where(v=>v.tier==Math.Min(6,t)&&!(v.n==61&&Owns(ItemsV3.Id(61)))).ToList();
                return ItemsV3.Id(Pick(pool).n);
            }
            var cl=ItemPool(t>=4?"legendary":t>=2?"rare":"common");
            if(cl.Count==0)cl=ItemPool("common","rare");
            return cl.Count==0?"":Pick(cl);
        }
        string GiveTier(int t)
        {
            string id=TierItem(t);if(id=="")return "";
            var g=new Gear(id);run.gear.Add(g);OnGain(g);
            return data.Item(id).name+(Inventory.AutoPlace(data,run,g)?"":" (vào kho)");
        }
        void GainItem(string id,string fallback)
        {
            if(Owns(id)){notice=fallback;return;}
            var g=new Gear(id);run.gear.Add(g);Inventory.AutoPlace(data,run,g);
        }
        public void Event(bool accept)
        {
            if(!EventCan(eventIndex,accept))return;
            switch(eventIndex)
            {
                case 0:if(accept){run.escort=true;run.silver+=30;notice="Hộ tống thương đội: +30 Bạc, trận thường kế có thêm địch.";}
                    else{run.silver+=20;notice="Nhận 20 Bạc chỉ đường.";}
                    break;
                case 1:if(accept&&BeatMode){run.potions[0]--;if(Owns(ItemsV3.Id(11))){run.silver+=30;notice="Đệ tử đền ơn 30 Bạc.";}else{GainItem(ItemsV3.Id(11),"");notice="Đổi một Kim Sang Dược lấy Hộ Uyển Da.";}}
                    else if(accept){run.potions[0]--;if(Owns("belt")){run.silver+=30;notice="Đệ tử đền ơn 30 Bạc.";}else{GainItem("belt","");notice="Đổi một Kim Sang Dược lấy Hồi Phong Đai.";}}
                    else{run.hp=Math.Min(run.maxHp,run.hp+5);notice="Nghỉ cùng thương khách, +5 Sinh lực.";}
                    break;
                case 2:if(accept){if(!run.learned.Contains("mai"))run.learned.Add("mai");run.deck.Add(new Card("hoi"));notice="Lĩnh hội Mai Ảnh; nhận Hồi Kiếm.";}
                    else{run.silver+=15;notice="Nhận 15 Bạc.";}
                    break;
                case 3:if(accept){run.hp=Math.Max(1,run.hp-7);run.silver+=30;notice="Phá vòng vây, -7 Sinh lực, +30 Bạc.";}
                    else{run.silver+=12;notice="Thu bằng chứng và 12 Bạc.";}
                    break;
                case 4:if(accept){node="elite";bossFight=false;Fight(new[]{Pick(Chapter.elite.Split('|'))});return;}
                    else{run.hp=Math.Min(run.maxHp,run.hp+8);notice="Cao nhân chỉ cách điều tức: +8 Sinh lực.";}
                    break;
                case 5:if(accept)
                    {
                        var plain=run.deck.Where(c=>!c.upgraded).ToList();
                        for(int i=0;i<2&&plain.Count>0;i++){var c=Pick(plain);c.upgraded=true;plain.Remove(c);}
                        run.hp=Math.Max(1,run.hp-8);notice="Rèn kiếm suốt đêm: nâng cấp 2 thẻ, -8 Sinh lực.";
                    }
                    else{run.silver+=15;notice="Bán sắt vụn: +15 Bạc.";}
                    break;
                case 6:if(accept&&BeatMode){run.maxHp=Math.Max(30,run.maxHp-6);run.hp=Math.Min(run.hp,run.maxHp);if(Owns(ItemsV3.Id(35))){run.silver+=40;notice="Đã có Tử Chiến Kỳ: máu thề đổi lấy 40 Bạc, −6 Sinh lực tối đa.";}else{GainItem(ItemsV3.Id(35),"");notice="Ký huyết khế: nhận Tử Chiến Kỳ, −6 Sinh lực tối đa.";}}
                    else if(accept){GainItem("bloodpill","Đã có Huyết Khế. Nhận 20 Bạc.");if(notice=="")notice="Ký huyết khế: nhận Huyết Khế Kiếm Hoàn.";else run.silver+=20;}
                    else{run.hp=Math.Min(run.maxHp,run.hp+6);notice="Rời đi, điều tức +6 Sinh lực.";}
                    break;
                case 7:if(accept&&BeatMode){run.maxHp=Math.Max(30,run.maxHp-8);run.hp=Math.Min(run.hp,run.maxHp);if(Owns(ItemsV3.Id(51)))notice="Mắt đá đã nhận chủ. −8 Sinh lực tối đa, không được gì thêm.";else{GainItem(ItemsV3.Id(51),"");notice="Ma Nhãn mở: nhận Vô Ảnh Bộ, −8 Sinh lực tối đa.";}}
                    else if(accept){GainItem("eye","Đã có Ma Nhãn. Nhận 15 Bạc.");if(notice=="")notice="Nhận Ma Nhãn Thạch.";else run.silver+=15;}
                    else{run.silver+=15;notice="Chép lại bia đá: +15 Bạc.";}
                    break;
                case 8:if(accept){run.silver-=25;run.maxHp+=5;run.hp=Math.Min(run.maxHp,run.hp+5);notice="Tắm linh tuyền: +5 Sinh lực tối đa.";}
                    else{run.hp=Math.Min(run.maxHp,run.hp+10);notice="Uống nước suối: +10 Sinh lực.";}
                    break;
                case 9:if(accept&&BeatMode)
                    {
                        var old=Offering();int t=ItemsV3.TierOf(data.Item(old.id));run.gear.Remove(old);
                        notice="Đổi "+data.Item(old.id).name+" lấy "+GiveTier(Math.Min(6,t+1))+".";
                    }
                    else if(accept)
                    {
                        var old=Tradeable();var neu=Pick(ItemPool("rare"));
                        run.gear.Remove(old);var g=new Gear(neu);run.gear.Add(g);Inventory.AutoPlace(data,run,g);
                        notice="Đổi "+data.Item(old.id).name+" lấy "+data.Item(neu).name+".";
                    }
                    else{run.silver+=15;notice="Bán lại vài món lặt vặt: +15 Bạc.";}
                    break;
                case 11:if(accept){if(WheelPick(11)==0){run.silver+=60;notice="Thắng bạc! Cược 40 được 100: +60 Bạc.";}else{run.silver-=40;notice="Trắng tay: mất 40 Bạc.";}}
                    else notice="Rời sòng bạc.";
                    break;
                case 12:if(accept){if(WheelPick(12)==0)notice="Vớt được thần binh: "+GiveTier(4)+".";else{run.hp=Math.Max(1,run.hp-20);notice="Nước băng cắt da: −20 Sinh lực, chỉ vớt được "+GiveTier(0)+".";}}
                    else{run.silver+=10;notice="Nhặt vài đồng rơi bên hồ: +10 Bạc.";}
                    break;
                case 13:if(accept){run.maxHp=Math.Max(30,run.maxHp-10);run.hp=Math.Min(run.hp,run.maxHp);notice="Ma kiếm uống máu: −10 Sinh lực tối đa, nhận "+GiveTier(5)+".";}
                    else{run.silver+=15;notice="Phong ấn ma kiếm: +15 Bạc.";}
                    break;
                case 14:if(accept){node="elite";bossFight=false;hardElite=true;Fight(new[]{Pick(Chapter.elite.Split('|'))});return;}
                    else{run.hp=Math.Min(run.maxHp,run.hp+6);notice="Kính cẩn lui bước: +6 Sinh lực.";}
                    break;
                case 15:if(accept){if(WheelPick(15)==0){run.maxHp+=10;run.hp=Math.Min(run.maxHp,run.hp+10);notice="Đan thành: +10 Sinh lực tối đa.";}else{run.maxHp=Math.Max(30,run.maxHp-12);run.hp=Math.Min(run.hp,run.maxHp);notice="Đan nổ lò: −12 Sinh lực tối đa.";}}
                    else{run.hp=Math.Min(run.maxHp,run.hp+8);notice="Hơ tay bên lò: +8 Sinh lực.";}
                    break;
                case 16:if(accept){run.silver-=20;int k=WheelPick(16);if(k==0){run.silver+=45;notice="Quẻ Thiên Hỏa: +45 Bạc.";}else if(k==1)notice="Quẻ Phong Lôi: nhận "+GiveTier(3)+".";else{run.hp=Math.Max(1,run.hp-15);notice="Quẻ hung: vấp đá giữa đường, −15 Sinh lực.";}}
                    else notice="Không xem quẻ.";
                    break;
                case 17:if(accept){var off=Offering();int t=BeatMode?ItemsV3.TierOf(data.Item(off.id)):1;run.gear.Remove(off);notice="Hiến "+data.Item(off.id).name+", thần miếu ban "+GiveTier(Math.Min(6,Math.Max(0,t)+1+Roll(2)))+".";}
                    else{run.silver+=12;notice="Thắp nhang rồi đi: +12 Bạc.";}
                    break;
                case 18:if(accept){if(WheelPick(18)==0){var plain=run.deck.Where(c=>!c.upgraded).ToList();int n=0;for(;n<3&&plain.Count>0;n++){var c=Pick(plain);c.upgraded=true;plain.Remove(c);}notice="Thắng ván cờ: nâng cấp "+n+" thẻ.";}else{var lost=Pick(run.deck);run.deck.Remove(lost);notice="Thua ván cờ: mất thẻ "+data.Card(lost.id).name+".";}}
                    else{run.silver+=10;notice="Xem cờ rồi đi: +10 Bạc.";}
                    break;
                case 10:if(accept){node="combat";bossFight=false;bonusSilver=20;Fight(Pick(Chapter.hard).Split('+'));return;}
                    else{notice=Inventory.AddPotion(data,run,3)?"Nhận 1 Giải Độc Đan.":"Túi thuốc đầy. Nhận 10 Bạc.";if(notice.StartsWith("Túi"))run.silver+=10;}
                    break;
            }
            Complete();
        }
        public void End(bool victory)
        {
            run.active=false;
            meta.runs++;
            if(victory)
            {
                meta.victories++;
                if(run.balance!=null&&run.balance.id!="easy"&&run.ascension>=meta.ascension&&meta.ascension<Ascension.Max)meta.ascension++;
            }
            SaveMeta();
            if(File.Exists(SavePath))File.Delete(SavePath);
            outcome=victory?"KIẾM LỘ VIÊN THÀNH":"KIẾM CHƯA TẬN Ý";
            screen="end";
        }
        // ------------------------------------------------------------------ Học Kiếm (tutorial)
        public Tutorial tutorial;
        public void StartTutorial()
        {
            tutorial=new Tutorial();
            ForceBeat=true;
            run=new Run{seed=7,rng=7,balance=data.balance.profiles.First(p=>p.id=="normal").Copy(),layout=2,active=false};
            run.deck=new[]{"hoanh","hoanh","truc","truc","thuong","diem","ha","tan","thoai","thoai","bo","gat","gat","hoi","dieu","dieu"}.Select(x=>new Card(x)).ToList();
            run.gear.Clear();
            node="combat";bossFight=false;hardElite=false;bonusSilver=0;fightNote="";notice="";
            battle=new CombatEngine(data,run,CombatEngine.Start(data,run,new[]{Tutorial.Foe}));
            beat=new BeatEngine(data,run,battle.s){ScriptHand=Tutorial.Hand,ScriptHits=Tutorial.Hits};
            beat.Begin();
            foreach(var e in battle.s.enemies){e.maxHp=e.hp=Tutorial.FoeHp;}
            beat.Log("Học Kiếm: luyện với "+data.Enemy(Tutorial.Foe).name+". Làm theo khung hướng dẫn.");
            screen="combat";
        }
        public void QuitTutorial()
        {
            if(tutorial==null&&!ForceBeat)return;
            tutorial=null;ForceBeat=false;
            if(run!=null&&!run.active){run=null;battle=null;beat=null;}
        }
        /// <summary>Trừ n Bạc. Không đủ thì không trừ gì, báo "Không đủ Bạc." và trả về false.</summary>
        public bool Pay(int n)
        {
            if(run.silver<n)
            {
                notice="Không đủ Bạc.";
                return false;
            }
            run.silver-=n;
            return true;
        }
        /// <summary>
        /// Mua một món ở cửa hàng. <paramref name="id"/> là mã trong kệ ("c…", "i…", "m…") để đánh dấu đã bán;
        /// <paramref name="action"/> là việc thực sự nhận hàng (thêm bài vào bộ bài, đồ vào balo...). Thứ tự: chưa bán? → đủ Bạc? →
        /// trừ Bạc → đánh dấu đã bán → nhận hàng. Trả về true nếu mua được.
        /// </summary>
        public bool Buy(string id,int cost,Action action)
        {
            if(run.shopSold.Contains(id))return false;
            if(!Pay(cost))return false;
            if(BeatMode)ItemsV3.OnSpend(data,run,cost);
            run.shopSold.Add(id);
            action();
            notice="Đã mua. Còn "+run.silver+" Bạc.";
            return true;
        }
    }

    // Học Kiếm (07/11): one scripted sparring fight that teaches the 5-beat frame step by step. Turns 1–4 have a fixed
    // hand and fixed enemy blows; from turn 5 the fight is a normal one until the sparring partner falls.
    public class Tutorial
    {
        public const string Foe="bandit";
        public const int FoeHp=100,ScriptedTurns=4;
        public class Step
        {
            public int turn;public string title,text,focus;
            public bool manual,exec,free;                          // manual: "Tiếp" button · exec: wait for Xuất Chiêu · free: info, hides on "Đã hiểu"
            public Func<BeatEngine,BeatEngine.Outcome,bool> done;  // action steps: advance once true
        }
        public int index;public bool won,hidden;
        public readonly List<Step> steps=new List<Step>();
        public Step Current{get{return index<steps.Count?steps[index]:null;}}
        static readonly string[][] hands=
        {
            new[]{"truc","gat","hoanh","thoai","truc","dieu","tan"},
            new[]{"tan","truc","thoai","gat","diem","hoi","dieu"},
            new[]{"thoai","gat","truc","diem","hoanh","tan","hoi"},
            new[]{"dieu","kiemkhi","kiemkhi","tan","truc","gat","ha"},
        };
        static readonly int[][] blows={new[]{2,7},new[]{4,9},new[]{1,8,4,7},new[]{5,9}}; // beat, damage pairs
        public static string[] Hand(int turn){return turn>=1&&turn<=ScriptedTurns?hands[turn-1]:null;}
        public static List<BeatHit> Hits(int turn)
        {
            if(turn<1||turn>ScriptedTurns)return null;
            var b=blows[turn-1];var list=new List<BeatHit>();
            for(int i=0;i+1<b.Length;i+=2)list.Add(new BeatHit{enemy=0,beat=b[i],damage=b[i+1],kind="attack",name=b[i+1]>=9?"Đoản kiếm":"Áp sát"});
            return list;
        }
        // a blow on this beat is fully read: dodged, fully blocked, or cancelled by Thất Thế
        public static bool Defended(BeatEngine.Outcome o,int beat){return o!=null&&o.events.Any(e=>e.beat==beat&&(e.kind=="block"||e.kind=="dodge"||e.kind=="cancel"));}
        static int Swords(BeatEngine b){return b.plan.Count(p=>p.card!=null&&b.Stat(p.card).dmg>0);}
        Step S(int turn,string focus,string title,string text){var st=new Step{turn=turn,focus=focus,title=title,text=text,manual=true};steps.Add(st);return st;}
        Step Do(int turn,string focus,string title,string text,Func<BeatEngine,BeatEngine.Outcome,bool> done){var st=new Step{turn=turn,focus=focus,title=title,text=text,done=done};steps.Add(st);return st;}
        Step Go(int turn,string text){var st=new Step{turn=turn,focus="exec",title="Xuất Chiêu",text=text,exec=true};steps.Add(st);return st;}
        public Tutorial()
        {
            // turn 1 · read the enemy, defend on its beat, strike on free beats
            S(1,"timeline","Khung 5 Nhịp","Mỗi lượt diễn ra trong 5 Nhịp, chạy từ trái sang phải. Hàng trên là đòn của địch, hàng dưới là chỗ bạn đặt lá bài.");
            S(1,"beat2","Đọc đòn địch","Hắc Y Võ Giả sẽ chém <b>7 sát thương ở Nhịp 2</b>. Đòn địch luôn hiện trước, nên bạn biết chính xác phải thủ ở đâu.");
            Do(1,"beat2","Thủ đúng nhịp","Kéo lá <b>Gạt Kiếm</b> (Thủ, đỡ 7) thả vào <b>Nhịp 2</b>. Vòng sau ấn địch chuyển <color=#7CE08A>xanh</color> nghĩa là đỡ trọn.",(b,o)=>Defended(o,2));
            Do(1,"timeline","Đánh ở nhịp trống","Kéo <b>Trực Thứ</b> và <b>Hoành Trảm</b> (chiếm 2 nhịp) vào các nhịp còn trống. Nhịp nào để trống là đứng yên.",(b,o)=>Swords(b)>=2);
            S(1,"forecast","Xem trước kết quả","Dòng <b>Dự kiến</b> cho biết lượt này bạn gây bao nhiêu và nhận bao nhiêu. Muốn đổi ý thì bấm vào lá trên khung để gỡ nó về tay.");
            Go(1,"Bấm <b>XUẤT CHIÊU</b> (hoặc Enter) để chạy hết 5 nhịp.");
            // turn 2 · kiếm pháp
            S(2,"move","Kiếm pháp","Đặt các lá <b>liền nhau, đúng thứ tự</b> sẽ thành kiếm pháp, nổ ở lá cuối với sát thương thưởng. Bạn đã học <b>Thanh Phong Nhập Cốc</b>: Tấn Bộ → Trực Thứ.");
            Do(2,"timeline","Ghép Thanh Phong","Đặt <b>Tấn Bộ</b> vào Nhịp 1, rồi <b>Trực Thứ</b> ngay sau ở Nhịp 2. Khung phía trên khung nhịp sẽ hiện tên chiêu.",(b,o)=>b.Moves().Any(m=>m.move.id=="thanh"));
            Do(2,"beat4","Đừng quên thủ","Địch chém <b>9 ở Nhịp 4</b>. Đặt <b>Thoái Bộ</b> (Né) vào Nhịp 4 để né trọn đòn.",(b,o)=>Defended(o,4));
            Go(2,"Nhịp còn trống thì thêm Điểm Kiếm hoặc Hồi Kiếm. Xong thì bấm <b>XUẤT CHIÊU</b>.");
            // turn 3 · Kiếm Ý
            S(3,"yi","Kiếm Ý","Mỗi lần <b>né bằng lá né</b>, <b>đỡ trọn</b>, hoặc <b>trần đòn mà vẫn sống</b>, bạn nhận 1 Kiếm Ý (tối đa 5). Kiếm pháp gây sát thương kế tiếp được <b>+15% mỗi điểm</b>, rồi tiêu hết.");
            Do(3,"timeline","Thủ cả hai đòn","Địch đánh ở <b>Nhịp 1</b> và <b>Nhịp 4</b>. Thủ cả hai (Thoái Bộ, Gạt Kiếm) để nhận thêm 2 Kiếm Ý: số xanh hiện cạnh hạt Kiếm Ý.",(b,o)=>Defended(o,1)&&Defended(o,4));
            Go(3,"Lấp nhịp trống bằng lá kiếm, rồi bấm <b>XUẤT CHIÊU</b>.");
            // turn 4 · Nội Lực
            S(4,"qi","Nội Lực","Vòng vàng là <b>Nội Lực</b>, đầy lại mỗi lượt. <b>Lá vàng</b> (khung vàng) không ghi số ở góc: luôn chiếm <b>1 Nhịp</b> và tốn <b>1 Nội Lực</b>. <b>Kiếm Khí</b> đánh 9 và xuyên giáp. <b>Điều Tức</b> tốn 1 nhưng cộng 2 (lời 1).");
            Do(4,"hand","Dùng Kiếm Khí","Đặt <b>cả 2 lá Kiếm Khí</b> lên khung. Vòng Nội Lực trừ dần theo lá bạn đặt.",(b,o)=>b.plan.Count(p=>p.card!=null&&p.card.id=="kiemkhi")>=2);
            Go(4,"Địch chém <b>9 ở Nhịp 5</b>: thủ ở đó. Rồi bấm <b>XUẤT CHIÊU</b>.");
            // from turn 5 · free play
            steps.Add(new Step{turn=5,focus="",title="Tự đánh",text="Từ giờ tay bài và đòn địch là ngẫu nhiên như trận thật. Hạ Hắc Y Võ Giả để hoàn thành Học Kiếm.",free=true});
        }
        // skip action steps already satisfied (e.g. the player placed the card before reading the hint)
        public void Update(BeatEngine b,BeatEngine.Outcome o)
        {
            while(Current!=null&&Current.turn<b.turn)index++;
            while(Current!=null&&Current.done!=null&&Current.done(b,o))index++;
        }
        public void Next(){if(Current!=null&&!Current.exec)index++;}
        public bool CanExecute(BeatEngine b){var c=Current;return c==null||c.exec||c.free||c.turn>b.turn;}
        public void Executed(int turn){while(Current!=null&&Current.turn<=turn)index++;hidden=false;}
    }
}
