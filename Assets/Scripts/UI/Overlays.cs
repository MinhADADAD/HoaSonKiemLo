using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace HoaSon.UI
{
    public partial class GameUI
    {
        int helpPage;
        void BuildOverlay()
        {
            K.Clear(overlayLayer);
            if(overlay=="")return;
            var dim=K.Rect(overlayLayer,0,0,1920,1080,new Color(.03f,.025f,.02f,.985f),true);
            switch(overlay)
            {
                case "deck":OverlayDeck();break;
                case "book":OverlayBook();break;
                case "help":OverlayHelp();break;
                case "log":OverlayLog();break;
                case "settings":OverlaySettings();break;
                case "moves":OverlayMoves();break;
                case "wheel":OverlayWheel();break;
                case "evwheel":OverlayEventWheel();break;
                case "bag":invView=true;try{BuildInventory();}finally{invView=false;}break;
                case "confirm_menu":OverlayConfirm(false);break;
                case "confirm_quit":OverlayConfirm(true);break;
                case "remove":OverlayPick("Tẩy thẻ · "+game.RemovePrice+" Bạc","Chọn một thẻ để loại khỏi bộ bài (tối thiểu 12 thẻ).",false,i=>{if(game.Pay(game.RemovePrice)){game.run.deck.RemoveAt(i);game.notice="Đã tẩy thẻ.";Sfx.Play("page");}CloseOverlay();Dirty();});break;
                case "upgrade":OverlayPick("Luyện kiếm","Chọn một thẻ chưa nâng cấp. Tán Thức +2 chỉ số; trong chiêu +3% Tinh Thục.",true,i=>{game.run.deck[i].upgraded=true;Sfx.Play("coin");CloseOverlay();game.Complete();Dirty();});break;
            }
        }
        void Close(string label="Đóng · Esc"){K.Button(overlayLayer,label,1640,960,240,62,Btn.Dark,CloseOverlay,true,22);}

        void OverlayDeck()
        {
            var deck=game.run.deck;
            K.Title(overlayLayer,"Bộ bài · "+deck.Count+" thẻ",0,40,1920,80,56,Art.Paper);
            var sorted=deck.Select((c,i)=>new{c,i}).OrderBy(x=>data.Card(x.c.id).group).ThenBy(x=>data.Card(x.c.id).name).ToList();
            int cols=8;float cw=196,ch=275,gap=20;
            var content=Scroll(overlayLayer,90,140,1740,800,((sorted.Count+cols-1)/cols)*(ch+gap)+20,true);
            for(int k=0;k<sorted.Count;k++)
            {
                float x=16+(k%cols)*(cw+gap),y=10+(k/cols)*(ch+gap);
                var cv=CardView(content,sorted[k].c,x,y,cw,ch);
                var hit=K.Hit(cv,0,0,cw,ch);hit.gameObject.AddComponent<HoverScale>().amount=1.08f;
                AttachPeek(hit.gameObject,cv,sorted[k].c);
            }
            Close();
        }
        void OverlayPick(string title,string sub,bool onlyUnupgraded,Action<int> pick)
        {
            var deck=game.run.deck;
            K.Title(overlayLayer,title,0,40,1920,80,56,Art.Paper);
            K.Txt(overlayLayer,sub,300,110,1320,36,22,Art.Gold,TextAnchor.MiddleCenter,Art.Light);
            var list=deck.Select((c,i)=>new{c,i}).Where(x=>!onlyUnupgraded||!x.c.upgraded).ToList();
            int cols=8;float cw=196,ch=275,gap=20;
            var content=Scroll(overlayLayer,90,160,1740,780,((list.Count+cols-1)/cols)*(ch+gap)+20,true);
            for(int k=0;k<list.Count;k++)
            {
                float x=16+(k%cols)*(cw+gap),y=10+(k/cols)*(ch+gap);
                var item=list[k];
                var shown=onlyUnupgraded?new Card(item.c.id){upgraded=false}:item.c;
                var cv=CardView(content,shown,x,y,cw,ch);
                var hit=K.Hit(cv,0,0,cw,ch);hit.gameObject.AddComponent<HoverScale>().amount=1.08f;
                if(onlyUnupgraded)
                {
                    var h=hit.gameObject.AddComponent<Hover>();var holder=cv;var c=item.c;
                    // preview the upgraded version on hover
                    h.enter=()=>{if(!holder)return;var up=CardView(holder,new Card(c.id){upgraded=true},0,0,cw,ch,true);up.name="upgradePreview";up.GetComponentsInChildren<Graphic>().ToList().ForEach(g=>g.raycastTarget=false);};
                    h.exit=()=>{if(!holder)return;var p=holder.Find("upgradePreview");if(p)Destroy(p.gameObject);};
                }
                AttachPeek(hit.gameObject,cv,shown);
                int idx=item.i;
                K.Click(hit.gameObject,()=>{HidePeek();pick(idx);});
                hit.transform.SetAsLastSibling();
            }
            Close("Hủy");
        }
        void OverlayBook()
        {
            K.Title(overlayLayer,"Kiếm Phổ",0,40,1920,80,56,Art.Paper);
            K.Txt(overlayLayer,Journey.BeatMode?"Đặt các lá LIỀN NHAU trên khung nhịp đúng thứ tự → kiếm pháp nổ ở lá cuối: sát thương thưởng + hiệu ứng, mọi lá trong chiêu mạnh hơn. ◆ = đã học.":"Ghép thẻ đúng thứ tự để thành chiêu. ◆ = đã học. Thẻ nâng cấp trong chiêu cộng +3% Tinh Thục mỗi lá.",300,110,1320,36,21,Art.Gold,TextAnchor.MiddleCenter,Art.Light);
            var moves=data.moves.OrderByDescending(m=>Known(m)).ThenBy(m=>m.ultimate).ToList();
            var content=Scroll(overlayLayer,140,160,1640,780,moves.Count*150+20,true);
            for(int i=0;i<moves.Count;i++)
            {
                var m=moves[i];bool known=Known(m);
                float y=10+i*150;
                var p=K.Panel(content,m.ultimate?"panel_dark":"panel_paper",0,y,1620,138,known?Color.white:new Color(.8f,.78f,.72f));
                Color ink=m.ultimate?Art.Cream:Art.TextOnDark;
                K.Title(content,(known?"◆ ":"")+m.name,24,y+14,520,42,32,m.ultimate?Art.Bright:Art.Red,TextAnchor.MiddleLeft);
                K.Txt(content,Journey.BeatMode?(m.ultimate?"Tuyệt Học · ":m.group+" · ")+m.slots.Length+" lá\n"+MoveText(m):(m.ultimate?"Tuyệt Học · ":m.group+" · ")+m.beats+" Nhịp · "+m.cost+" Nội Lực · "+m.stance+" Thế\n"+MoveText(m),24,y+58,520,64,17,m.ultimate?Art.Gold:Art.Hex(0x6A5030),TextAnchor.UpperLeft,Art.Heavy);
                // slot chips
                for(int k=0;k<m.slots.Length;k++)
                {
                    var ids=m.slots[k].Split('|');var d=data.Card(ids[0]);
                    string label=string.Join(" / ",ids.Select(id=>data.Card(id).name));
                    float cx=560+k*170;
                    var chip=K.Img(content,Art.UI(d.group=="Bộ"?"btn_jade":d.group=="Thủ"?"btn_dark":d.group=="Khí"?"btn_gold":"btn_red",30),cx,y+16,160,50,d.group=="Thủ"?Art.Indigo*1.6f:Color.white,true,3f);
                    K.Txt(chip.transform,label,6,2,148,46,16,d.group=="Khí"?Art.TextOnLight:Color.white,TextAnchor.MiddleCenter,Art.Heavy,d.group=="Khí"?0:1.2f);
                    if(k<m.slots.Length-1)K.Txt(content,"›",cx+156,y+16,18,50,28,ink,TextAnchor.MiddleCenter,Art.Title);
                }
                if(!Journey.BeatMode)K.Txt(content,m.description,560,y+74,1040,56,17,ink,TextAnchor.UpperLeft,Art.Light);
                else{var fx=BeatEngine.MoveEffect(m);K.Txt(content,(m.damage>0?"Sát thương thưởng "+Mathf.RoundToInt(m.damage*BeatEngine.MoveK)+(m.hits>1?" chia "+m.hits+" đòn":"")+". ":"")+(fx!=""?"Hiệu ứng: "+fx+". ":"")+"Mỗi lá trong chiêu +"+Mathf.RoundToInt(BeatEngine.ChainK*m.slots.Length*100)+"% sát thương.",560,y+74,1040,56,17,ink,TextAnchor.UpperLeft,Art.Light);}
            }
            Close();
        }
        bool Known(MoveDef m){return game.run!=null&&(m.ultimate?game.run.ultimate==m.id:game.run.learned.Contains(m.id));}

        static readonly string[] HelpHeads={"Đọc thế trận","Tự ghép kiếm pháp","Kiếm Ý và Kiếm Tâm","Hành Trang: luật kề","Hành trình & độ khó"};
        static readonly string[] HelpBody={
            "Mỗi địch có ấn Ý Đồ trên đầu: biểu tượng, sát thương và số Nhịp còn lại. Thước Nhịp ở trên cho thấy ai ra đòn trước.\n\nChiêu của bạn xử lý trước, sau đó mọi địch giảm đếm Nhịp. Địch chạm 0 sẽ hành động theo thứ tự trái sang phải. Địch thường mở trận bằng chiêu tủ, sau đó đổi Ý Đồ ngẫu nhiên nhưng không lặp một chiêu quá hai lần liền.\n\nĐỡ Đòn hấp thụ sát thương và hết hạn cuối chu kỳ. Né chỉ tránh một đòn trực diện.",
            "Mỗi lá có một cơ chế riêng theo tên (Trực Thứ xuyên giáp, Hoành Trảm chém mọi địch, Hồi Kiếm trở lại tay…). Đánh một lá = Tán Thức. Ghép thành kiếm pháp: chiêu dùng chỉ số của chiêu, cộng thêm Ấn của từng lá trong chuỗi.\n\nNhấp các thẻ theo thứ tự. Tấn Bộ → Trực Thứ hoặc Điểm Kiếm tạo Thanh Phong Nhập Cốc. Thoái Bộ → Gạt Kiếm tạo Bạch Vân Hộ Thể. Gạt Kiếm → Điểm Kiếm tạo Tùng Gian Phản Kiếm.\n\nThẻ nối được chuỗi hiện tại sẽ phát sáng vàng. Cuộn giấy giữa màn hình cho biết chiêu sắp thành và lá cần nối.\n\nEnter: Xuất chiêu · Backspace: trả lá cuối · Esc: trả hết · Q: Biến Thế · W: Chờ 1 Nhịp · Tab: Kiếm Phổ · 1–4: dùng thuốc · ←/→: đổi mục tiêu.",
            "Kiếm Ý 0–6 (dãy kim cương). Chiêu định danh khác nhau, Phản Kiếm, Phá Thế và Liên Thế tạo Kiếm Ý. Đủ 6: nhận 1 Kiếm Tâm.\n\nKiếm Tâm chọn một: Nhất Niệm (-1 Nhịp), Vô Ngã (giảm 2 Nội Lực), Minh Kiếm (+20% sát thương và Phá Thế) — HOẶC dùng để thi triển Tuyệt Học đang mang.\n\nĐiều Tức hồi khí và giảm Khí Nghịch. Đạt 3 Khí Nghịch: mất 8 máu và 1 Nội Lực tối đa. Dùng thuốc tốn 1 Nhịp.",
            "Chỉ vật đặt trong lưới mới có tác dụng. Lưới 4×4 khóa bốn góc; thủ lĩnh và Thương nhân mở rộng thêm.\n\n1. KIẾM TUỆ phải nằm đúng ô nối ngay ngoài chuôi kiếm — mỗi kiếm chỉ có một ô nối.\n2. NGỌC cường hóa vật nằm ngay bên phải nó (✦): kiếm +2 sức mạnh, giáp/thuốc/bí kíp mạnh hơn.\n3. BỘ MÔN PHÁI: hai vật cùng Mai Hoa, Tùng Phong hoặc Triều Dương chạm cạnh nhau mở hiệu ứng bộ.\n\nVật Hiếm có điều kiện, Truyền thuyết đổi luật, Nguyền rủa mạnh nhưng có giá và chỉ bỏ được ở Trạm nghỉ. Túi thuốc chứa 4 (Dược Nang +2).",
            "Năm chương dài 8 / 10 / 10 / 10 / 6 tầng. Tầng đầu luôn là trận dễ, giữa chương có Bảo rương, ngay trước thủ lĩnh luôn có Trạm nghỉ. Tinh anh không xuất hiện trước tầng 4 và luôn né được.\n\nBa trận thường đầu chương là nhóm dễ; sau đó địch đi đôi. Địch chương sau khỏe hơn. Hạ thủ lĩnh: +5 Sinh lực tối đa, mở rộng Hành Trang, chọn vật Truyền thuyết.\n\nLuyện Tập dành cho người mới. Thắng ở mức Thường mở Kiếm Cảnh 1–10, mỗi cấp thêm một luật khó."};
        static readonly string[] BeatHeads={"Khung 5 Nhịp","Xếp bài & kiếm pháp","Thế, Nội Lực, Kiếm Ý","Hành Trang","Hành trình & độ khó"};
        static readonly string[] BeatBody={
            "Mỗi lượt là một khung 5 Nhịp. Biểu tượng đỏ trên khung cho biết địch sẽ đánh vào Nhịp nào và bao nhiêu sát thương (cũng ghi trên đầu địch: \"Nhịp 2 · 6\").\n\nKéo lá bài vào các ô Nhịp rồi bấm XUẤT CHIÊU. Khung chạy lần lượt từ Nhịp 1 đến Nhịp cuối:\n· Lá nhiều Nhịp đang \"tụ lực\" ở các Nhịp đầu và ra đòn ở Nhịp CUỐI của nó.\n· Địch đánh trúng Nhịp có lá Thủ → đỡ; có lá Bộ né → tránh.\n· Địch đánh trúng đúng Nhịp bạn ra đòn → ĐỔI ĐÒN: cả hai cùng trúng đủ.\n· Nhịp trống, đang tụ lực, hoặc ô bỏ bài → ăn trọn đòn.\n\nMáu trừ ngay khi từng đòn nổ. \"Dự kiến\" bên phải cho biết bạn sẽ gây và nhận bao nhiêu.",
            "Mỗi lượt cả bộ bài được xáo lại và rút 7 lá. Số ở góc trái lá là số Nhịp lá chiếm. LÁ VÀNG (khung vàng: Điều Tức, Tụ Khí, Tĩnh Tâm, Tâm Nhãn, Kiếm Khí) không ghi số: luôn chiếm 1 Nhịp và tốn 1 Nội Lực.\n\nKIẾM PHÁP: các lá của một chiêu đã học nằm LIỀN NHAU trên khung sẽ kích hoạt kiếm pháp ở lá cuối, cộng thêm sát thương lớn. Ví dụ Tấn Bộ → Trực Thứ = Thanh Phong Nhập Cốc. Lá nối được chuỗi đang xếp sẽ hiện nhãn \"+1 LÁ NỮA\". Mua kiếm pháp ở Thương nhân hoặc Người hướng dẫn bằng Bạc — thiếu Bạc thì đặt cược vòng quay.\n\nÔ BỎ BÀI: tốn 1 Nhịp để bỏ một lá và rút lá khác.\n\nPhím: Enter xuất chiêu · Backspace trả lá cuối · Esc gỡ hết · D bỏ bài · C bật/tắt chú giải lá · 1–4 dùng thuốc · ←/→ đổi mục tiêu · Tab Kiếm Phổ.",
            "THẾ: thanh vàng dưới máu địch. Lá có Phá Thế làm giảm Thế. Về 0 → THẤT THẾ: đòn kế tiếp của địch bị hủy và địch nhận thêm 30% sát thương đến hết lượt. Hạ Trảm gây gấp đôi lên địch Thất Thế.\n\nNỘI LỰC: hồi đầy 3 mỗi lượt. Mỗi lá vàng tốn 1 Nội Lực. Điều Tức / Tụ Khí tốn 1 nhưng cho thêm 2 trong lượt đó (lời 1).\n\nKIẾM Ý: +1 mỗi khi bạn đọc đúng một đòn có sát thương của địch — NÉ bằng lá né, ĐỠ TRỌN, hoặc ĐỔI ĐÒN mà vẫn sống (tối đa 5, giữ qua các lượt). Kiếm pháp gây sát thương kế tiếp được +15% mỗi điểm rồi tiêu hết.\n\nNÉ CỦA ĐỊCH: hiện trên khung như mọi Ý Đồ khác — đòn của bạn sau Nhịp đó bị né một lần. Thượng Khiêu xóa được Né.\n\nĐịch thường đánh 1 đòn/lượt (2 nếu đi một mình), tinh anh 2, thủ lĩnh 3. Từ chương 3, thủ lĩnh bị hạ sẽ hóa DẠNG 2 với 60% máu và đánh thêm 1 đòn.",
            "Chỉ vật đặt trong lưới Hành Trang mới có tác dụng. Balo lớn dần theo chương: 5×4 → 6×4 → 6×5 → 7×5 → 8×6. Kéo vật vào lưới, R hoặc chuột phải để xoay.\n\nBảy phẩm từ thấp đến cao: Trắng, Xanh dương, Xanh lá, Cam, Vàng, Đỏ, Ma. Phẩm cao hiếm và đắt.\n\nNhiều vật phụ thuộc vị trí: mạnh theo số món kề bên, số ô trống, hoặc chép món ngay cạnh (Kính Chiếu Hồn, Thủy Nguyệt Kính). Vật \"Tích lũy\" mạnh dần qua cả hành trình — chân trang Hành Trang ghi tiến độ.\n\nHuyết Tế Đao ăn món bên phải nó lúc vào trận để mạnh vĩnh viễn.",
            "Năm chương dài 8 / 10 / 10 / 10 / 6 tầng. Tầng đầu luôn là trận dễ, giữa chương có Bảo rương, trước thủ lĩnh luôn có Trạm nghỉ. Tinh anh xuất hiện từ tầng 4.\n\nThắng trận được chọn thẻ hoặc bỏ qua lấy 12 Bạc — bộ bài gọn rút trúng kiếm pháp dễ hơn. Hạ tinh anh: Bạc, Bạc và chọn vật phẩm. Hạ thủ lĩnh: +10 Sinh lực tối đa, thêm Bạc, balo lớn ở chương sau.\n\nKỳ ngộ giang hồ có lựa chọn may rủi cao: đọc kỹ dòng tím trước khi nhận.\n\nLuyện Tập dành cho người mới, Khó dành cho người đã thông thạo."};
        void OverlayHelp()
        {
            K.Panel(overlayLayer,"panel_paper",260,120,1400,820);
            helpPage=Mathf.Clamp(helpPage,0,4);
            var heads=Journey.BeatMode?BeatHeads:HelpHeads;var bodies=Journey.BeatMode?BeatBody:HelpBody;
            K.Title(overlayLayer,(helpPage+1)+" / "+heads[helpPage],300,150,1320,80,52,Art.Red);
            var body=K.Txt(overlayLayer,bodies[helpPage],320,250,1280,550,Journey.BeatMode?22:25,Art.TextOnDark,TextAnchor.UpperLeft,Art.Light);
            for(int i=0;i<5;i++){int k=i;K.Button(overlayLayer,"Trang "+(i+1),320+i*205,820,190,62,i==helpPage?Btn.Red:Btn.Dark,()=>{helpPage=k;BuildOverlay();},true,22);}
            K.Button(overlayLayer,"Đã hiểu",1380,820,240,62,Btn.Jade,CloseOverlay,true,24);
        }
        // ------------------------------------------------------------- settings (Esc / gear icon / menu)
        void OverlaySettings()
        {
            float w=920,h=1044,x=(1920-w)/2,y=(1080-h)/2;   // cao 1044 (trước 992): thêm một hàng thanh trượt "Nhạc nền"
            K.Panel(overlayLayer,"panel_paper",x,y,w,h);
            K.Title(overlayLayer,"Cài đặt",x,y+18,w,64,48,Art.Red);
            float lx=x+70,cx=x+470,cw=380,ry=y+100;
            Action<string> head=t=>{K.Txt(overlayLayer,t,lx,ry,600,30,20,Art.Gold,TextAnchor.MiddleLeft,Art.Heavy,1.2f);K.Rect(overlayLayer,lx,ry+32,w-140,2,new Color(.55f,.42f,.25f,.5f));ry+=42;};
                Action<string,string> label=(t,tip)=>{var l=K.Txt(overlayLayer,t,lx+10,ry,380,46,22,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Body);if(tip!=null)Tip.Attach(l.gameObject,t+"|"+tip);};
            Action<string,bool,Action<bool>,string> toggle=(t,on,set,tip)=>{
                label(t,tip);
                K.Button(overlayLayer,"Bật",cx,ry+2,cw/2-6,42,on?Btn.Jade:Btn.Paper,()=>{set(true);Sfx.Play("card");BuildOverlay();},true,19);
                K.Button(overlayLayer,"Tắt",cx+cw/2+6,ry+2,cw/2-6,42,!on?Btn.Dark:Btn.Paper,()=>{set(false);Sfx.Play("card");BuildOverlay();},true,19);
                ry+=52;};
            // thanh trượt 10 nấc (−  ▮▮▮▯▯▯▯▯▯▯  +): dùng chung cho "Âm lượng" (tiếng hiệu ứng) và "Nhạc nền"
            Action<string,int,Action<int>> slider=(t,level,set)=>{
                label(t,null);
                K.Button(overlayLayer,"−",cx,ry+2,46,42,Btn.Paper,()=>{set(Mathf.Max(0,level-1));Sfx.Play("card");BuildOverlay();},level>0,24);
                for(int n=0;n<10;n++)K.Rect(overlayLayer,cx+56+n*25,ry+10,21,26,n<level?Art.Hex(0xA8322A):new Color(.3f,.25f,.2f,.25f));
                K.Button(overlayLayer,"+",cx+310,ry+2,46,42,Btn.Paper,()=>{set(Mathf.Min(10,level+1));Sfx.Play("card");BuildOverlay();},level<10,24);
                K.Txt(overlayLayer,level*10+"%",cx+cw-14,ry,60,46,18,Art.TextOnDark,TextAnchor.MiddleRight,Art.Heavy);
                ry+=52;};
            head("ÂM THANH");
            slider("Âm lượng",Mathf.RoundToInt(Settings.Volume*10),n=>Settings.Volume=n/10f);
            slider("Nhạc nền",Mathf.RoundToInt(Settings.MusicVolume*10),n=>Settings.MusicVolume=n/10f);
            toggle("Âm thanh",!Settings.Mute,v=>Settings.Mute=!v,null);
            head("HIỂN THỊ");
            toggle("Toàn màn hình",Settings.Fullscreen,v=>Settings.Fullscreen=v,"Chơi toàn màn hình hoặc trong cửa sổ.");
            toggle("Hạt bay & hoa rơi",Settings.Particles,v=>{Settings.Particles=v;Dirty();},"Đom đóm, bào tử, hoa mai rơi… Tắt nếu máy chạy chậm.");
            toggle("Rung màn hình",Settings.Shake,v=>Settings.Shake=v,"Rung khi trúng đòn nặng, boss xuất hiện.");
            toggle("Chớp sáng",Settings.Flash,v=>Settings.Flash=v,"Màn hình lóe đỏ / hồng khi trúng đòn và ra chiêu lớn.");
            // Ngôn ngữ (09/11): button labels stay in their own language so either player can find them
            label("Ngôn ngữ / Language",null);
            K.Button(overlayLayer,"Tiếng Việt",cx,ry+2,cw/2-6,42,!Loc.En?Btn.Jade:Btn.Paper,()=>{Loc.En=false;Sfx.Play("card");Dirty();BuildOverlay();},true,19);
            K.Button(overlayLayer,"English",cx+cw/2+6,ry+2,cw/2-6,42,Loc.En?Btn.Jade:Btn.Paper,()=>{Loc.En=true;Sfx.Play("card");Dirty();BuildOverlay();},true,19);
            ry+=52;
            head("TRẬN ĐẤU");
            label("Tốc độ hoạt ảnh","Tốc độ chạy khung nhịp khi Xuất chiêu.");
            string[] sp={"Thường","Nhanh ×1.5","Rất nhanh ×2"};
            for(int i=0;i<3;i++){int k=i;K.Button(overlayLayer,sp[i],cx+i*(cw/3+2),ry+2,cw/3-4,42,Settings.SpeedIdx==i?Btn.Jade:Btn.Paper,()=>{Settings.SpeedIdx=k;Sfx.Play("card");BuildOverlay();},true,16);}
            ry+=52;
            toggle("Chú giải lá bài (C)",PeekDetails,v=>{PeekDetails=v;if(game.screen=="combat")RefreshCombat();},"Rê chuột vào lá sẽ hiện lá phóng to kèm giải thích.");
            toggle("Khung 5 Nhịp",Journey.BeatMode,v=>Journey.BeatMode=v,"Tắt để chơi lối cũ. Đổi chế độ áp dụng từ trận sau.");
            label("Hướng dẫn",null);
            K.Button(overlayLayer,"Cách chơi",cx,ry+2,cw/2-6,42,Btn.Paper,()=>OpenOverlay("help"),true,19);
            if(game.screen=="combat")K.Button(overlayLayer,"Nhật ký trận",cx+cw/2+6,ry+2,cw/2-6,42,Btn.Paper,()=>OpenOverlay("log"),true,19);
            ry+=52;
            // bottom row
            float by=y+h-92,bw=(w-140-24)/3;
            bool inRun=game.screen!="menu"&&game.run!=null;
            if(inRun)K.Button(overlayLayer,"Về màn hình chính",lx,by,bw,62,Btn.Red,()=>OpenOverlay("confirm_menu"),true,21);
            K.Button(overlayLayer,"Thoát game",inRun?lx+bw+12:lx,by,bw,62,Btn.Dark,()=>OpenOverlay("confirm_quit"),true,21);
            K.Button(overlayLayer,"Đóng · Esc",lx+2*(bw+12),by,bw,62,Btn.Paper,CloseOverlay,true,21);
        }
        void OverlayConfirm(bool quit)
        {
            float w=760,h=380,x=(1920-w)/2,y=(1080-h)/2;
            K.Panel(overlayLayer,"panel_paper",x,y,w,h);
            K.Title(overlayLayer,quit?"Thoát game?":"Về màn hình chính?",x,y+30,w,70,46,Art.Red);
            string msg=game.screen=="map"?"Hành trình sẽ được lưu. Bấm \"Tiếp tục\" ở màn hình chính để chơi tiếp."
                :game.screen=="combat"?"Trận đang đánh sẽ không được lưu. Lần sau bấm \"Tiếp tục\" sẽ quay về ngay trước trận này."
                :game.screen=="menu"?"Hẹn gặp lại."
                :"Tiến trình quay về lần lưu gần nhất trên bản đồ.";
            K.Txt(overlayLayer,msg,x+60,y+120,w-120,110,24,Art.TextOnDark,TextAnchor.MiddleCenter,Art.Body);
            K.Button(overlayLayer,quit?"Thoát":"Về màn hình chính",x+60,y+h-100,(w-140)/2,64,Btn.Red,()=>{if(quit)QuitGame();else GoMainMenu();},true,22);
            K.Button(overlayLayer,"Ở lại",x+80+(w-140)/2,y+h-100,(w-140)/2,64,Btn.Paper,()=>OpenOverlay("settings"),true,22);
        }
        void GoMainMenu()
        {
            if(game.screen=="map")game.Save();
            CloseOverlay();animating=false;screenLocked=false;Tw.Speed=1;discardMode=false;
            game.QuitTutorial();
            game.screen="menu";Dirty();
        }
        void QuitGame()
        {
            if(game.screen=="map")game.Save();
            Application.Quit();
        }
        void OverlayLog()
        {
            K.Title(overlayLayer,"Nhật ký chiến đấu",0,40,1920,80,56,Art.Paper);
            var log=game.battle!=null?game.battle.s.log:new List<string>();
            var content=Scroll(overlayLayer,260,150,1400,780,log.Count*44+20);
            for(int i=0;i<log.Count;i++)
            {
                string line=log[i];
                foreach(var en in data.enemies)line=line.Replace(en.id+":",en.name+":").Replace(en.id+" ",en.name+" ");
                K.Txt(content,line,10,10+i*44,1380,40,21,i==log.Count-1?Art.Bright:Art.Paper,TextAnchor.MiddleLeft,Art.Light);
            }
            content.anchoredPosition=new Vector2(0,Mathf.Max(0,log.Count*44+20-780));
            Close();
        }

        // ------------------------------------------------------------- QA capture (-qaCapture)
        IEnumerator Capture()
        {
            string dir=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../QA"));
            System.IO.Directory.CreateDirectory(dir);
            Func<string,IEnumerator> shot=name=>Shot(dir,name);
            qaStill=true; // screenshots must not catch cards mid-deal or the boss-intro flash
            bool langStart=Loc.En;Loc.En=false; // Vietnamese pass first, English pass at the end
            yield return new WaitForSeconds(1.5f);
            yield return shot("01-menu");
            // Học Kiếm (07/11): first lesson card, the "defend on beat 2" step with its highlight, after placing, and the closing screen
            game.StartTutorial();Dirty();yield return null;yield return null;
            yield return shot("01b-hockiem-buoc1");
            game.tutorial.Next();game.tutorial.Next();RefreshCombat();yield return null;yield return null;
            yield return shot("01c-hockiem-thu-nhip2");
            {var tb=game.beat;int gi=tb.s.hand.FindIndex(c=>c.id=="gat");if(gi>=0)tb.Place(gi,2);int ti=tb.s.hand.FindIndex(c=>c.id=="truc");if(ti>=0)tb.Place(ti,1);}
            RefreshCombat();yield return null;yield return null;
            yield return shot("01d-hockiem-dat-la");
            game.screen="tutorial_end";Dirty();yield return null;yield return null;
            yield return shot("01e-hockiem-xong");
            game.QuitTutorial();
            game.New(62891);Dirty();yield return null;yield return null;
            yield return shot("02-map");
            game.run.chapter=1;game.Map();Dirty();yield return null;yield return null;
            yield return shot("02b-map-ch2");
            game.run.chapter=0;game.Map();Dirty();yield return null;
            game.Enter(0,1);Dirty();yield return null;yield return null;
            yield return shot("03-combat");
            if(game.beat!=null)
            {
                Action<string[]> fresh=ids=>{game.battle=new CombatEngine(data,game.run,CombatEngine.Start(data,game.run,ids));game.beat=new BeatEngine(data,game.run,game.battle.s);game.beat.Begin();target=0;};
                var bb=game.beat;
                for(int k=0;k<3&&bb.s.hand.Count>0;k++)bb.Place(0);
                RefreshCombat();yield return null;yield return null;
                yield return shot("04-combat-chain");
                bb.Clear();
                bb.s.hand=new List<Card>{new Card("lientram"),new Card("maidiem"),new Card("thietban"),new Card("tulang"),new Card("kiemkhi"),new Card("tamnhan"),new Card("ha"){upgraded=true}};
                RefreshCombat();yield return null;yield return null;
                yield return shot("04b-new-cards");
                if(handRoot.childCount>2){bool pdPrev=PeekDetails;PeekDetails=true;ShowPeek((RectTransform)handRoot.GetChild(6),game.beat.s.hand[6],false);yield return null;yield return shot("04c-card-peek");HidePeek();PeekDetails=pdPrev;}
                game.run.chapter=1;
                fresh(new[]{"poison","guard"});
                Dirty();yield return null;yield return null;
                yield return shot("05-two-enemies");
                bb=game.beat;
                bb.s.hand=new List<Card>{new Card("tan"),new Card("truc"),new Card("gat"),new Card("thoai"),new Card("hoanh"),new Card("diem"),new Card("hoi")};
                // block the first harmful hit with Gạt Kiếm, then Tấn Bộ → Trực Thứ (Thanh Phong Nhập Cốc)
                var firstHit=bb.hits.FirstOrDefault(h=>h.Harms);
                if(firstHit!=null)bb.Place(2,firstHit.beat);
                int f=bb.FirstFree(1);if(f>0&&bb.Free(f+1,1)){bb.Place(bb.s.hand.FindIndex(c=>c.id=="tan"),f);bb.Place(bb.s.hand.FindIndex(c=>c.id=="truc"),f+1);}
                RefreshCombat();yield return null;yield return null;
                yield return shot("05b-chain-hints");
                discardMode=true;RefreshCombat();yield return null;yield return null;
                yield return shot("05c-discard-mode");
                discardMode=false;RefreshCombat();yield return null;
                Execute5();
                yield return new WaitForSeconds(1.0f);
                yield return shot("05d-resolving");
                while(animating||screenLocked)yield return null;
                yield return null;
                game.run.chapter=4;
                fresh(new[]{"boss5"});
                game.screen="combat";Dirty();yield return null;yield return null;
                yield return shot("06-boss");
            }
            else
            {
            game.battle.Select(0);RefreshCombat();yield return null;
            if(game.battle.s.hand.Count>0){game.battle.Select(0);RefreshCombat();}
            yield return shot("04-combat-chain");
            game.battle.Cancel();
            game.battle.s.hand=new List<Card>{new Card("lientram"),new Card("maidiem"),new Card("thietban"),new Card("tulang"),new Card("kiemkhi"),new Card("tamnhan"),new Card("thuong"){upgraded=true}};
            RefreshCombat();yield return null;yield return null;
            yield return shot("04b-new-cards");
            if(handRoot.childCount>2){bool pdPrev=PeekDetails;PeekDetails=true;ShowPeek((RectTransform)handRoot.GetChild(2),game.battle.s.hand[2],false);yield return null;yield return shot("04c-card-peek");HidePeek();PeekDetails=pdPrev;}
            game.run.chapter=1;
            game.battle=new CombatEngine(data,game.run,CombatEngine.Start(data,game.run,new[]{"poison","guard"}));
            target=0;Dirty();yield return null;yield return null;
            yield return shot("05-two-enemies");
            game.battle.s.hand=new List<Card>{new Card("tan"),new Card("truc"),new Card("diem"),new Card("thoai"),new Card("gat"),new Card("hoanh"),new Card("hoi")};
            game.battle.s.enemies[0].block=8;game.battle.s.enemies[0].flowers=2;game.battle.s.enemies[1].dodge=1;game.battle.s.block=6;game.battle.s.poison=2;
            game.battle.Select(0);RefreshCombat();yield return null;yield return null;
            yield return shot("05b-chain-hints");
            game.battle.Cancel();
            game.run.chapter=4;
            game.battle=new CombatEngine(data,game.run,CombatEngine.Start(data,game.run,new[]{"boss5"}));
            Dirty();yield return null;yield return null;
            yield return shot("06-boss");
            }
            game.run.chapter=0;
            if(Journey.BeatMode)
            {
                game.run.chapter=2;
                foreach(int n in new[]{20,37,9,27,61,49,4,13})
                {var g=new Gear(ItemsV3.Id(n));game.run.gear.Add(g);Inventory.AutoPlace(data,game.run,g);}
            }
            else{game.run.gear.Add(new Gear("bichjade",0,1));game.run.gear.Add(new Gear("pine"));game.run.gear.Add(new Gear("quiet"));game.run.gear.Add(new Gear("bloodpill"));}
            game.screen="inventory";returnScreen="map";Dirty();yield return null;yield return null;
            yield return shot("07-inventory");
            game.screen="map";Dirty();yield return null;
            OpenOverlay("deck");yield return null;yield return shot("08-deck");CloseOverlay();
            OpenOverlay("book");yield return null;yield return shot("09-book");CloseOverlay();
            game.rewardTitle="Chiến lợi phẩm tinh anh";game.notice="Hạ tinh anh: +30 Bạc, +15 Bạc.";
            game.rewardGroups=new List<string[]>{game.Items(3,true),game.Cards(3)};game.rewards=game.rewardGroups[0];
            game.screen="reward";Dirty();yield return null;yield return null;yield return shot("10-reward");
            game.rewardGroups.RemoveAt(0);game.rewards=game.rewardGroups[0];Dirty();yield return null;yield return null;yield return shot("10b-reward-cards");
            game.run.silver=160;game.notice="";game.Stock();game.screen="shop";Dirty();yield return null;yield return null;yield return shot("11-shop");
            {   // kệ 7 ô (Rương Mở Rộng +1 ô hàng): lưới chuyển sang 4 cột, kiểm tra không tràn chữ
                var wide=new Gear(ItemsV3.Id(31));game.run.gear.Add(wide);Inventory.AutoPlace(data,game.run,wide);
                game.Stock();Dirty();yield return null;yield return null;yield return shot("11c-shop-7");
                game.run.gear.Remove(wide);game.Stock();Dirty();yield return null;yield return null;
            }
            game.screen="rest";Dirty();yield return null;yield return null;yield return shot("12-rest");
            game.screen="mentor";game.run.silver=120;Dirty();yield return null;yield return null;yield return shot("13-mentor");
            game.screen="event";game.eventIndex=6;Dirty();yield return null;yield return null;yield return shot("14-event");
            OpenOverlay("help");yield return null;yield return shot("15-help");CloseOverlay();
            game.outcome="KIẾM LỘ VIÊN THÀNH";game.screen="end";Dirty();yield return null;yield return null;yield return shot("16-end");
            // Ngôn ngữ (09/11): the same key screens again in English, to check for overflow and untranslated text
            Loc.En=true;Loc.Missing.Clear();Loc.Seen.Clear();Loc.Record=true;
            game.screen="menu";Dirty();yield return null;yield return null;yield return shot("en-01-menu");
            game.screen="map";Dirty();yield return null;yield return null;yield return shot("en-02-map");
            game.screen="inventory";returnScreen="map";Dirty();yield return null;yield return null;yield return shot("en-07-inventory");
            game.screen="shop";Dirty();yield return null;yield return null;yield return shot("en-11-shop");
            game.screen="event";game.eventIndex=6;Dirty();yield return null;yield return null;yield return shot("en-14-event");
            OpenOverlay("help");yield return null;yield return shot("en-15-help");CloseOverlay();
            OpenOverlay("settings");yield return null;yield return shot("en-16-settings");CloseOverlay();
            OpenOverlay("deck");yield return null;yield return shot("en-08-deck");CloseOverlay();
            OpenOverlay("book");yield return null;yield return shot("en-09-book");CloseOverlay();
            foreach(var ov in new[]{"moves","remove","upgrade","confirm_menu","confirm_quit","bag"}){OpenOverlay(ov);yield return null;if(ov=="moves"||ov=="upgrade")yield return shot("en-09-"+ov);CloseOverlay();}
            game.rewardTitle="Chiến lợi phẩm tinh anh";game.notice="Hạ tinh anh: +30 Bạc, +15 Bạc.";
            game.rewardGroups=new List<string[]>{game.Items(3,true),game.Cards(3)};game.rewards=game.rewardGroups[0];
            game.screen="reward";Dirty();yield return null;yield return null;yield return shot("en-10-reward");
            game.rewardGroups.RemoveAt(0);game.rewards=game.rewardGroups[0];Dirty();yield return null;yield return null;yield return shot("en-10b-reward-cards");
            game.notice="";game.screen="rest";Dirty();yield return null;yield return null;yield return shot("en-12-rest");
            game.screen="mentor";game.run.silver=120;Dirty();yield return null;yield return null;yield return shot("en-13-mentor");
            // every event screen (only a few kept as pictures; the rest just feed en-missing.txt)
            for(int ev=0;ev<Journey.EventCount;ev++){game.screen="event";game.eventIndex=ev;Dirty();yield return null;yield return null;if(ev==11||ev==16)yield return shot("en-14-event-"+ev);}
            game.outcome="KIẾM LỘ VIÊN THÀNH";game.screen="end";Dirty();yield return null;yield return null;yield return shot("en-17-end");
            game.outcome="KIẾM CHƯA TẬN Ý";Dirty();yield return null;yield return null;
            // a real fight in English: plan, peek, resolve, then two enemies and the final boss
            game.New(62891);game.Enter(0,1);Dirty();yield return null;yield return null;yield return shot("en-18-combat");
            if(game.beat!=null)
            {
                var eb=game.beat;for(int k=0;k<3&&eb.s.hand.Count>0;k++)eb.Place(0);
                RefreshCombat();yield return null;yield return null;yield return shot("en-19-combat-plan");
                discardMode=true;RefreshCombat();yield return null;yield return null;discardMode=false;RefreshCombat();yield return null;
                OpenOverlay("log");yield return null;CloseOverlay();
                Execute5();yield return new WaitForSeconds(1.0f);yield return shot("en-20-resolving");
                while(animating||screenLocked)yield return null;yield return null;
                OpenOverlay("log");yield return null;yield return shot("en-21-log");CloseOverlay();
                foreach(var grp in new[]{new[]{"poison","guard"},new[]{"elite1"},new[]{"boss3"},new[]{"boss5"}})
                {
                    game.run.chapter=grp[0]=="boss5"?4:grp[0]=="boss3"?2:1;
                    game.battle=new CombatEngine(data,game.run,CombatEngine.Start(data,game.run,grp));game.beat=new BeatEngine(data,game.run,game.battle.s);game.beat.Begin();target=0;
                    game.screen="combat";Dirty();yield return null;yield return null;
                    var gb=game.beat;var fh=gb.hits.FirstOrDefault(h=>h.Harms);
                    for(int k=0;k<gb.s.hand.Count;k++){if(gb.CanPlace(k)=="")gb.Place(k);if(gb.plan.Count>=3)break;}
                    RefreshCombat();yield return null;yield return null;yield return shot("en-22-fight-"+grp[0]);
                    Execute5();yield return new WaitForSeconds(.42f);yield return shot("px-fx-"+grp[0]+"-a");yield return new WaitForSeconds(.25f);yield return shot("px-fx-"+grp[0]+"-b"); // bản pixel: chụp giữa lúc ra đòn để xem hiệu ứng
                    while(animating||screenLocked)yield return null;yield return null;
                }
                game.run.chapter=0;
            }
            game.StartTutorial();Dirty();yield return null;yield return null;
            game.tutorial.Next();game.tutorial.Next();RefreshCombat();yield return null;yield return null;yield return shot("en-03-training");
            {var tb=game.beat;int gi=tb.s.hand.FindIndex(c=>c.id=="gat");if(gi>=0)tb.Place(gi,2);int ti=tb.s.hand.FindIndex(c=>c.id=="tan");if(ti>=0)tb.Place(ti,3);int ki=tb.s.hand.FindIndex(c=>c.id=="truc");if(ki>=0)tb.Place(ki,4);}
            RefreshCombat();yield return null;yield return null;
            if(handRoot.childCount>1){bool pdPrev=PeekDetails;PeekDetails=true;ShowPeek((RectTransform)handRoot.GetChild(0),game.beat.s.hand[0],false);yield return null;yield return shot("en-04-combat-peek");HidePeek();PeekDetails=pdPrev;}
            game.screen="tutorial_end";Dirty();yield return null;yield return null;yield return shot("en-05-training-done");
            game.QuitTutorial();
            // anything that still looked Vietnamese on an English screen (read by Claude / the dev to fill Lang/en.txt)
            try{System.IO.File.WriteAllLines(System.IO.Path.Combine(dir,"en-missing.txt"),Loc.Missing.OrderBy(x=>x).ToArray());}catch(Exception e){Debug.LogWarning("en-missing: "+e.Message);}
            Loc.Record=false;
            try{
                var probe=new List<string>{"# probe: "+Loc.Count+" keys"};
                foreach(var pz in new[]{"Mua","Mua · 20","Balo","Balo 6×5 ô","Cam","<color=#C8701A>Cam</color> · Lặp lại · 2×2","Ma"})probe.Add(pz+"\t"+Loc.T(pz));
                probe.AddRange(Loc.Seen.OrderBy(x=>x));
                System.IO.File.WriteAllLines(System.IO.Path.Combine(dir,"en-all.txt"),probe.ToArray());
            }catch(Exception e){Debug.LogWarning("en-all: "+e.Message);}
            Loc.En=langStart;
            Debug.Log("QA CAPTURE COMPLETE");
            Application.Quit();
        }
        IEnumerator Shot(string dir,string name)
        {
            yield return new WaitForSeconds(.6f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir,name+".png"));
            Debug.Log("QA SHOT "+name);
            yield return null;
        }
    }
}
