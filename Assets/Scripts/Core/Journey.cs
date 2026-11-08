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
            catch
            {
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
        public void New(int seed=0)
        {
            QuitTutorial();
            if(seed==0)seed=(int)(DateTime.UtcNow.Ticks&0x7fffffff);
            if(seed==0)seed=12345;
            run=new Run
            {
                seed=seed,rng=seed,balance=data.balance.profiles.First(p=>p.id==difficulty).Copy(),layout=2,
                ascension=Math.Max(0,Math.Min(ascension,meta.ascension))
            }
            ;
            string[] ids=
            {
                "hoanh","hoanh","truc","truc","thuong","diem","tan","tan","thoai","thoai","bo","gat","gat","hoi","dieu","dieu"
            }
            ;
            run.deck=ids.Select(x=>new Card(x)).ToList();
            if(BeatMode)run.deck[6].id="ha"; // 5-beat starter: one more strike · fix L5 (03/11): Hoành Bộ stays — the starting ultimate Ngũ Phong (and Liên Hoa, Phá Vân) need it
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
                run.learned.Add("trieu");
                run.pack="Triều Dương Sơ Tức";
            }
            if(run.ascension>=5)run.potions[1]=0;
            if(BeatMode)run.gear.Add(new Gear(ItemsV3.Id(1),0,0)); // Kiếm Gỗ Luyện Tập: the 5-beat backpack starts almost empty
            else
            {
                run.gear.Add(new Gear("sword",1,1));
                run.gear.Add(new Gear("tassel",1,0));
                run.gear.Add(new Gear("jade",2,0));
                run.gear.Add(new Gear("mirror",2,1));
            }
            Map();
            screen="map";
            notice="Hạ sơn. Chuẩn bị hành trang trước khi chọn đường.";
            Save();
        }
        int Roll(int n){return Dice.Next(ref run.rng,Math.Max(1,n));}
        T Pick<T>(IList<T> list){return list[Roll(list.Count)];}
        // Fixed floors pace each chapter; free floors are weighted and constrained.
        public string[] Template(int rows,out int shopRow)
        {
            var f=new string[rows];
            f[0]="combat";f[rows-1]="boss";f[rows-2]="rest";
            if(rows<=6){f[2]="elite";f[3]="treasure";shopRow=1;}
            else if(rows<=8){f[4]="treasure";shopRow=5;}
            else{f[rows/2]="treasure";shopRow=rows/2-1;}
            return f;
        }
        string FreeNode(int row,int rows,bool eliteTaken)
        {
            var kinds=new List<string>();var weights=new List<int>();
            Action<string,int> Add=(k,w)=>{kinds.Add(k);weights.Add(w);};
            Add("combat",45);Add("event",22);Add("shop",6);
            if(row>=3&&!eliteTaken)Add("elite",Ascension.EliteWeight(run));
            if(row>=3&&row<rows-3)Add("rest",10);
            if(row>=2)Add("mentor",BeatMode?14:5); // mentor = the big kiếm pháp shop
            int roll=Roll(weights.Sum());
            for(int i=0;i<kinds.Count;i++){if(roll<weights[i])return kinds[i];roll-=weights[i];}
            return "combat";
        }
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
                bool elite=false;
                var line=new string[Lanes];
                for(int lane=0;lane<Lanes;lane++)
                {
                    string kind=fixedRows[row];
                    if(kind==null)
                    {
                        kind=row==shopRow&&(lane==1||lane==2)?"shop":FreeNode(row,rows,elite);
                        if(kind=="elite")elite=true;
                    }
                    line[lane]=kind;
                }
                if(fixedRows[row]==null&&line.All(k=>k==line[0]))line[0]=line[0]=="event"?"combat":"event";
                run.route.AddRange(line);
            }
            // At least two elites per chapter (outside the short finale), one per row so every elite stays avoidable.
            int need=rows>6?2:0;
            for(int tries=0;tries<40&&run.route.Count(k=>k=="elite")<need;tries++)
            {
                int row=3+Roll(rows-6),lane=Roll(Lanes);
                if(fixedRows[row]!=null||row==shopRow)continue;
                if(Enumerable.Range(0,Lanes).Any(l=>run.route[row*Lanes+l]=="elite"))continue;
                run.route[row*Lanes+lane]="elite";
            }
            GenEdges();
        }
        public string Node(int row,int lane){return run.route[row*Lanes+lane];}
        // Non-crossing links: every node keeps its straight link; each neighbour pair gets at most one diagonal.
        public void GenEdges()
        {
            int rows=Rows,shopRow;
            Template(rows,out shopRow);
            run.diag.Clear();
            for(int r=0;r<rows;r++)
            {
                var d=new int[Lanes-1];
                if(r<rows-1)
                {
                    for(int p=0;p<Lanes-1;p++){int roll=Roll(10);d[p]=roll<3?0:roll<6?1:2;}
                    // the next floor's shop must be reachable from every lane
                    if(r+1==shopRow&&!MergedRow(r+1)){d[0]=1;d[Lanes-2]=2;}
                    // a node facing an elite straight ahead gets a side exit, so elites stay optional
                    for(int a=0;a<Lanes&&!MergedRow(r+1);a++)
                    {
                        if(Node(r+1,a)!="elite")continue;
                        bool left=a>0&&d[a-1]==2,right=a<Lanes-1&&d[a]==1;
                        if(left||right)continue;
                        if(a<Lanes-1)d[a]=1;else d[a-1]=2;
                    }
                }
                run.diag.AddRange(d);
            }
        }
        public bool Edge(int row,int a,int b)
        {
            if(a==b)return true;
            if(run.diag.Count<(row+1)*(Lanes-1))return Math.Abs(a-b)<=1;
            if(b==a+1)return run.diag[row*(Lanes-1)+a]==1;
            if(b==a-1)return run.diag[row*(Lanes-1)+b]==2;
            return false;
        }
        public bool MergedRow(int row)
        {
            if(run==null||row<0||(row+1)*Lanes>run.route.Count)return false;
            for(int l=1;l<Lanes;l++)if(run.route[row*Lanes+l]!=run.route[row*Lanes])return false;
            return true;
        }
        public bool CanEnter(int row,int lane)
        {
            return run!=null&&row>=0&&row<Rows&&lane>=0&&lane<Lanes&&row==run.row
                &&(row==0||MergedRow(row)||MergedRow(row-1)||Edge(row-1,run.lane,lane));
        }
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
                var ch=Chapter;
                bossFight=node=="boss";
                var ids=new List<string>();
                if(bossFight)ids.Add(ch.boss);
                else if(node=="elite")ids.Add(Pick(ch.elite.Split('|')));
                else
                {
                    var pool=run.combats<3?ch.easy:ch.hard;
                    ids.AddRange(Pick(pool).Split('+'));
                    run.combats++;
                    if(run.escort)
                    {
                        ids.Add(Pick(ch.easy).Split('+')[0]);
                        run.escort=false;
                    }
                }
                Fight(ids);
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
                screen=node;
                if(node=="event")eventIndex=NextEvent();
            }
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
        public string[] Cards(int n)
        {
            // Common and starter cards are twice as likely as rare ones.
            var pool=data.cards.Where(c=>BeatMode||!BeatEngine.BeatOnly(c.id)).SelectMany(c=>c.rarity=="rare"?new[]{c.id}:new[]{c.id,c.id}).ToList();
            if(BeatMode)
            {
                // playtest: too many Bộ/Thủ offers — sword and qi cards are weighted up, heavy multi-beat cards appear more
                pool=new List<string>();
                foreach(var c in data.cards)
                {
                    int w=c.group=="Kiếm"?4:c.group=="Khí"?2:1;
                    if(BeatEngine.BeatOnly(c.id))w=3;
                    for(int k=0;k<w;k++)pool.Add(c.id);
                }
            }
            var list=new List<string>();
            while(list.Count<n&&pool.Count>0){var c=Pick(pool);pool.RemoveAll(x=>x==c);list.Add("card:"+c);}
            if(BeatMode&&list.Count>0&&!list.Any(x=>data.Card(x.Substring(5)).group=="Kiếm"))
            {
                var swords=data.cards.Where(c=>c.group=="Kiếm").Select(c=>c.id).ToList();
                list[list.Count-1]="card:"+Pick(swords); // always at least one attack card on offer
            }
            return list.ToArray();
        }
        List<string> ItemPool(params string[] rarities)
        {
            bool swordFull=Inventory.Swords(data,run)>=2;
            return data.items.Where(i=>rarities.Contains(i.rarity)&&!Owns(i.id)&&!(swordFull&&i.tag=="sword")).Select(i=>i.id).ToList();
        }
        // 5-beat frame: roll from the 66-item catalogue by chapter drop table; bump raises the tier (elite +1, boss +2).
        public string[] V3Items(int n,int bump)
        {
            var w=ItemsV3.Drop[Mathf.Clamp(run.chapter,0,4)];
            var list=new List<string>();int guard=0;
            while(list.Count<n&&guard++<200)
            {
                int tot=w.Sum(),k=Roll(tot),t=0;
                while(k>=w[t]){k-=w[t];t++;}
                t=Math.Min(6,t+bump);
                var pool=ItemsV3.All.Where(v=>v.tier==t&&!list.Contains(ItemsV3.Id(v.n))&&!(v.n==61&&Owns(ItemsV3.Id(61)))).ToList();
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
        public void Offer(params string[][] groups)
        {
            rewardGroups=groups.Where(g=>g!=null&&g.Length>0).ToList();
            if(rewardGroups.Count==0){Complete();return;}
            rewards=rewardGroups[0];
            screen="reward";
        }
        public void CheckCombat()
        {
            if(screen!="combat")return;
            if(tutorial!=null)
            {
                if(battle.s.hp<=0){battle.s.hp=30;beat.Log("Học Kiếm: sư huynh đỡ bạn dậy, hồi 30 Sinh lực.");}
                if(battle.s.enemies.All(e=>e.hp<=0)){tutorial.won=true;meta.tutorial=1;SaveMeta();ForceBeat=false;screen="tutorial_end";}
                return;
            }
            if(battle.s.hp<=0)
            {
                var charm=run.gear.FirstOrDefault(g=>g.id=="amulet"&&g.x>=0);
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
                return;
            }
            if(battle.s.enemies.All(e=>e.hp<=0))
            {
                run.hp=Math.Min(run.maxHp,battle.s.hp);
                run.rng=battle.s.rng;
                run.wins++;
                string v3note=BeatMode?ItemsV3.AfterWin(data,run,beat):"";
                if(bossFight)
                {
                    meta.bosses++;
                    SaveMeta();
                    if(run.chapter>=data.chapters.Length-1){End(true);return;}
                    int bs=BeatMode?ItemsV3.GoldGain(data,run,35,beat):35;
                    run.silver+=bs;
                    run.silver+=30;
                    run.maxHp+=BossMaxHpGain;
                    run.hp+=BossMaxHpGain;
                    string grid=run.expansion<3?" · Hành Trang mở rộng":"";
                    if(run.expansion<3)run.expansion++;
                    notice="Hạ thủ lĩnh: +"+bs+" Bạc, +30 Bạc, +"+BossMaxHpGain+" Sinh lực tối đa"+(BeatMode?" · Balo lớn thêm ở chương sau":grid)+"."+(v3note!=""?" "+v3note+".":"");
                    rewardTitle="Chiến lợi phẩm thủ lĩnh";
                    Offer(Legendary(2),Cards(3));
                    return;
                }
                if(node=="elite")
                {
                    int silver=25+Roll(11);
                    if(BeatMode)silver=ItemsV3.GoldGain(data,run,silver,beat);
                    run.silver+=silver;
                    run.silver+=15;
                    run.elites++;
                    bool potion=Roll(100)<60&&Inventory.AddPotion(data,run,Roll(4));
                    notice="Hạ tinh anh: +"+silver+" Bạc, +15 Bạc"+(potion?", +1 dược phẩm":"")+"."+(v3note!=""?" "+v3note+".":"");
                    rewardTitle="Chiến lợi phẩm tinh anh";
                    if(hardElite){hardElite=false;rewardTitle="Cao thủ ẩn danh tâm phục";Offer(Items(3,true),new[]{"item:"+TierItem(4)},Cards(3));return;}
                    Offer(Items(3,true),Cards(3));
                    return;
                }
                int gain=12+Roll(7)+bonusSilver;
                if(BeatMode)gain=ItemsV3.GoldGain(data,run,gain,beat);
                run.silver+=gain;
                bool p2=Roll(100)<35&&Inventory.AddPotion(data,run,Roll(4));
                notice="Thắng trận: +"+gain+" Bạc"+(p2?", +1 dược phẩm":"")+"."+(v3note!=""?" "+v3note+".":"");
                rewardTitle="Chiến thắng";
                if(BeatMode&&Roll(2)==0)Offer(Items(3,false),Cards(3)); // 5-beat frame: half the fights also offer an item
                else Offer(Cards(3));
            }
        }
        public void Reward(string id)
        {
            if(id.StartsWith("card:"))run.deck.Add(new Card(id.Substring(5)));
            if(id.StartsWith("item:"))
            {
                var g=new Gear(id.Substring(5));
                run.gear.Add(g);OnGain(g);
                notice=data.Item(g.id).name+(Inventory.AutoPlace(data,run,g)?" đã vào Hành Trang.":" nằm trong kho chờ xếp.");
            }
            if(id.StartsWith("potion:"))Inventory.AddPotion(data,run,int.Parse(id.Substring(7)));
            if(id=="silver")run.silver+=25;
            if(id==""&&BeatMode&&rewards!=null&&rewards.Length>0&&rewards[0].StartsWith("card:")){run.silver+=SkipCardSilver;notice="Bỏ qua thẻ: +"+SkipCardSilver+" Bạc (bộ bài gọn rút trúng chiêu dễ hơn).";}
            if(rewardGroups.Count>0)rewardGroups.RemoveAt(0);
            if(rewardGroups.Count>0){rewards=rewardGroups[0];return;}
            rewards=new string[0];
            Complete();
        }
        public void SkipRewards(){while(screen=="reward")Reward("");}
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
        // ------------------------------------------------------------------ shop, rest, mentor
        public int CardPrice(string id){var c=data.Card(id);return Ascension.Price(run,c.rarity=="rare"?55:c.group=="Kiếm"||c.group=="Thủ"?35:25);}
        public int ItemPrice(string id){int p=Ascension.Price(run,data.Item(id).price);return BeatMode&&ItemsV3.Is(id)?ItemsV3.ShopPrice(data,run,p):p;}
        public int ExpandPrice{get{return Ascension.Price(run,40+run.expansion*30);}}
        public int RemovePrice{get{return Ascension.Price(run,40);}}
        public int PotionPackPrice{get{return Ascension.Price(run,25);}}
        public void Stock()
        {
            run.shopStock.Clear();
            var cards=Cards(5);
            run.shopStock.AddRange(cards.Select(c=>"c"+c.Substring(5)));
            run.shopStock.AddRange(Items(BeatMode?ItemsV3.ShopSlots(data,run):3,false).Select(i=>"i"+i.Substring(5)));
            if(BeatMode)StockMoves();
            run.rerolls=0;
        }
        // Shop reroll (5-beat frame): replaces the unsold items, price grows each time this visit.
        public bool Reroll()
        {
            int price=ItemsV3.RerollPrice(data,run);
            if(!Pay(price))return false;
            run.rerolls++;
            run.shopStock.RemoveAll(x=>x[0]=='i');
            run.shopSold.RemoveAll(x=>x[0]=='i');
            run.shopStock.AddRange(Items(ItemsV3.ShopSlots(data,run),false).Select(i=>"i"+i.Substring(5)));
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
        void StockMoves()
        {
            var pool=data.moves.Where(m=>!KnowsMove(m)&&!m.ultimate).ToList();var ult=data.moves.Where(m=>m.ultimate&&!KnowsMove(m)).ToList();
            var pick=new List<MoveDef>();
            for(int i=0;i<2&&pool.Count>0;i++){var m=pool[Roll(pool.Count)];pick.Add(m);pool.Remove(m);}
            if(ult.Count>0&&Roll(100)<35)pick.Add(ult[Roll(ult.Count)]);else if(pool.Count>0)pick.Add(pool[Roll(pool.Count)]);
            run.shopStock.AddRange(pick.Select(m=>"m"+m.id));
        }
        void LearnFree(MoveDef m){if(m.ultimate)run.ultimate=m.id;else if(!run.learned.Contains(m.id))run.learned.Add(m.id);}
        public bool BuyMove(string id,bool mentor)
        {
            var m=data.Move(id);if(KnowsMove(m))return false;int price=MovePrice(m,mentor);
            if(!Pay(price))return false;
            if(BeatMode)ItemsV3.OnSpend(data,run,price);
            LearnFree(m);if(!mentor)run.shopSold.Add("m"+id);
            notice="Đã học "+m.name+" (−"+price+" Bạc).";Save();return true;
        }
        // returns the roll in [0,1); win when roll < chance
        public bool Gamble(string id,bool mentor,int stake,out float roll,out float chance)
        {
            var m=data.Move(id);int price=MovePrice(m,mentor);roll=1;chance=WheelChance(stake,price);
            if(KnowsMove(m)||stake<1||stake>run.silver)return false;
            run.silver-=stake;if(BeatMode)ItemsV3.OnSpend(data,run,stake);
            roll=Roll(100000)/100000f;bool win=roll<chance;
            if(win){LearnFree(m);if(!mentor)run.shopSold.Add("m"+id);notice="Vòng quay trúng! Lĩnh hội "+m.name+" với "+stake+" Bạc.";}
            else notice="Vòng quay trượt: mất "+stake+" Bạc.";
            Save();return win;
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
