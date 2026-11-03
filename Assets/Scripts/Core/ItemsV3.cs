using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HoaSon
{
    // Hành trang v3: 66 vật phẩm, 7 phẩm cấp (Trắng → Ma). Registered into GameData.items with ids
    // "v3_NN" and rarity "t0".."t6" so the existing inventory / reward / shop code can show them.
    // Their effects live in BeatEngine (combat) and ItemsV3.On* hooks (economy).
    public static class ItemsV3
    {
        public class V3
        {
            public int n,tier,w,h;public string name,family,icon,text;
            public V3(int n,string name,int tier,int w,int h,string family,string icon,string text){this.n=n;this.name=name;this.tier=tier;this.w=w;this.h=h;this.family=family;this.icon=icon;this.text=text;}
        }
        public static readonly string[] TierName={"Trắng","Xanh dương","Xanh lá","Cam","Vàng","Đỏ","Ma"};
        public static readonly string[] TierHex={"D8D2C4","4F8FD0","5FB86A","E8892F","E8C23C","D0453A","8A3FC0"};
        // darker variants for text on paper (white and gold frames are unreadable as text)
        public static readonly string[] TierText={"7A7266","3F7FC0","3E9A50","C8701A","A88214","C0392F","7A2FB0"};
        public static readonly int[] Price={20,40,70,120,200,320,500};
        // drop weights per chapter (tiers 0..6), same as the balance sim
        public static readonly int[][] Drop={new[]{58,30,11,1,0,0,0},new[]{34,34,24,7,1,0,0},new[]{16,26,32,16,8,2,0},new[]{6,16,28,24,18,7,1},new[]{2,8,20,26,26,13,5}}; // orange made rarer after playtest
        // backpack per chapter (cols × rows)
        public static readonly Vector2Int[] Bag={new Vector2Int(5,4),new Vector2Int(6,4),new Vector2Int(6,5),new Vector2Int(7,5),new Vector2Int(8,6)};
        public static readonly V3[] All=
        {
            new V3(1,"Kiếm Gỗ Luyện Tập",0,1,3,"Ba tầng số","item_light","Lá tấn công +3 sát thương"),
            new V3(2,"Bao Tay Vải",0,1,1,"Ba tầng số","item_guard","Mỗi lá Thủ +2 Đỡ"),
            new V3(3,"Túi Tiền Rách",0,1,1,"Kinh tế","item_pouch","Thắng trận +5 Bạc"),
            new V3(4,"Dây Buộc Tóc Đỏ",0,1,1,"Nhịp và đòn thứ n","item_tassel","Đòn thứ 1 mỗi lượt +6 sát thương"),
            new V3(5,"Giày Cỏ",0,1,2,"Theo kiếm chiêu","item_belt","Lá nhóm Bộ: +4 Hộ Thể trong lượt"),
            new V3(6,"Hồ Lô Nước",0,1,1,"Phân rã","item_belt","Cuối trận hồi 8 Sinh lực, mỗi trận giảm 2, cạn thì mất"),
            new V3(7,"Đá Mài",0,1,1,"Tích lũy","item_tassel","Mỗi lần dùng lá 2+ nhịp: lá 2+ nhịp +1 sát thương vĩnh viễn (tối đa +10)"),
            new V3(8,"Chuỗi Hạt Gỗ",0,1,1,"Vị trí trong balo","item_jade","Mỗi món kề cạnh trong balo: +4% sát thương"),
            new V3(9,"Xúc Xắc Gỗ Đào",0,1,1,"Xác suất","item_jade","Mỗi đòn có 1/4 cơ hội ×2"),
            new V3(10,"Thiết Kiếm",1,1,3,"Nhịp và đòn thứ n","item_light","Đòn thứ 3 mỗi lượt ×1,5"),
            new V3(11,"Hộ Uyển Da",1,1,2,"Ba tầng số","item_guard","Trần đòn cùng nhịp: bạn nhận ít hơn 30%"),
            new V3(12,"Túi Gấm Thương Nhân",1,1,1,"Kinh tế","item_pouch","Cửa hàng giảm 10%, lần đổi hàng đầu tiên miễn phí"),
            new V3(13,"Chuông Canh Ba",1,1,1,"Chu kỳ đếm","item_belt","Cứ mỗi lượt thứ 3: lá đầu tiên của lượt kích hoạt hai lần"),
            new V3(14,"Khinh Công Bội",1,1,1,"Lặp lại","item_tassel","Lá 1 nhịp đầu tiên mỗi lượt lặp lại với 50% hiệu quả"),
            new V3(15,"Bất Bại Ấn",1,1,1,"Giữ chuỗi","item_jade","Mỗi lượt không mất máu: mọi đòn +2 sát thương (cộng dồn). Mất máu thì về 0"),
            new V3(16,"Vạn Kiếm Đồ",1,1,2,"Thành phần bộ bài","item_book","Đòn tấn công +1 sát thương cho mỗi 2 lá tấn công trong bộ bài"),
            new V3(17,"Sổ Ghi Nợ",1,1,2,"Kinh tế","item_pouch","Mỗi 50 Bạc đang giữ: mọi đòn +1 sát thương (tối đa +5)"),
            new V3(18,"Bút Khắc Ấn",1,1,1,"Ấn khắc lên lá bài","item_jade","Đầu trận kế tiếp: khắc Ấn Kim (sát thương ×1,5) lên một lá tấn công chưa có ấn, rồi biến mất"),
            new V3(19,"Thanh Phong Kiếm",2,1,3,"Nhịp và đòn thứ n","item_light","Đòn thứ 2 và thứ 4 mỗi lượt ×1,6"),
            new V3(20,"Song Hoàn Đao",2,2,2,"Lặp lại","item_plum","3 đòn đầu mỗi lượt lặp lại 1 lần với 30% sát thương"),
            new V3(21,"Thiết Huyết Lệnh",2,1,2,"Theo kiếm chiêu","item_jade","Đòn thưởng của kiếm pháp ×1,8"),
            new V3(22,"Hàn Băng Thủ Sách",2,1,2,"Theo kiếm chiêu","item_book","Lá nhóm Thủ gây sát thương bằng số Đỡ của lá"),
            new V3(23,"Kính Chiếu Hồn",2,1,1,"Vị trí trong balo","item_mirror","Sao chép hiệu ứng món ngay bên phải (không chép được món Ma)"),
            new V3(24,"Bàn Tính Kim Tiền",2,2,1,"Kinh tế","item_pouch","Cuối trận nhận lãi 10% số Bạc đang giữ (tối đa 15)"),
            new V3(25,"Linh Đan Tửu",2,1,1,"Phân rã","item_belt","Mọi đòn ×3 ở trận đầu, giảm 0,25 mỗi trận, về ×1 thì vỡ"),
            new V3(26,"Trống Trận",2,1,2,"Nhịp và đòn thứ n","item_belt","Mỗi lần trần đòn cùng nhịp: đòn của bạn ×2"),
            new V3(27,"Không Tâm Ấn",2,1,1,"Ô trống balo","item_jade","Mọi đòn +0,05× cho mỗi ô trống trong balo"),
            new V3(28,"Huyết Ẩm Kiếm",3,1,3,"Nhịp và đòn thứ n","item_heavy","Đòn thứ n gây thêm n×2 sát thương (đòn 5: +10)"),
            new V3(29,"Hồi Âm Chung",3,2,2,"Lặp lại","item_belt","Lá cuối mỗi lượt lặp lại với 50% hiệu quả"),
            new V3(30,"Thất Tinh Bộ Pháp Đồ",3,2,1,"Nhịp và đòn thứ n","item_book","Khung lượt +1 nhịp (6 nhịp), nhưng Nội Lực mỗi lượt −1"),
            new V3(31,"Thương Hội Lệnh",3,1,2,"Kinh tế","item_pouch","Thương nhân thêm 1 ô hàng, giá đổi hàng −50%"),
            new V3(32,"Kim Thiềm",1,1,1,"Kinh tế","item_pouch","Mỗi lần làm địch Thất Thế hoặc hạ địch: rơi 3 Bạc"),
            new V3(33,"Huyết Tế Đao",3,1,3,"Hiến tế","item_plum","Đầu trận nuốt món ngay bên phải, cộng vĩnh viễn sát thương bằng 1/4 giá bán của món đó"),
            new V3(34,"Lục Hợp Chung",3,2,2,"Chu kỳ đếm","item_tassel","Cứ mỗi lượt thứ 6: mọi đòn ×4"),
            new V3(35,"Tử Chiến Kỳ",3,1,2,"Liều mạng","item_jade","Sinh lực dưới 30%: mọi đòn ×2"),
            new V3(36,"Liên Thắng Kỳ",3,1,2,"Giữ chuỗi","item_jade","Mỗi trận thắng liên tiếp không dùng thuốc: +5% sát thương. Dùng thuốc thì về 0"),
            new V3(37,"Long Tuyền Kiếm",4,1,4,"Nhịp và đòn thứ n","item_heavy","Từ đòn thứ 3 trở đi mỗi lượt ×2"),
            new V3(38,"Ảnh Phân Thân Phù",4,1,1,"Lặp lại","item_jade","Kiếm chiêu đầu tiên mỗi lượt lặp lại toàn bộ"),
            new V3(39,"Thời Sa Lậu",4,2,2,"Nhịp và đòn thứ n","item_belt","Mọi lá 2 nhịp trở lên −1 nhịp (tối thiểu 1)"),
            new V3(40,"Tụ Bảo Bồn",4,2,2,"Kinh tế","item_pouch","Bạc nhận từ trận ×1,5. Mỗi 100 Bạc đang giữ: +10% sát thương"),
            new V3(41,"Kiếm Ngân Tháp",4,1,3,"Tích lũy","item_tassel","Mỗi lần thi triển kiếm pháp 3+ lá: mọi đòn +0,05× vĩnh viễn"),
            new V3(42,"Thiên Mệnh Phù",4,1,1,"Xác suất","item_jade","Mọi tỉ lệ kích hoạt ×2"),
            new V3(43,"Thủy Nguyệt Kính",4,1,1,"Vị trí trong balo","item_mirror","Sao chép hiệu ứng món ở ô góc trên trái balo"),
            new V3(44,"Tinh Giản Quyết",4,1,2,"Thành phần bộ bài","item_book","Mọi đòn +0,1× cho mỗi lá dưới 16 lá trong bộ bài"),
            new V3(45,"Xích Luyện Thần Kiếm",5,1,4,"Nhịp và đòn thứ n","item_quiet","Đòn thứ n ×n (đòn 5 ×5). Mỗi lượt mất 2 Sinh lực"),
            new V3(46,"Vạn Kiếm Quy Tông Lệnh",5,2,2,"Lặp lại","item_quiet","Mọi hiệu ứng lặp lại được lặp thêm 1 lần"),
            new V3(47,"Thiên Cơ Đồng Hồ",5,2,2,"Nhịp và đòn thứ n","item_book","Khung lượt +2 nhịp, lượt đầu mỗi trận +1 nữa"),
            new V3(48,"Bất Tử Hoàng Phù",5,1,1,"Liều mạng","item_jade","Một lần mỗi trận: Sinh lực về 0 thì hồi lại 30%"),
            new V3(49,"Kim Long Ấn",5,2,2,"Kinh tế","item_pouch","Mỗi 50 Bạc đang giữ: mọi đòn ×1,1 nhân dồn (tối đa ×2,5)"),
            new V3(50,"Huyết Ma Giáp",5,2,3,"Liều mạng","item_mirror","Mỗi lần mất máu: đòn kế tiếp ×2 (cộng dồn tối đa ×8)"),
            new V3(51,"Vô Ảnh Bộ",5,1,2,"Phá luật","item_tassel","Nhịp đứng yên tự có Né. Né thành công phản lại 50% đòn"),
            new V3(52,"Thất Bảo Khắc Đao",5,1,2,"Ấn khắc lên lá bài","item_plum","Đầu mỗi chương khắc Ấn Kim (sát thương ×1,5) lên một lá tấn công chưa có ấn"),
            new V3(53,"Thiên Ma Giải Thể Kiếm",6,1,4,"Ba tầng số","item_quiet","Mọi sát thương của bạn ×3, sát thương bạn nhận ×2"),
            new V3(54,"Vô Gian Luân Hồi Châu",6,1,1,"Lặp lại","item_jade","Sau đòn thứ 5: lặp lại toàn bộ các đòn của lượt một lần. Khung lượt −1 nhịp"),
            new V3(55,"Thôn Thiên Hồ Lô",6,2,2,"Hiến tế","item_belt","Mỗi trận thắng nuốt 1 món Trắng hoặc Xanh dương rẻ nhất trong balo (trừ Kiếm Gỗ khởi đầu): +5% sát thương vĩnh viễn mỗi món"),
            new V3(56,"Hắc Thiên Ma Điển",6,2,3,"Tích lũy","item_book","Mỗi đòn đã đánh trong trận: mọi đòn sau +1 sát thương (cộng dồn). Đỡ nhận −50%"),
            new V3(57,"Âm Dương Tiền",6,1,1,"Kinh tế","item_pouch","Mỗi Bạc tiêu ở cửa hàng: +0,2% sát thương vĩnh viễn. Giá cửa hàng +50%"),
            new V3(58,"Tâm Ma Kính",6,1,2,"Phá luật","item_mirror","Phản 100% sát thương địch lên chính nó, nhưng khung lượt −1 nhịp"),
            new V3(59,"Hư Không Kiếm Hạp",6,2,4,"Ô trống balo","item_tassel","Mỗi ô trống trong balo: mọi đòn ×1,1 nhân dồn. Không mở rộng balo thêm được"),
            new V3(60,"Cửu U Huyền Linh Ấn",6,2,2,"Phá luật","item_jade","Mỗi nhịp đứng yên tự đánh một đòn bằng 50% đòn trước đó. Mất 3 Sinh lực mỗi nhịp đứng yên"),
            new V3(61,"Tiên Cơ Lệnh",6,1,1,"Phá luật","item_jade","Duy nhất: thêm 1 nhịp ẩn (Nhịp 0) trước khung, địch không thể đánh vào nhịp đó"),
            new V3(62,"Bá Đao Phù",3,1,2,"Chiêu khỏe","item_jade","Kiếm pháp từ 3 lá trở lên: đòn thưởng ×3"),
            new V3(63,"Trọng Kiếm Hoàn",3,1,3,"Chiêu khỏe","item_heavy","Lá tấn công 2 nhịp trở lên gây ×3 sát thương"),
            new V3(64,"Tuyệt Kích Ấn",3,1,1,"Chiêu khỏe","item_jade","Đòn đầu tiên mỗi lượt đạt từ 20 sát thương: ×3"),
            new V3(65,"Long Ngâm Kiếm Tuệ",3,1,1,"Chiêu khỏe","item_tassel","Lá tấn công ra đòn ở nhịp cuối khung: ×3 sát thương"),
            new V3(66,"Bát Quái Quy Giáp",3,1,1,"Xác suất","item_jade","Mọi món Xác suất được tung hai lần: mỗi lần trúng đều kích hoạt"),
        };
        public static string Id(int n){return "v3_"+n.ToString("00");}
        public static bool Is(string id){return id!=null&&id.StartsWith("v3_");}
        public static int Num(string id){return Is(id)?int.Parse(id.Substring(3)):0;}
        public static V3 Get(int n){return All[n-1];}
        public static int TierOf(ItemDef it){return it!=null&&it.rarity!=null&&it.rarity.Length==2&&it.rarity[0]=='t'?it.rarity[1]-'0':-1;}

        public static void Register(GameData d)
        {
            if(d.items.Any(i=>Is(i.id)))return;
            var list=d.items.ToList();
            foreach(var v in All)
                list.Add(new ItemDef{id=Id(v.n),name=v.name,description=v.text+".",tag="v3",rarity="t"+v.tier,width=v.w,height=v.h,price=Price[v.tier],icon=v.icon,tint=TierHex[v.tier]});
            d.items=list.ToArray();
        }

        // ---------------------------------------------------------------- equipped set (with copies)
        // Kính Chiếu Hồn (23) copies the item right of it (not Ma, not a mirror); Thủy Nguyệt Kính (43) copies the item in the top-left cell.
        // the item a mirror (Kính Chiếu Hồn #23 / Thủy Nguyệt Kính #43) is copying right now, or 0
        public static int MirrorSource(GameData d,Run r,Gear g)
        {
            int n=Num(g.id);
            if(n!=23&&n!=43)return 0;
            Gear src=null;
            if(n==23){var z=Inventory.Size(d,g);for(int b=0;b<z.y&&src==null;b++)src=Inventory.At(d,r,g.x+z.x,g.y+b);}
            else src=Inventory.At(d,r,0,0);
            if(src==null||src==g||!Is(src.id))return 0;
            int sn=Num(src.id);
            if(sn==23||sn==43||Get(sn).tier>=6)return 0;
            return sn;
        }
        public static List<int> Active(GameData d,Run r)
        {
            var eq=r.gear.Where(g=>g.x>=0&&Is(g.id)).ToList();
            var res=eq.Select(g=>Num(g.id)).ToList();
            foreach(var g in eq){int sn=MirrorSource(d,r,g);if(sn>0)res.Add(sn);}
            return res;
        }
        // every placed gear that acts as item n: the item itself, plus any mirror copying it
        // (fix: Chuỗi Hạt Gỗ copied by a mirror used to add nothing — position-based items count from the mirror's own cell)
        public static List<Gear> Holders(GameData d,Run r,int n)
        {
            return r.gear.Where(g=>g.x>=0&&Is(g.id)&&(Num(g.id)==n||MirrorSource(d,r,g)==n)).ToList();
        }
        public static int Count(List<int> act,int n){int c=0;foreach(var a in act)if(a==n)c++;return c;}
        public static int EmptyCells(GameData d,Run r)
        {
            int total=Inventory.W(r)*Inventory.H(r);
            int used=r.gear.Where(g=>g.x>=0).Sum(g=>{var z=Inventory.Size(d,g);return z.x*z.y;});
            return Math.Max(0,total-used);
        }
        public static int Adjacent(GameData d,Run r,Gear g)
        {
            return r.gear.Count(o=>o!=g&&o.x>=0&&Inventory.Touch(d,g,o));
        }
        public static Gear Find(Run r,int n){return r.gear.FirstOrDefault(g=>g.x>=0&&g.id==Id(n));}

        // ---------------------------------------------------------------- economy hooks
        public static int ShopPrice(GameData d,Run r,int basePrice)
        {
            var act=Active(d,r);float f=1;
            if(Count(act,12)>0)f*=.9f;
            if(Count(act,57)>0)f*=1.5f;
            return Mathf.RoundToInt(basePrice*f);
        }
        public static int RerollPrice(GameData d,Run r)
        {
            var act=Active(d,r);
            if(r.rerolls==0&&Count(act,12)>0)return 0;
            int p=10+5*r.rerolls;
            if(Count(act,31)>0)p/=2;
            return p;
        }
        public static int ShopSlots(GameData d,Run r){return 3+Count(Active(d,r),31);}
        public static void OnSpend(GameData d,Run r,int price){if(Count(Active(d,r),57)>0)r.v3yin+=.002f*price;}
        public static int GoldGain(GameData d,Run r,int baseGain,BeatEngine b)
        {
            var act=Active(d,r);
            float g=baseGain+5*Count(act,3);
            if(Count(act,24)>0)g+=Math.Min(15,r.silver/10);
            if(Count(act,40)>0)g*=1.5f;
            if(b!=null&&Count(act,32)>0)g+=3*(b.fightBreaks+b.fightKills);
            return Mathf.RoundToInt(g);
        }
        // After a won fight: decay / growth items. Returns a short note for the reward screen.
        public static string AfterWin(GameData d,Run r,BeatEngine b)
        {
            var act=Active(d,r);var notes=new List<string>();
            if(Count(act,6)>0)
            {
                if(r.v3water<=0)r.v3water=8;
                r.hp=Math.Min(r.maxHp,r.hp+r.v3water);notes.Add("Hồ Lô Nước +"+r.v3water+" Sinh lực");
                r.v3water-=2;
                if(r.v3water<=0){var g=Find(r,6);if(g!=null)r.gear.Remove(g);notes.Add("Hồ Lô Nước cạn");r.v3water=-1;}
            }
            if(Count(act,25)>0)
            {
                if(r.v3wine<=0)r.v3wine=3;
                r.v3wine-=.25f;
                if(r.v3wine<=1){var g=Find(r,25);if(g!=null)r.gear.Remove(g);notes.Add("Linh Đan Tửu vỡ");r.v3wine=0;}
            }
            if(b!=null&&!b.usedPotion&&Count(act,36)>0)r.v3streak+=.05f;
            if(Count(act,55)>0)
            {
                // fix (03/11): never the starting Kiếm Gỗ Luyện Tập (#1), and the cheapest candidate first
                var food=r.gear.Where(g=>g.x>=0&&Is(g.id)&&Num(g.id)!=1&&Num(g.id)!=55&&Get(Num(g.id)).tier<=1).OrderBy(g=>Get(Num(g.id)).tier).FirstOrDefault();
                if(food!=null){r.gear.Remove(food);r.v3gourd+=.05f;notes.Add("Thôn Thiên Hồ Lô nuốt "+Get(Num(food.id)).name);}
            }
            return string.Join(" · ",notes);
        }
        // Start of every fight: Huyết Tế Đao eats the item to its right; Bút Khắc Ấn seals a card.
        public static string BeforeFight(GameData d,Run r)
        {
            var notes=new List<string>();
            var knife=Find(r,33);
            if(knife!=null)
            {
                var z=Inventory.Size(d,knife);Gear food=null;
                for(int b=0;b<z.y&&food==null;b++)food=Inventory.At(d,r,knife.x+z.x,knife.y+b);
                if(food!=null&&food!=knife)
                {
                    var it=d.Item(food.id);int gain=Math.Max(1,it.SellPrice/4);
                    r.gear.Remove(food);r.v3knife+=gain;notes.Add("Huyết Tế Đao nuốt "+it.name+" (+"+gain+" sát thương)");
                }
            }
            var pen=Find(r,18);
            if(pen!=null&&SealRandom(r))
            {r.gear.Remove(pen);notes.Add("Bút Khắc Ấn khắc ấn lên một lá");}
            return string.Join(" · ",notes);
        }
        public static bool SealRandom(Run r)
        {
            // Ấn Kim only multiplies damage, so prefer cards that deal damage (fix: it could land on a dodge card and do nothing)
            var cand=r.deck.Where(c=>!c.sealed1&&BeatEngine.Stat(c.id,c.upgraded).dmg>0).ToList();
            if(cand.Count==0)cand=r.deck.Where(c=>!c.sealed1).ToList();
            if(cand.Count==0)return false;
            cand[(r.rng&0x7fffffff)%cand.Count].sealed1=true;
            r.rng=r.rng*1103515245+12345;
            return true;
        }
        public static string Line(ItemDef it)
        {
            int t=TierOf(it);
            return "<color=#"+TierText[Math.Max(0,t)]+">"+TierName[Math.Max(0,t)]+"</color> · "+Get(Num(it.id)).family+" · "+it.width+"×"+it.height;
        }
    }
}
