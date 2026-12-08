using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace HoaSon.UI
{
    public partial class GameUI
    {
        RectTransform Scroll(Transform parent,float x,float y,float w,float h,float contentH,bool hint=false)
        {
            var view=K.Node(parent,"scroll",x,y,w,h);
            view.gameObject.AddComponent<RectMask2D>();
            var hit=view.gameObject.AddComponent<Image>();hit.color=new Color(0,0,0,0);
            var content=K.Node(view,"content");
            content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(0,1);content.pivot=new Vector2(0,1);
            content.sizeDelta=new Vector2(w,Mathf.Max(h,contentH));content.anchoredPosition=Vector2.zero;
            var sr=view.gameObject.AddComponent<ScrollRect>();
            sr.content=content;sr.horizontal=false;sr.vertical=true;sr.scrollSensitivity=60;sr.movementType=ScrollRect.MovementType.Clamped;sr.inertia=true;
            // 04/11 UX: danh sách dài bị cắt ngang mà không có dấu hiệu → ghi chú cuộn ngay dưới khung, ẩn khi đã cuộn tới đáy
            if(hint&&contentH>h+8)
            {
                var more=K.Txt(parent,"▼ Cuộn chuột để xem thêm",x,y+h+2,w,24,16,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.2f);
                sr.onValueChanged.AddListener(v=>{if(more)more.enabled=v.y>.02f;});
            }
            return content;
        }
        void Header(string title,string sub)
        {
            K.Title(screenLayer,title,0,104,1920,80,64,Art.Paper);
            if(sub!=null)K.Txt(screenLayer,sub,360,180,1200,40,23,Art.Gold,TextAnchor.MiddleCenter,Art.Light,1.2f);
        }

        // ------------------------------------------------------------- MENU
        string seedText="";
        void BuildMenu()
        {
            var shade=K.Img(screenLayer,Art.UI("vignette"),0,0,1920,1080,new Color(1,1,1,.85f));
            AddAmbient(screenLayer,0,true);
            K.Fit(screenLayer,Art.Get("Chars/char_hero"),1180,250,640,800);
            K.Txt(screenLayer,"HÀNH TRANG VÕ LÂM",110,90,700,40,26,Art.Gold,TextAnchor.MiddleLeft,Art.Heavy,1.4f);
            K.Title(screenLayer,"Hoa Sơn",100,120,900,150,140,Art.Paper,TextAnchor.MiddleLeft);
            K.Title(screenLayer,"Kiếm Lộ",230,250,900,140,120,Art.Hex(0xE8584A),TextAnchor.MiddleLeft);
            K.Txt(screenLayer,"Mai chịu rét mà khai. Kiếm chịu ép mà thành.",116,390,760,40,26,Art.Paper,TextAnchor.MiddleLeft,Art.Light,1.4f);
            float x=110,y=460;
            K.Panel(screenLayer,"panel_dark",x,y,700,520,new Color(1,1,1,.94f));
            K.Txt(screenLayer,"ĐỘ KHÓ",x+36,y+26,300,30,20,Art.Gold,TextAnchor.MiddleLeft,Art.Heavy);
            string[] levels={"easy","normal","hard"};
            for(int i=0;i<3;i++)
            {
                var lv=data.balance.profiles.First(p=>p.id==levels[i]);string id=lv.id;
                K.Button(screenLayer,lv.name,x+36+i*212,y+60,200,58,game.difficulty==id?Btn.Red:Btn.Dark,()=>{game.difficulty=id;Dirty();},true,24);
            }
            var sel=data.balance.profiles.First(p=>p.id==game.difficulty);
            K.Txt(screenLayer,(game.difficulty=="easy"?"Dành cho người mới · ":"")+"Địch: "+Mathf.RoundToInt(sel.enemyHp*100)+"% máu · "+Mathf.RoundToInt(sel.enemyDamage*100)+"% sát thương",x+36,y+124,400,28,17,Art.Paper,TextAnchor.MiddleLeft,Art.Light);
            if(game.meta.ascension>0&&game.difficulty!="easy")
            {
                game.ascension=Mathf.Clamp(game.ascension,0,game.meta.ascension);
                K.Button(screenLayer,"◀",x+440,y+120,40,36,Btn.Dark,()=>{game.ascension--;Dirty();},game.ascension>0,18);
                var lab=K.Txt(screenLayer,"Kiếm Cảnh "+game.ascension,x+484,y+120,136,36,18,game.ascension>0?Art.Bright:Art.Paper,TextAnchor.MiddleCenter,Art.Heavy);
                lab.raycastTarget=true;
                string rules="";for(int i=1;i<=game.ascension;i++)rules+=i+". "+Ascension.Rules[i]+"\n";
                Tip.Attach(lab.gameObject,"Kiếm Cảnh "+game.ascension+" / mở tới "+game.meta.ascension+"|"+(rules==""?"Không thêm luật.":rules.TrimEnd()));
                K.Button(screenLayer,"▶",x+624,y+120,40,36,Btn.Dark,()=>{game.ascension++;Dirty();},game.ascension<game.meta.ascension,18);
            }
            else if(game.difficulty=="easy")game.ascension=0;
            K.Txt(screenLayer,"GÓI KHỞI ĐẦU",x+36,y+166,300,30,20,Art.Gold,TextAnchor.MiddleLeft,Art.Heavy);
            string[] packs={"Cơ bản","Mai Hoa Sơ Lộ","Triều Dương"};
            string[] packTips={"Bộ 16 thẻ khởi đầu.","Mở sau hành trình đầu tiên: +Hồi Kiếm, học sẵn Mai Ảnh.","Mở sau khi hạ thủ lĩnh đầu: +Tụ Khí, Hạ Trảm, học sẵn Triều Dương."};
            for(int i=0;i<3;i++)
            {
                int k=i;bool unlocked=i==0||(i==1?game.meta.runs>0:game.meta.bosses>0);
                var b=K.Button(screenLayer,packs[i],x+36+i*212,y+200,200,58,game.pack==i?Btn.Jade:Btn.Dark,()=>{game.pack=k;Dirty();},unlocked,20);
                Tip.Attach(b.gameObject,packs[i]+"|"+packTips[i]+(unlocked?"":"\n<color=#A8322A>Chưa mở khóa.</color>"));
            }
            K.Button(screenLayer,"HẠ SƠN",x+36,y+290,408,92,Btn.Red,()=>{int seed;int.TryParse(seedText,out seed);game.New(seed);Dirty();},true,40);
            // Học Kiếm (07/11): a scripted sparring fight that teaches the 5-beat frame; pulses until finished once
            var learn=K.Button(screenLayer,"HỌC KIẾM",x+456,y+290,208,92,game.meta.tutorial==0?Btn.Gold:Btn.Jade,()=>{game.StartTutorial();Dirty();},true,28);
            if(game.meta.tutorial==0){learn.gameObject.AddComponent<Pulse>();K.Txt(screenLayer,"Mới chơi? Bắt đầu ở đây",x+456,y+262,208,24,15,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,1.2f);}
            Tip.Attach(learn.gameObject,"Học Kiếm|Trận luyện tập có hướng dẫn từng bước (khoảng 5 phút): đọc đòn địch, thủ đúng nhịp, ghép kiếm pháp, Kiếm Ý, Nội Lực. Không ảnh hưởng hành trình đang lưu.");
            bool hasSave=System.IO.File.Exists(game.SavePath);
            K.Button(screenLayer,"Tiếp tục",x+36,y+398,150,62,Btn.Paper,()=>{if(game.Load())Dirty();},hasSave,21);
            K.Button(screenLayer,"Cách chơi",x+194,y+398,150,62,Btn.Paper,()=>OpenOverlay("help"),true,21);
            K.Button(screenLayer,"Cài đặt",x+352,y+398,150,62,Btn.Paper,()=>OpenOverlay("settings"),true,21);
            K.Button(screenLayer,"Thoát",x+510,y+398,154,62,Btn.Dark,()=>OpenOverlay("confirm_quit"),true,21);
            // seed field (optional)
            K.Txt(screenLayer,"Seed",x+36,y+470,80,36,17,Art.Muted,TextAnchor.MiddleLeft,Art.Light);
            var fieldRt=K.Node(screenLayer,"seed",x+100,y+472,200,34);
            var fbg=fieldRt.gameObject.AddComponent<Image>();fbg.sprite=Art.UI("btn_paper",40);fbg.type=Image.Type.Sliced;fbg.pixelsPerUnitMultiplier=3f;
            var ft=K.Txt(fieldRt,"",10,0,180,34,18,Art.Ink,TextAnchor.MiddleLeft,Art.Body);ft.resizeTextForBestFit=false;
            var ph=K.Txt(fieldRt,"ngẫu nhiên",10,0,180,34,16,Art.Muted,TextAnchor.MiddleLeft,Art.Light);ph.resizeTextForBestFit=false;
            var input=fieldRt.gameObject.AddComponent<InputField>();input.textComponent=ft;input.placeholder=ph;input.text=seedText;input.characterLimit=10;input.contentType=InputField.ContentType.IntegerNumber;
            input.onValueChanged.AddListener(v=>seedText=v);
            K.Txt(screenLayer,"Kiếm Các · "+game.meta.runs+" hành trình · "+game.meta.bosses+" thủ lĩnh · "+game.meta.victories+" chiến thắng",x+320,y+472,360,34,15,Art.Muted,TextAnchor.MiddleRight,Art.Light);
            if(game.notice!="")K.Txt(screenLayer,game.notice,x,y+530,700,30,18,Art.Gold,TextAnchor.MiddleLeft,Art.Light,1);
            // Ngôn ngữ (09/11): quick switch on the title screen
            K.Button(screenLayer,"Tiếng Việt",1560,28,170,50,!Loc.En?Btn.Jade:Btn.Dark,()=>{Loc.En=false;Dirty();},true,18);
            K.Button(screenLayer,"English",1740,28,150,50,Loc.En?Btn.Jade:Btn.Dark,()=>{Loc.En=true;Dirty();},true,18);
        }

        // ------------------------------------------------------------- REWARD (one group at a time: items, then cards)
        static readonly string[] PotionNames={"Kim Sang Dược","Hồi Khí Đan","Thanh Tâm Hoàn","Giải Độc Đan"};
        /// <summary>
        /// Vẽ một "thẻ thông tin món đồ" (dùng ở cửa hàng và màn phần thưởng): nền giấy, vạch màu độ hiếm, biểu tượng trên con dấu,
        /// tên, dòng phân loại và mô tả (chữ tự co để vừa). <paramref name="bottom"/> là khoảng trống dưới đáy để chừa chỗ cho nút mua;
        /// <paramref name="dim"/> làm mờ khi món đã bán.
        /// </summary>
        void ItemTile(Transform parent,ItemDef it,float x,float y,float w,float h,float bottom,bool dim=false)
        {
            K.Panel(parent,"panel_paper",x,y,w,h,dim?new Color(1,1,1,.5f):Color.white);
            K.Rect(parent,x+10,y+8,w-20,6,Art.RarityColor(it.rarity));   // vạch màu trên cùng = độ hiếm

            float icon=Mathf.Min(150,Mathf.Min(w-120,h*.26f));
            K.Img(parent,Art.UI("seal_paper"),x+(w-icon-30)/2,y+22,icon+30,icon+30);
            var iconImage=K.Img(parent,Art.ItemIcon(it),x+(w-icon)/2,y+37,icon,icon,Art.ItemTint(it));
            iconImage.preserveAspect=true;
            if(dim)iconImage.color=new Color(iconImage.color.r,iconImage.color.g,iconImage.color.b,.4f);

            K.Title(parent,it.name,x+12,y+icon+56,w-24,40,28,Art.TextOnDark);
            K.Txt(parent,Art.ItemLine(it),x+12,y+icon+96,w-24,26,16,Art.Hex(0x6A5030),TextAnchor.MiddleCenter,Art.Heavy);
            var description=K.Txt(parent,it.description,x+20,y+icon+126,w-40,h-icon-126-bottom,17,Art.TextOnDark,TextAnchor.UpperCenter,Art.Light);
            description.resizeTextForBestFit=true;
            description.resizeTextMaxSize=17;
            description.resizeTextMinSize=12;
        }
        void BuildReward()
        {
            int left=game.rewardGroups.Count;
            var g=game.rewards;
            bool items=g.Length>0&&g[0].StartsWith("item:");
            Header(game.rewardTitle==""?"Chiến thắng!":game.rewardTitle,(items?"Chọn một vật phẩm":"Chọn một thẻ thêm vào bộ bài")+(left>1?" · còn "+(left-1)+" lượt chọn sau":"")+". Bỏ qua cũng là một lựa chọn.");
            K.Txt(screenLayer,game.notice,460,226,1000,36,21,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,1.2f);
            float w=items?420:360,gap=60,total=g.Length*w+(g.Length-1)*gap,x0=960-total/2;
            for(int i=0;i<g.Length;i++)
            {
                string r=g[i];float x=x0+i*(w+gap),y=290;
                if(r.StartsWith("card:"))
                {
                    var c=new Card(r.Substring(5));
                    var cd=data.Card(c.id);
                    K.Panel(screenLayer,"panel_wood",x,y,w,560);
                    var rcv=CardView(screenLayer,c,x+(w-280)/2,y+30,280,392,true);
                    var rhit=K.Hit(rcv,0,0,280,392);AttachPeek(rhit.gameObject,rcv,c);
                    K.Txt(screenLayer,CardHint(c.id),x+14,y+426,w-28,50,17,Art.Paper,TextAnchor.MiddleCenter,Art.Light);
                }
                else if(r.StartsWith("item:"))
                {
                    var it=data.Item(r.Substring(5));
                    ItemTile(screenLayer,it,x,y,w,560,130);
                    bool fits=Inventory.AutoPlace(data,Clone(game.run),new Gear(it.id));
                    K.Txt(screenLayer,fits?"Tự xếp vào Hành Trang":"Lưới đầy · vào kho chờ xếp",x+20,y+438,w-40,26,16,fits?Art.Jade:Art.Red,TextAnchor.MiddleCenter,Art.Heavy);
                }
                string rr=r;
                K.Button(screenLayer,"Nhận",x+(w-240)/2,y+480,240,62,Btn.Red,()=>{Sfx.Play(rr.StartsWith("card:")?"card":"coin");game.Reward(rr);Dirty();},true,26);
            }
            K.Button(screenLayer,Journey.BeatMode&&game.rewards.Length>0&&game.rewards[0].StartsWith("card:")?"Bỏ qua · +"+Journey.SkipCardSilver+" Bạc":"Bỏ qua",760,900,400,66,Btn.Dark,()=>{game.Reward("");Dirty();},true,24);
            if(items)K.Button(screenLayer,"Xem Hành Trang",1200,900,320,66,Btn.Paper,()=>{returnScreen="reward";game.screen="inventory";},true,22,Art.UI("ic_bag"));
        }
        static Run Clone(Run r){var c=JsonUtility.FromJson<Run>(JsonUtility.ToJson(r));return c;}

        // ------------------------------------------------------------- SHOP (CỬA HÀNG)
        // Bố cục (toạ độ trong khung 1920×1080, gốc ở góc trên-trái): kệ hàng ở giữa, bảng Dịch vụ bên phải.
        const float ShelfX=510,ShelfY=262,ShelfWidth=880,ShelfHeight=778,ShelfGap=18;
        const float ServicesX=1410,ServicesY=262,ServicesHeight=778;

        /// <summary>
        /// Dựng màn CỬA HÀNG. Ba vùng: thương nhân bên trái (trang trí), KỆ HÀNG ở giữa (<see cref="BuildShopShelf"/>: thẻ và đồ
        /// chung một lưới) và bảng DỊCH VỤ bên phải (<see cref="BuildShopServices"/>: thuốc, đổi hàng, tẩy thẻ, kiếm pháp, đi tiếp).
        /// Mọi thao tác mua đều đi qua <c>game.Buy</c> (logic ở Journey), giao diện chỉ hiển thị và gọi lại <c>Dirty()</c> để vẽ lại.
        /// </summary>
        void BuildShop()
        {
            var r=game.run;
            Header("Thương nhân","Hàng đổi theo mỗi chuyến. Vật mua sẽ tự xếp vào Hành Trang nếu còn chỗ.");
            var merchant=Art.Get("Chars/npc_merchant");
            if(merchant!=null)K.Fit(screenLayer,merchant,40,300,420,700);
            else
            {
                K.Img(screenLayer,Art.UI("seal_dark"),110,420,280,280);
                K.Img(screenLayer,Art.UI("map_shop"),150,460,200,200);
            }
            K.Panel(screenLayer,"panel_wood",480,236,1400,830);
            BuildShopShelf(r);
            BuildShopServices(r);
            if(game.notice!="")K.Txt(screenLayer,game.notice,40,1010,440,40,18,Art.Bright,TextAnchor.MiddleCenter,Art.Light,1);
        }
        /// <summary>
        /// KỆ HÀNG: xếp mọi món (thẻ "c…" và đồ "i…") vào một lưới. Tối đa 6 món thì 3 cột, nhiều hơn thì 4 cột;
        /// chiều cao mỗi ô tự co theo số hàng để vừa khung kệ. Ô thẻ và ô đồ được dựng bằng hai hàm riêng.
        /// </summary>
        void BuildShopShelf(Run r)
        {
            var goods=r.shopStock.Where(x=>x[0]=='c'||x[0]=='i').ToList();
            int cols=goods.Count<=6?3:4;
            int rows=Mathf.Max(1,(goods.Count+cols-1)/cols);
            float slotWidth=ShelfWidth/cols;
            float tileWidth=slotWidth-12;
            float tileHeight=Mathf.Min(410f,(ShelfHeight-(rows-1)*ShelfGap)/rows);
            for(int i=0;i<goods.Count;i++)
            {
                string key=goods[i];
                bool sold=r.shopSold.Contains(key);
                float x=ShelfX+(i%cols)*slotWidth;
                float y=ShelfY+(i/cols)*(tileHeight+ShelfGap);
                if(key[0]=='c')BuildShopCard(r,key,x,y,tileWidth,sold);
                else BuildShopItem(r,key,x,y,tileWidth,tileHeight,sold);
            }
        }
        /// <summary>Một ô THẺ trên kệ: hình lá bài (giữ tỉ lệ 230×322), bấm vào để mua, rê chuột xem chi tiết, giá nằm bên dưới.</summary>
        void BuildShopCard(Run r,string key,float x,float y,float tileWidth,bool sold)
        {
            string id=key.Substring(1);   // bỏ tiền tố "c"
            int price=game.CardPrice(id);
            float cardW=Mathf.Min(230f,tileWidth-16);
            float cardH=cardW*322f/230f;
            float cardX=x+(tileWidth-cardW)/2;
            var card=new Card(id);
            var view=CardView(screenLayer,card,cardX,y,cardW,cardH,false,sold);
            if(sold)
            {
                var peekArea=K.Hit(view,0,0,cardW,cardH);
                AttachPeek(peekArea.gameObject,view,card);
            }
            else
            {
                var hit=K.Hit(screenLayer,cardX,y,cardW,cardH);   // vùng bấm vô hình phủ lên lá bài
                AttachPeek(hit.gameObject,view,card);
                hit.gameObject.AddComponent<HoverScale>().amount=1.05f;
                K.Click(hit.gameObject,()=>
                {
                    bool bought=game.Buy(key,price,()=>r.deck.Add(new Card(id)));
                    if(bought)Sfx.Play("coin");
                    Dirty();
                });
            }
            PriceTag(x+(tileWidth-120)/2,y+cardH+8,price,sold);
        }
        /// <summary>Một ô ĐỒ trên kệ: thẻ thông tin món (<see cref="ItemTile"/>) và nút "Mua · giá" (xám nếu không đủ Bạc hoặc đã bán).</summary>
        void BuildShopItem(Run r,string key,float x,float y,float tileWidth,float tileHeight,bool sold)
        {
            string id=key.Substring(1);   // bỏ tiền tố "i"
            var item=data.Item(id);
            int price=game.ItemPrice(id);
            ItemTile(screenLayer,item,x,y,tileWidth,tileHeight,70,sold);
            float buttonW=Mathf.Min(200,tileWidth-20);
            bool canBuy=!sold&&r.silver>=price;
            K.Button(screenLayer,sold?"Đã bán":"Mua · "+price,x+(tileWidth-buttonW)/2,y+tileHeight-64,buttonW,52,Btn.Red,()=>
            {
                bool bought=game.Buy(key,price,()=>
                {
                    var gear=new Gear(id);
                    r.gear.Add(gear);
                    game.OnGain(gear);
                    game.notice=item.name+(Inventory.AutoPlace(data,r,gear)?" đã vào Hành Trang.":" nằm trong kho chờ xếp.");
                });
                if(bought)Sfx.Play("coin");
                Dirty();
            },canBuy,20);
        }
        /// <summary>
        /// Bảng DỊCH VỤ bên phải: gói thuốc · đổi hàng (5 Nhịp) hoặc mở rộng lưới (chế độ cũ) · tẩy một thẻ · kiếm pháp · tiếp tục.
        /// Mỗi nút bị khoá khi không đủ điều kiện (thiếu Bạc, túi thuốc đầy, bộ bài chỉ còn 12 lá...) và có chú giải khi rê chuột (<c>Tip</c>).
        /// </summary>
        void BuildShopServices(Run r)
        {
            float x=ServicesX+25,y=ServicesY;
            K.Panel(screenLayer,"panel_paper",ServicesX,ServicesY,450,ServicesHeight);
            K.Title(screenLayer,"Dịch vụ",ServicesX,y+12,450,40,30,Art.TextOnDark);

            // 1. Gói thuốc: mua một lần mỗi lần ghé, cần còn chỗ trong túi thuốc.
            bool potionSold=r.shopSold.Contains("med");
            int potionPrice=game.PotionPackPrice;
            bool potionRoom=Inventory.PotionCount(r)<Inventory.PotionCap(data,r);
            var potionButton=K.Button(screenLayer,"Gói thuốc · "+potionPrice,x,y+90,400,66,Btn.Jade,()=>
            {
                bool bought=game.Buy("med",potionPrice,()=>{Inventory.AddPotion(data,r,0);Inventory.AddPotion(data,r,3);});
                if(bought)Sfx.Play("coin");
                Dirty();
            },!potionSold&&potionRoom&&r.silver>=potionPrice,21,Art.UI("potion_0"));
            Tip.Attach(potionButton.gameObject,"Gói thuốc|+1 Kim Sang Dược, +1 Giải Độc Đan (trong giới hạn túi "+Inventory.PotionCount(r)+"/"+Inventory.PotionCap(data,r)+").");

            // 2. Khung 5 Nhịp: Đổi hàng. Chế độ cũ: Mở rộng lưới Hành Trang.
            if(Journey.BeatMode)
            {
                int rerollPrice=ItemsV3.RerollPrice(data,r);
                var rerollButton=K.Button(screenLayer,"Đổi hàng · "+(rerollPrice==0?"miễn phí":rerollPrice.ToString()),x,y+225,400,66,Btn.Jade,()=>
                {
                    if(game.Reroll())Sfx.Play("draw");
                    Dirty();
                },r.silver>=rerollPrice,21);
                Tip.Attach(rerollButton.gameObject,"Đổi hàng|Thay toàn bộ hàng đang bày (đồ và thẻ). Giá tăng 5 Bạc mỗi lần trong lượt ghé này (Túi Gấm: lần đầu miễn phí · Thương Hội Lệnh: −50%).");
            }
            else
            {
                int expandPrice=game.ExpandPrice;
                var expandButton=K.Button(screenLayer,"Mở rộng lưới · "+expandPrice,x,y+225,400,66,Btn.Jade,()=>
                {
                    if(game.Pay(expandPrice)){r.expansion++;Sfx.Play("coin");}
                    Dirty();
                },r.expansion<3&&r.silver>=expandPrice,21,Art.UI("ic_bag"));
                Tip.Attach(expandButton.gameObject,"Mở rộng Hành Trang|Lần 1 mở 4 góc khóa, lần 2 thêm hàng, lần 3 thêm cột. Thủ lĩnh cũng tặng một lần mở rộng.");
            }

            // 3. Tẩy một thẻ: mở bảng chọn thẻ để bỏ, bộ bài giữ tối thiểu 12 lá.
            int removePrice=game.RemovePrice;
            var removeButton=K.Button(screenLayer,"Tẩy một thẻ · "+removePrice,x,y+360,400,66,Btn.Dark,()=>{returnScreen="shop";OpenOverlay("remove");},r.deck.Count>12&&r.silver>=removePrice,21);
            Tip.Attach(removeButton.gameObject,"Tẩy thẻ|Bỏ 1 thẻ khỏi bộ bài (tối thiểu 12 thẻ).");

            // 4. Kiếm pháp: mở bảng bán chiêu (mua bằng Bạc hoặc đặt cược vòng quay); đếm số chiêu còn chưa học/chưa mua.
            int movesLeft=game.ShopMoves().Count(m=>!game.KnowsMove(m)&&!r.shopSold.Contains("m"+m.id));
            var movesButton=K.Button(screenLayer,"Kiếm pháp · "+movesLeft+" chiêu",x,y+495,400,66,Btn.Gold,()=>{moveMentor=false;OpenOverlay("moves");},movesLeft>0,21,Art.UI("ic_book"));
            Tip.Attach(movesButton.gameObject,"Kiếm pháp|Mua chiêu bằng Bạc. Thiếu Bạc thì đặt cược vòng quay: tỉ lệ thắng theo số Bạc đặt so với giá chiêu.");

            // 5. Rời cửa hàng: hoàn thành nút này, về bản đồ.
            K.Button(screenLayer,"Tiếp tục tuyến đường",x,y+672,400,76,Btn.Red,()=>{game.Complete();Dirty();},true,24);
        }
        /// <summary>Nhãn giá: đồng xu và số Bạc. Xám khi đã bán, xanh sáng khi đủ tiền, đỏ nhạt khi thiếu tiền (phản hồi UX: nhìn màu biết mua được không).</summary>
        void PriceTag(float x,float y,int price,bool sold)
        {
            K.Img(screenLayer,Art.UI("ic_coin"),x,y,36,36);
            Color color=sold?Art.Muted:(game.run.silver>=price?Art.Bright:Art.Hex(0xFF7060));
            K.Txt(screenLayer,sold?"Đã bán":price.ToString(),x+40,y,80,36,24,color,TextAnchor.MiddleLeft,Art.Heavy,1.4f);
        }

        // ------------------------------------------------------------- REST
        void BuildRest()
        {
            var r=game.run;
            Header("Trạm nghỉ","Cổ tùng bên đường. Chỉ chọn một.");
            K.Img(screenLayer,Art.UI("map_rest"),810,230,300,300).gameObject.AddComponent<Throb>();
            float y=600;int heal=game.RestHeal;
            var curse=r.gear.FirstOrDefault(g=>data.Item(g.id).Cursed);
            float x0=curse!=null?240:460,step=curse!=null?500:540;
            K.Button(screenLayer,"Tĩnh tọa",x0,y,460,120,Btn.Jade,()=>{Sfx.Play("coin");game.Rest();Dirty();},r.hp<r.maxHp,40);
            K.Txt(screenLayer,"Hồi "+heal+" Sinh lực ("+r.hp+" → "+Math.Min(r.maxHp,r.hp+heal)+")",x0,y+128,460,36,21,Art.Paper,TextAnchor.MiddleCenter,Art.Light,1.2f);
            bool canUp=r.deck.Any(c=>!c.upgraded);
            K.Button(screenLayer,"Luyện kiếm",x0+step,y,460,120,Btn.Red,()=>{returnScreen="rest";OpenOverlay("upgrade");},canUp,40);
            K.Txt(screenLayer,"Nâng cấp 1 thẻ theo dòng \"Khi nâng cấp\" của lá",x0+step,y+128,460,36,21,Art.Paper,TextAnchor.MiddleCenter,Art.Light,1.2f);
            if(curse!=null)
            {
                var it=data.Item(curse.id);
                K.Button(screenLayer,"Trừ nguyền",x0+step*2,y,460,120,Btn.Dark,()=>{Sfx.Play("page");game.Purge(curse);Dirty();},true,40);
                K.Txt(screenLayer,"Bỏ "+it.name+" thay cho lượt nghỉ",x0+step*2,y+128,460,36,21,Art.Paper,TextAnchor.MiddleCenter,Art.Light,1.2f);
            }
            if(Journey.BeatMode)
            {
                K.Button(screenLayer,"Không dừng chân",760,y+220,400,60,Btn.Dark,()=>{game.Complete();Dirty();},true,22);
            }
            else K.Button(screenLayer,"Không dừng chân",760,y+220,400,60,Btn.Dark,()=>{game.Complete();Dirty();},true,22);
        }

        // ------------------------------------------------------------- MENTOR
        void BuildMentor()
        {
            Header("Người hướng dẫn","Mọi kiếm pháp và Tuyệt Học, rẻ hơn Thương nhân 15%. Thiếu Bạc? Đặt cược vòng quay.");
            var npc=Art.Get("Chars/npc_mentor");
            if(npc!=null)K.Fit(screenLayer,npc,40,280,380,720);
            var list=data.moves.Where(m=>!game.KnowsMove(m)).OrderBy(m=>m.ultimate).ThenBy(m=>game.MovePrice(m,true)).ToList();
            MoveList(screenLayer,440,240,1440,700,list,true);
            K.Button(screenLayer,"Tiếp tục tuyến đường",1480,960,400,66,Btn.Red,()=>{game.Complete();Dirty();},true,22);
        }
        // review: tell the player what a reward card is FOR (which kiếm pháp it completes) instead of a flat "not used"
        string CardHint(string id)
        {
            var run=game.run;
            Func<MoveDef,bool> Uses=m=>m.slots.Any(sl=>sl.Split('|').Contains(id));
            Func<MoveDef,bool> Known=m=>m.ultimate?run.ultimate==m.id:run.learned.Contains(m.id);
            Func<MoveDef,int> Have=m=>m.slots.Count(sl=>run.deck.Any(d=>sl.Split('|').Contains(d.id)));
            var known=data.moves.Where(m=>Known(m)&&Uses(m)).OrderBy(m=>m.slots.Length-Have(m)).ToList();
            if(known.Count>0){var m=known[0];int h=Have(m),need=m.slots.Length;bool fills=!run.deck.Any(d=>m.slots.Any(sl=>sl.Split('|').Contains(id)&&sl.Split('|').Contains(d.id)));
                return "<color=#9FD18B>Nối chiêu "+m.name+"</color>\n"+(fills?"bộ bài "+h+"/"+need+" → "+(h+1)+"/"+need+(h+1==need?" · ĐỦ CHIÊU":""):"thêm bản dự phòng ("+h+"/"+need+" lá)")+(known.Count>1?" · +"+(known.Count-1)+" chiêu khác":"");}
            var other=data.moves.Where(m=>!Known(m)&&Uses(m)).ToList();
            if(other.Count>0)return "<color=#E8C46A>Dùng trong "+other[0].name+"</color>\n(chưa học · Người hướng dẫn)"+(other.Count>1?" · +"+(other.Count-1)+" chiêu":"");
            return "Lá đơn — không thuộc kiếm pháp nào";
        }
        // ------------------------------------------------------------- EVENT
        static readonly string[] EvNames={"Thương đội sống sót","Đệ tử bị thương","Bí kíp không hoàn chỉnh","Tù binh Hắc Thiên","Cao nhân thử kiếm","Lò rèn bỏ hoang","Huyết khế dưới miếu","Bia đá Ma Nhãn","Linh tuyền trong động","Gánh hàng rong","Võ đài làng","Sòng bạc bên bến","Thần binh dưới hồ băng","Ma kiếm khát máu","Cao thủ ẩn danh","Đan lô cấm thuật","Thầy bói mù","Miếu hiến tế","Ván cờ đầu sông"};
        static readonly string[] EvStories={
            "Bánh xe gãy bên đường. Một thương nhân run rẩy kể về những người áo đen bắt võ giả còn sống. Ông nhờ Thanh Phong hộ tống qua khe núi.",
            "Một đệ tử xa lạ tựa bên cổ tùng, tay vẫn giữ thanh kiếm mẻ. Trong hành nang của chàng còn một chiếc đai Hồi Phong, nhưng thuốc đã cạn.",
            "Giữa những trang giấy cháy sém còn ba đường kiếm liền nhau. Hoành Trảm, Hồi Kiếm, Trực Thứ — mai hoa nở từ sự nối tiếp.",
            "Người bị trói dưới mái đình biết đường vào phân đàn. Nhưng toán tuần tra đã xuất hiện phía sau triền núi.",
            "Một lão kiếm khách đứng giữa cầu đá. “Có kiếm phổ trong tay chưa chắc đã hiểu kiếm. Qua được đường kiếm của ta rồi hãy đi.”",
            "Lò rèn nguội lạnh, đe sắt vẫn còn. Nếu chịu thức trắng nhóm lửa, có thể mài lại vài đường kiếm cho sắc hơn — nhưng khói than làm khí huyết hao tổn.",
            "Sau bàn thờ đổ nát là một viên kiếm hoàn đỏ thẫm, khắc lời thề máu. Kẻ cầm nó ra đòn nặng hơn, nhưng mạch máu cũng theo đó mà rỉ ra.",
            "Tấm bia khắc con mắt dọc, ai nhìn lâu sẽ thấy trước đường kiếm của đối phương. Dưới chân bia, một viên đá đen đang khẽ đập như tim.",
            "Hang đá ẩm, giữa là một mạch suối tỏa hơi ấm. Người giữ động đòi chút bạc trà nước. Ngâm mình đủ lâu, gân cốt dẻo dai hẳn.",
            "Người bán rong mặc áo vá nhìn hành trang của bạn rất lâu. “Đổi cho ta một món cũ, ta đưa thứ tốt hơn. Lời lỗ tự chịu.”",
            "Dân làng dựng võ đài, treo thưởng cho ai đánh thắng hai tay đấm thuê của Hắc Thiên đang ăn hiếp chợ phiên.","Chiếc thuyền hoa neo bên bến, tiếng xúc xắc lạch cạch sau rèm. Chủ sòng mời một ván: “Ra chẵn thì tiền đôi rưỡi, ra lẻ thì để lại túi bạc.”","Dưới lớp băng mỏng là ánh sáng xanh của một thanh kiếm cổ. Nước lạnh cắt da, lặn xuống có thể vớt được thần binh, cũng có thể chỉ mang về một vết bỏng băng.","Thanh kiếm cắm giữa đống xương rỉ máu dù không ai chạm vào. Nó thì thầm sức mạnh, đổi lại một phần sinh khí của người cầm.","Một kiếm khách đội nón lá chắn ngang đường, không xưng danh. “Ta chỉ ra tay một lần. Thắng ta, thứ trong bọc này là của ngươi.”","Lò đan bỏ dở còn âm ỉ lửa, bên cạnh là phương thuốc bị gạch xóa. Luyện thành thì gân cốt bền bỉ hơn, luyện hỏng thì nội phủ tổn thương.","Ông lão mù ngồi xếp bằng, gõ ống quẻ. “Hai mươi bạc một quẻ. Cát hung tự chịu, lão chỉ nói điều trời bảo.”","Miếu thần núi khói hương nghi ngút. Lời đồn rằng ai dâng một vật mình mang theo, thần sẽ ban lại thứ quý hơn — có khi quý hơn nhiều.","Lão ngư phủ bày bàn cờ trên tảng đá. “Thắng ta thì ta chỉ cho vài đường kiếm. Thua thì để lại một chiêu trong bí kíp của ngươi.”"};
        static readonly string[] EvYes={"Hộ tống: +30 Bạc, trận kế thêm 1 địch","Tặng 1 Kim Sang: nhận Hồi Phong Đai","Lĩnh hội Mai Ảnh + thêm Hồi Kiếm","Giải cứu: -7 Sinh lực, +30 Bạc","Đối luyện tinh anh: phần thưởng tinh anh",
            "Rèn suốt đêm: nâng cấp 2 thẻ, -8 Sinh lực","Ký huyết khế: nhận Huyết Khế Kiếm Hoàn (nguyền rủa)","Cầm viên đá: nhận Ma Nhãn Thạch (nguyền rủa)","Trả 25 Bạc: +5 Sinh lực tối đa","Đổi 1 vật thường lấy 1 vật Hiếm ngẫu nhiên","Lên đài: đánh nhóm địch khó, +20 Bạc","Cược 40 Bạc: 50% được 100 Bạc","Lặn xuống: 50% vật phẩm Vàng, 50% −20 Sinh lực","Nhận vật phẩm Đỏ, −10 Sinh lực tối đa","Đấu cao thủ (+50% máu): thêm 1 vật phẩm Vàng","Uống đan: 50% +10 hoặc −12 Sinh lực tối đa","Trả 20 Bạc: 45 Bạc, vật Cam, hoặc gặp hạn","Hiến món rẻ nhất: nhận món cao hơn 1–2 bậc","Đánh cờ: 50% nâng cấp 3 thẻ, 50% mất 1 thẻ"};
        static readonly string[] EvNo={"Nhận 20 Bạc chỉ đường","Nghỉ chân: +5 Sinh lực","Đổi lấy 15 Bạc","Thu bằng chứng: +12 Bạc","Lắng nghe: hồi 8 Sinh lực",
            "Bán sắt vụn: +15 Bạc","Rời đi: +6 Sinh lực","Chép bia: +15 Bạc","Uống nước suối: +10 Sinh lực","Bán vài món lặt vặt: +15 Bạc","Xem đài: nhận 1 Giải Độc Đan","Rời đi","Nhặt bạc rơi: +10 Bạc","Phong ấn: +15 Bạc","Lui bước: +6 Sinh lực","Hơ tay bên lò: +8 Sinh lực","Không xem quẻ","Thắp nhang: +12 Bạc","Xem cờ: +10 Bạc"};
        static readonly string[] EvArt={"enemy_bandit","char_hero","card_hoanh","enemy_guard","enemy_elite","char_hero","enemy_blood","enemy_elite","char_hero","npc_merchant","enemy_bandit","npc_merchant","char_hero","enemy_blood","enemy_elite","char_hero","npc_mentor","char_hero","npc_mentor"};
        void BuildEvent()
        {
            int i=Mathf.Clamp(game.eventIndex,0,EvNames.Length-1);
            K.Panel(screenLayer,"panel_paper",200,170,1520,820);
            var frame=K.Panel(screenLayer,"panel_dark",240,210,620,740);
            var bg=Art.Get("Bg/bg_ch"+(game.run.chapter+1))??Art.Get("Bg/bg_ch1");
            var ill=K.Node(screenLayer,"ill",260,230,580,700);ill.gameObject.AddComponent<RectMask2D>();
            if(bg!=null)K.Img(ill,bg,-340,0,700*bg.rect.width/bg.rect.height,700);
            var fig=EvArt[i].StartsWith("card_")?Art.Get("Cards/"+EvArt[i]):Art.Get("Chars/"+EvArt[i]);
            if(fig==null&&EvArt[i].StartsWith("npc_"))fig=Art.Get("Chars/char_hero");
            if(fig!=null){if(EvArt[i].StartsWith("card_"))K.Img(ill,fig,40,200,500,312);else K.Fit(ill,fig,40,120,500,580);}
            if(i==6||i==7)
            {
                var it=data.Item(Journey.BeatMode?ItemsV3.Id(i==6?35:51):i==6?"bloodpill":"eye");
                var ic=K.Img(ill,Art.ItemIcon(it),380,40,160,160,Art.ItemTint(it));ic.preserveAspect=true;
            }
            K.Title(screenLayer,EvNames[i],900,220,780,80,54,Art.TextOnDark,TextAnchor.MiddleLeft);
            var stTxt=EvStories[i];if(Journey.BeatMode){if(i==1)stTxt=stTxt.Replace("một chiếc đai Hồi Phong","một đôi Hộ Uyển Da");if(i==6)stTxt=stTxt.Replace("một viên kiếm hoàn đỏ thẫm, khắc lời thề máu. Kẻ cầm nó ra đòn nặng hơn","một lá chiến kỳ đỏ thẫm, thêu lời thề máu. Kẻ mang nó càng cận kề cái chết càng ra đòn nặng");}
            var story=K.Txt(screenLayer,stTxt,900,320,770,300,27,Art.Hex(0x3A2E20),TextAnchor.UpperLeft,Art.Light);
            story.resizeTextForBestFit=true;
            if(i==6||i==7){var it=data.Item(Journey.BeatMode?ItemsV3.Id(i==6?35:51):i==6?"bloodpill":"eye");var et=K.Txt(screenLayer,it.name+": "+it.description+(Journey.BeatMode?(i==6?" Giá: −6 Sinh lực tối đa.":" Giá: −8 Sinh lực tối đa."):""),966,606,704,72,21,Art.Hex(0x5A2A7A),TextAnchor.MiddleLeft,Art.Heavy);et.resizeTextForBestFit=true;et.resizeTextMaxSize=21;et.resizeTextMinSize=14;
                // 04/11 UX: vật phẩm nhận được là điều người chơi cần biết nhất → khung riêng có hình vật phẩm, chữ to hơn (trước: dòng tím 18 px lạc giữa khoảng trống)
                var evBox=K.Rect(screenLayer,900,602,770,80,new Color(.42f,.2f,.55f,.12f));evBox.transform.SetSiblingIndex(evBox.transform.GetSiblingIndex()-1);
                K.Img(screenLayer,Art.ItemIcon(it),908,610,52,64,Art.ItemTint(it)).preserveAspect=true;}
            bool can=game.EventCan(i,true);
            var yes=K.Button(screenLayer,Journey.BeatMode&&i==1?"Tặng 1 Kim Sang: nhận Hộ Uyển Da":Journey.BeatMode&&i==6?"Ký huyết khế: nhận Tử Chiến Kỳ, −6 Sinh lực tối đa":Journey.BeatMode&&i==7?"Cầm viên đá: nhận Vô Ảnh Bộ, −8 Sinh lực tối đa":Journey.BeatMode&&i==9?"Đổi món phẩm thấp nhất lấy món cao hơn 1 bậc":EvYes[i],900,690,770,96,Btn.Red,()=>{if(Journey.EventWheel(i)!=null){evWheel=i;evResult="";wheelOffset=0;OpenOverlay("evwheel");}else{game.Event(true);Dirty();}},can,25);
            if(!can)Tip.Attach(yes.gameObject,"Chưa đủ điều kiện|"+(i==1?"Cần 1 Kim Sang Dược.":i==8?"Cần 25 Bạc.":i==11?"Cần 40 Bạc.":i==16?"Cần 20 Bạc.":i==17?"Cần một vật phẩm trong hành trang.":i==18?"Bộ bài cần hơn 12 thẻ.":"Cần một vật thường để đổi."));
            K.Button(screenLayer,EvNo[i],900,810,770,96,Btn.Dark,()=>{game.Event(false);Dirty();},true,25);
        }

        // ------------------------------------------------------------- END
        void BuildEnd()
        {
            bool win=game.outcome=="KIẾM LỘ VIÊN THÀNH";
            K.Img(screenLayer,Art.UI("vignette"),0,0,1920,1080);
            K.Title(screenLayer,game.outcome,0,180,1920,140,104,win?Art.Bright:Art.Hex(0xE8584A));
            K.Txt(screenLayer,win?"Tây Lộ Phân Đàn đã sụp đổ. Thanh Phong gửi bằng chứng về Hoa Sơn.\nPhía sau màn sương, Hắc Thiên Thánh Giáo thực sự đã trở lại.":"Kiếm lộ dừng lại, điều đã học vẫn còn.\nMột hành trình mới mở ra lựa chọn mới tại Hoa Sơn Kiếm Các.",260,340,1400,140,30,Art.Paper,TextAnchor.MiddleCenter,Art.Light,1.4f);
            if(game.run!=null)
            {
                var r=game.run;
                K.Panel(screenLayer,"panel_dark",520,500,880,240);
                K.Txt(screenLayer,"Chương "+(r.chapter+1)+" / 5 · tầng "+(r.row+1)+"\nThắng "+r.wins+" trận ("+r.elites+" tinh anh) · "+r.deck.Count+" thẻ · "+r.learned.Count+" chiêu · "+r.gear.Count+" vật",540,516,840,120,26,Art.Paper,TextAnchor.MiddleCenter,Art.Heavy);
                string unlock=win&&r.balance!=null&&r.balance.id!="easy"&&game.meta.ascension>r.ascension?"Đã mở Kiếm Cảnh "+game.meta.ascension+": "+Ascension.Rules[game.meta.ascension]:"Kiếm Các: Mai Hoa Sơ Lộ mở sau hành trình đầu; Triều Dương sau thủ lĩnh đầu.";
                K.Txt(screenLayer,unlock,540,650,840,60,19,Art.Gold,TextAnchor.MiddleCenter,Art.Light);
            }
            K.Button(screenLayer,"Về Hoa Sơn Kiếm Các",460,800,480,90,Btn.Paper,()=>{game.screen="menu";Dirty();},true,28);
            K.Button(screenLayer,"Hành trình mới",980,800,480,90,Btn.Red,()=>{game.New();Dirty();},true,28);
        }

        // ------------------------------------------------------------- DECK (screen kept for old navigation)
        void BuildDeck(){game.screen=returnScreen;OpenOverlay("deck");}
    }
}

// ===== kiếm pháp shop + upgrade wheel (replaces Tàn Trang) =====
namespace HoaSon.UI
{
    public partial class GameUI
    {
        bool moveMentor;string wheelMove="";bool wheelMentor;int wheelStake;bool wheelSpinning;
        void MoveList(Transform parent,float x0,float y0,float w,float h,List<MoveDef> list,bool mentor)
        {
            var r=game.run;
            float cw=(w-40)/3,ch=236;
            var content=Scroll(parent,x0,y0,w,h,((list.Count+2)/3)*(ch+14)+20,true);
            if(list.Count==0)K.Txt(content,"Đã học hết kiếm pháp ở đây.",0,40,w,60,26,Art.Paper,TextAnchor.MiddleCenter,Art.Title);
            for(int i=0;i<list.Count;i++)
            {
                var m=list[i];float x=10+(i%3)*(cw+10),y=10+(i/3)*(ch+14);
                bool known=game.KnowsMove(m),sold=!mentor&&r.shopSold.Contains("m"+m.id);
                int price=game.MovePrice(m,mentor);
                K.Panel(content,m.ultimate?"panel_dark":"panel_paper",x,y,cw,ch,known||sold?new Color(.7f,.68f,.62f):Color.white);
                Color ink=m.ultimate?Art.Cream:Art.TextOnDark;
                K.Title(content,m.name,x+18,y+12,cw-36,38,28,m.ultimate?Art.Bright:Art.Red,TextAnchor.MiddleLeft);
                var info=K.Txt(content,(m.ultimate?"TUYỆT HỌC · ":m.group+" · ")+m.slots.Length+" lá · "+MoveText(m),x+18,y+52,cw-36,46,15,m.ultimate?Art.Gold:Art.Hex(0x6A5030),TextAnchor.UpperLeft,Art.Heavy);info.resizeTextForBestFit=true;info.resizeTextMaxSize=15;info.resizeTextMinSize=10;
                var st=K.Txt(content,SlotNames(m),x+18,y+100,cw-36,26,15,ink,TextAnchor.MiddleLeft,Art.Body);st.resizeTextForBestFit=true;st.resizeTextMaxSize=15;st.resizeTextMinSize=10;
                int have=m.slots.Count(sl=>sl.Split('|').Any(c=>r.deck.Any(d=>d.id==c)));
                K.Txt(content,"<color=#"+(have==m.slots.Length?"3E7A5E":"A8322A")+">Bộ bài có "+have+"/"+m.slots.Length+" lá cần</color>",x+18,y+128,cw-36,22,13,ink,TextAnchor.MiddleLeft,Art.Heavy);
                var tag=K.Img(content,Art.UI("ic_coin"),x+18,y+160,30,30);
                K.Txt(content,price.ToString(),x+52,y+156,90,38,26,r.silver>=price?ink:Art.ThemeSonBright,TextAnchor.MiddleLeft,Art.Title,m.ultimate?1.6f:0f);
                var mm=m;
                if(known||sold){K.Txt(content,known?"ĐÃ HỌC":"ĐÃ BÁN",x+cw-210,y+168,190,44,22,Art.Jade,TextAnchor.MiddleCenter,Art.Title);continue;}
                var buy=K.Button(content,"Mua",x+cw-226,y+176,100,48,Btn.Red,()=>{if(game.BuyMove(mm.id,mentor)){Sfx.Play("coin");Banner("Lĩnh hội: "+mm.name,Art.Bright,.7f);}Dirty();},r.silver>=price,20);
                var spin=K.Button(content,"Vòng quay",x+cw-118,y+176,104,48,Btn.Gold,()=>{wheelMove=mm.id;wheelMentor=mentor;wheelStake=Math.Max(1,Math.Min(r.silver,price/2));OpenOverlay("wheel");},r.silver>=1,16);
                Tip.Attach(spin.gameObject,"Vòng quay|Đặt bao nhiêu Bạc tùy bạn. Tỉ lệ thắng = Bạc đặt ÷ giá × 90% (tối đa 90%). Thắng: học chiêu. Thua: mất số Bạc đã đặt.");
            }
        }
        void OverlayMoves()
        {
            K.Title(overlayLayer,"Kiếm pháp của Thương nhân",0,40,1920,80,56,Art.Paper);
            K.Txt(overlayLayer,"Đủ Bạc thì mua thẳng. Thiếu thì đặt cược vòng quay — tỉ lệ theo số Bạc bạn đặt so với giá chiêu.",300,112,1320,36,22,Art.Gold,TextAnchor.MiddleCenter,Art.Light);
            MoveList(overlayLayer,180,170,1560,740,game.ShopMoves(),false);
            K.Button(overlayLayer,"Đóng · Esc",1640,960,220,60,Btn.Red,CloseOverlay,true,22);
        }
        static Texture2D wheelTex;
        static readonly Color WinCol=new Color(.36f,.78f,.42f),LoseCol=new Color(.55f,.16f,.13f),MidCol=new Color(.85f,.66f,.25f);
        // segments laid clockwise from offDeg (0 = top); colours per segment
        Sprite WheelSprite(float[] fr,Color[] cols,float offDeg)
        {
            int N=512;if(wheelTex==null){wheelTex=new Texture2D(N,N,TextureFormat.RGBA32,false);wheelTex.wrapMode=TextureWrapMode.Clamp;}
            var px=new Color32[N*N];float c=(N-1)/2f;
            var edges=new List<float>();float acc=0;foreach(var f in fr){edges.Add(acc*360);acc+=f;}
            for(int y=0;y<N;y++)for(int x=0;x<N;x++)
            {
                float dx=(x-c)/c,dy=(y-c)/c,r=Mathf.Sqrt(dx*dx+dy*dy);
                if(r>1||r<.62f){px[y*N+x]=new Color32(0,0,0,0);continue;}
                float ang=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg-offDeg;ang=Mathf.Repeat(ang,360);
                int k=0;float a2=0;for(int i=0;i<fr.Length;i++){if(ang>=a2&&ang<a2+fr[i]*360){k=i;break;}a2+=fr[i]*360;k=i;}
                Color col=cols[Mathf.Min(k,cols.Length-1)];
                if(r>.95f||r<.66f)col=new Color(.12f,.08f,.06f);
                else if(edges.Any(e=>Mathf.Abs(Mathf.DeltaAngle(ang,e))<.8f))col=Color.white;
                else if(((int)(ang/10))%2==0)col*=.92f;
                col.a=1;px[y*N+x]=col;
            }
            wheelTex.SetPixels32(px);wheelTex.Apply();
            return Sprite.Create(wheelTex,new Rect(0,0,N,N),new Vector2(.5f,.5f),100);
        }
        float wheelOffset;RectTransform wheelRing,wheelPointer;
        // drag the ring with the mouse to move the coloured zones (odds unchanged)
        void OffsetControls(float x,float y,float w,Action rebuild)
        {
            K.Txt(overlayLayer,"⟲ Giữ chuột và kéo vòng để xoay vị trí vùng màu (không đổi tỉ lệ)",x,y+6,w,40,16,Art.Hex(0x6A5030),TextAnchor.MiddleCenter,Art.Heavy);
        }
        void TurnRing(float d)
        {
            if(wheelSpinning||wheelRing==null)return;
            float from=wheelOffset;wheelOffset=Mathf.Repeat(wheelOffset+d,360);float to=from+d;var ring=wheelRing;
            Sfx.Play("card",.4f,1.3f);
            Tw.Run(.25f,k=>{if(ring)ring.localRotation=Quaternion.Euler(0,0,-Mathf.Lerp(from,to,Tw.OutCubic(k)));});
        }
        RectTransform DrawWheel(float wx,float wy,float ws,float[] fr,Color[] cols)
        {
            K.Img(overlayLayer,Dot(),wx-20,wy-20,ws+40,ws+40,new Color(0,0,0,.18f));
            var ring=K.Img(overlayLayer,WheelSprite(fr,cols,0),wx,wy,ws,ws).rectTransform;
            ring.localRotation=Quaternion.Euler(0,0,-wheelOffset);wheelRing=ring;
            ring.GetComponent<Image>().raycastTarget=true;
            var drag=ring.gameObject.AddComponent<RingDrag>();
            drag.onTurn=d=>{if(wheelSpinning||!ring)return;wheelOffset=Mathf.Repeat(wheelOffset+d,360);ring.localRotation=Quaternion.Euler(0,0,-wheelOffset);};
            drag.onEnd=()=>{if(!wheelSpinning)Sfx.Play("card",.4f,1.3f);};
            K.Img(overlayLayer,Dot(),wx+ws/2-40,wy+ws/2-40,80,80,new Color(.15f,.1f,.08f));
            // fixed pointer at the top of the wheel
            var ptr=K.Node(overlayLayer,"pointer",wx+ws/2-30,wy-34,60,90);
            K.Rect(ptr,22,0,16,70,new Color(.95f,.9f,.75f));
            var tip=K.Rect(ptr,16,52,28,28,new Color(.85f,.2f,.15f));tip.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            K.Img(ptr,Dot(),10,-8,40,40,Art.Bright);
            wheelPointer=ptr;
            return ring;
        }
        // the RING spins (pointer fixed at the top) and stops with the drawn roll under the pointer
        void SpinNeedle(RectTransform ring,float roll,Action done)
        {
            float start=wheelOffset;
            float land=Mathf.Repeat(-roll*360-start,360);           // extra clockwise turn that brings roll under the pointer
            float target=start+360*6+land;float last=start;var ptr=wheelPointer;
            Tw.Run(3.6f,k=>{if(!ring)return;float e=1-Mathf.Pow(1-k,4);float a=Mathf.Lerp(start,target,e);ring.localRotation=Quaternion.Euler(0,0,-a);
                if(a-last>18){last=a;Sfx.Play("hover",.25f,1.4f);if(ptr)ptr.localRotation=Quaternion.Euler(0,0,12);}
                else if(ptr)ptr.localRotation=Quaternion.Lerp(ptr.localRotation,Quaternion.identity,.25f);},
                ()=>{wheelOffset=Mathf.Repeat(target,360);if(ptr)ptr.localRotation=Quaternion.identity;if(done!=null)done();});
        }
        void OverlayWheel()
        {
            var r=game.run;MoveDef m=data.moves.FirstOrDefault(x=>x.id==wheelMove);   // không có thì null → đóng hộp thoại (trước: dùng try/catch để thay cho kiểm tra null)
            if(m==null){CloseOverlay();return;}
            int price=game.MovePrice(m,wheelMentor);
            int maxStake=Math.Max(1,Math.Min(r.silver,Mathf.CeilToInt(price*Journey.WheelMax/Journey.WheelEdge)));
            wheelStake=Mathf.Clamp(wheelStake,1,maxStake);
            float chance=Journey.WheelChance(wheelStake,price);
            float W=1180,H=820,X=(1920-W)/2,Y=(1080-H)/2-10;
            K.Panel(overlayLayer,"panel_paper",X,Y,W,H);
            K.Title(overlayLayer,"Vòng quay kiếm pháp",X,Y+18,W,60,46,Art.Red);
            // wheel
            float wx=X+70,wy=Y+100,ws=500;
            var needle=DrawWheel(wx,wy,ws,new[]{chance,1-chance},new[]{WinCol,LoseCol});
            var pct=K.Txt(overlayLayer,Mathf.RoundToInt(chance*1000)/10f+"%",wx+ws/2-130,wy+ws/2-36,260,72,46,chance>=.5f?Art.Hex(0x7FE08A):Art.Bright,TextAnchor.MiddleCenter,Art.Title,2.4f);
            // info + stake
            float ix=X+620,iw=W-660;
            K.Title(overlayLayer,m.name,ix,Y+110,iw,46,36,Art.TextOnDark,TextAnchor.MiddleLeft);
            K.Txt(overlayLayer,MoveText(m),ix,Y+156,iw,50,16,Art.Hex(0x6A5030),TextAnchor.UpperLeft,Art.Heavy);
            K.Txt(overlayLayer,"Giá chiêu: <b>"+price+"</b> Bạc   ·   Bạn có: <b>"+r.silver+"</b> Bạc",ix,Y+214,iw,34,21,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Body);
            K.Txt(overlayLayer,"SỐ BẠC ĐẶT CƯỢC",ix,Y+262,iw,30,18,Art.Red,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
            K.Img(overlayLayer,Art.UI("ic_coin"),ix,Y+300,52,52);
            K.Txt(overlayLayer,wheelStake.ToString(),ix+60,Y+292,200,68,52,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Title);
            string[] lb={"−10","−1","+1","+10"};int[] dv={-10,-1,1,10};
            for(int i=0;i<4;i++){int d=dv[i];K.Button(overlayLayer,lb[i],ix+i*122,Y+372,112,52,Btn.Paper,()=>{if(wheelSpinning)return;wheelStake=Mathf.Clamp(wheelStake+d,1,maxStake);Sfx.Play("card",.5f);BuildOverlay();},!wheelSpinning,22);}
            string[] pl={"25%","50%","75%","Tối đa"};float[] pf={.25f,.5f,.75f,1f};
            for(int i=0;i<4;i++){float f=pf[i];K.Button(overlayLayer,pl[i],ix+i*122,Y+432,112,48,Btn.Dark,()=>{if(wheelSpinning)return;wheelStake=Mathf.Clamp(Mathf.RoundToInt(maxStake*f),1,maxStake);Sfx.Play("card",.5f);BuildOverlay();},!wheelSpinning,18);}
            K.Txt(overlayLayer,"Tỉ lệ = Bạc đặt ÷ giá × 90%, tối đa 90%.",ix,Y+486,iw,24,15,Art.Hex(0x6A5030),TextAnchor.UpperLeft,Art.Light);
            OffsetControls(wx,wy+ws+18,ws,BuildOverlay);
            var go=K.Button(overlayLayer,"QUAY · "+wheelStake+" Bạc",ix,Y+548,iw,76,Btn.Red,()=>SpinWheel(needle,pct,m,price),!wheelSpinning&&r.silver>=wheelStake&&wheelStake>=1,30);
            if(r.silver>=price)K.Button(overlayLayer,"Mua thẳng · "+price,ix,Y+636,iw/2-6,56,Btn.Jade,()=>{if(wheelSpinning)return;if(game.BuyMove(m.id,wheelMentor)){Sfx.Play("coin");CloseOverlay();Banner("Lĩnh hội: "+m.name,Art.Bright,.7f);}Dirty();},!wheelSpinning,20);
            K.Button(overlayLayer,"Đóng",r.silver>=price?ix+iw/2+6:ix,Y+636,r.silver>=price?iw/2-6:iw,56,Btn.Dark,()=>{if(!wheelSpinning){OpenOverlay(game.screen=="shop"?"moves":"");if(game.screen!="shop")CloseOverlay();}},!wheelSpinning,20);
        }
        void SpinWheel(RectTransform needle,Text pct,MoveDef m,int price)
        {
            if(wheelSpinning)return;
            float roll,chance;bool win=game.Gamble(m.id,wheelMentor,wheelStake,out roll,out chance);
            if(roll>=1&&!win){Dirty();return;}   // invalid stake
            wheelSpinning=true;Sfx.Play("draw");
            SpinNeedle(needle,roll,()=>{
                if(pct){pct.text=Loc.T(win?"TRÚNG!":"TRƯỢT");pct.color=win?Art.Hex(0x7FE08A):Art.Hex(0xFF6A5A);}
                Sfx.Play(win?"win":"hurt");if(win)Flash(new Color(.4f,1f,.5f,.25f),.5f);
                Tw.After(1.3f,()=>{wheelSpinning=false;
                    if(win){CloseOverlay();Banner("Lĩnh hội: "+m.name,Art.Bright,.8f);}
                    Dirty();});
            });
        }
        int evWheel=-1;string evResult="";
        void OverlayEventWheel()
        {
            var segs=Journey.EventWheel(evWheel);if(segs==null){CloseOverlay();return;}
            float W=1180,H=820,X=(1920-W)/2,Y=(1080-H)/2-10;
            K.Panel(overlayLayer,"panel_paper",X,Y,W,H);
            K.Title(overlayLayer,"Vòng quay · "+EvNames[evWheel],X,Y+18,W,60,42,Art.Red);
            var fr=segs.Select(z=>z.p).ToArray();var cols=segs.Select(z=>z.mood>0?WinCol:z.mood<0?LoseCol:MidCol).ToArray();
            float wx=X+70,wy=Y+100,ws=500;
            var needle=DrawWheel(wx,wy,ws,fr,cols);
            var mid=K.Txt(overlayLayer,"",wx+ws/2-140,wy+ws/2-36,280,72,40,Art.Bright,TextAnchor.MiddleCenter,Art.Title,2.4f);
            OffsetControls(wx,wy+ws+18,ws,BuildOverlay);
            float ix=X+620,iw=W-660;
            K.Txt(overlayLayer,"KẾT QUẢ CÓ THỂ",ix,Y+110,iw,30,18,Art.Red,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
            for(int k=0;k<segs.Length;k++)
            {
                float yy=Y+150+k*74;
                K.Rect(overlayLayer,ix,yy+8,40,40,cols[k]);
                K.Txt(overlayLayer,segs[k].label,ix+56,yy,iw-160,56,24,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Body);
                K.Txt(overlayLayer,Mathf.RoundToInt(segs[k].p*100)+"%",ix+iw-100,yy,100,56,28,Art.TextOnDark,TextAnchor.MiddleRight,Art.Title);
            }
            var res=K.Txt(overlayLayer,evResult,ix,Y+400,iw,120,22,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Body);
            if(evResult=="")
            {
                K.Button(overlayLayer,"QUAY",ix,Y+560,iw,80,Btn.Red,()=>{
                    if(wheelSpinning)return;wheelSpinning=true;screenLocked=true;Sfx.Play("draw");
                    game.Event(true);float roll=game.lastRoll;string note=game.notice;
                    float acc=0;int hit=segs.Length-1;for(int k=0;k<segs.Length;k++){acc+=segs[k].p;if(roll<acc){hit=k;break;}}
                    SpinNeedle(needle,roll,()=>{
                        if(mid){mid.text=Loc.T(segs[hit].label);mid.color=segs[hit].mood>0?Art.Hex(0x7FE08A):segs[hit].mood<0?Art.Hex(0xFF6A5A):Art.Bright;}
                        Sfx.Play(segs[hit].mood>0?"win":segs[hit].mood<0?"hurt":"coin");
                        if(segs[hit].mood>0)Flash(new Color(.4f,1f,.5f,.25f),.5f);
                        Tw.After(.9f,()=>{wheelSpinning=false;evResult=note;BuildOverlay();});
                    });
                },!wheelSpinning,34);
                K.Button(overlayLayer,"Thôi, không cược",ix,Y+656,iw,56,Btn.Dark,()=>{if(!wheelSpinning)CloseOverlay();},!wheelSpinning,20);
            }
            else K.Button(overlayLayer,"Tiếp tục",ix,Y+600,iw,80,Btn.Jade,()=>{evResult="";evWheel=-1;screenLocked=false;CloseOverlay();Dirty();},true,30);
        }
    }
}

namespace HoaSon.UI
{
    // turns a wheel by dragging around its centre; reports the clockwise change in degrees
    public class RingDrag:MonoBehaviour,UnityEngine.EventSystems.IBeginDragHandler,UnityEngine.EventSystems.IDragHandler,UnityEngine.EventSystems.IEndDragHandler
    {
        public System.Action<float> onTurn;public System.Action onEnd;float last;
        float Angle(UnityEngine.EventSystems.PointerEventData e)
        {
            var rt=(RectTransform)transform;Vector2 p;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rt.parent,e.position,null,out p);
            Vector2 c=rt.localPosition;var v=p-c;return Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg;
        }
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e){last=Angle(e);}
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e){float a=Angle(e);float d=Mathf.DeltaAngle(last,a);last=a;if(onTurn!=null)onTurn(-d);}
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e){if(onEnd!=null)onEnd();}
    }
}
