using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace HoaSon.UI
{
    // Combat screen for the 5-beat frame (BeatEngine). Shares the fighters/background code with the
    // classic screen; the timeline replaces the combo strip and sits right above the hand:
    //   label row (turn · recognised kiếm pháp)  y 560–588
    //   enemy lane: hits pinned to beats          y 592–644
    //   player lane: cards laid on beats          y 648–772   (review: bigger, and clear of the hand badges)
    public partial class GameUI
    {
        const float BX=520,BY=592,EH=52,PY=648,PH=124,TLW=590,LY=BY-32;
        int FrameN{get{return game.beat!=null?game.beat.Frame:BeatEngine.BaseFrame;}}
        float BCW{get{return TLW/FrameN;}}
        RectTransform timelineRoot;
        bool discardMode;
        int beatShiftFrom=-1;
        BeatEngine.Outcome forecast;
        bool Beat5{get{return game.beat!=null;}}

        float ColX(int beat){return BX+(beat-1)*BCW;}
        int ColAt(Vector2 p)
        {
            if(p.y<BY-60||p.y>PY+PH+30)return 0;
            int c=Mathf.FloorToInt((p.x-BX)/BCW)+1;
            return c>=1&&c<=FrameN?c:0;
        }
        bool OverTimeline(Vector2 p){return p.y<PY+PH+30&&p.y>TlY+TlH;}

        void RefreshCombat5()
        {
            var b=game.beat;var s=b.s;
            if(target<0||target>=s.enemies.Count||s.enemies[target].hp<=0)target=Math.Max(0,s.enemies.FindIndex(z=>z.hp>0));
            builtRevision=b.Revision;builtTarget=target;
            forecast=b.Preview();
            UpdateDealFlag();
            BuildEnemies();BuildHeroStatus();BuildTimeline5();BuildHud5();BuildHand5();
            K.Clear(beatRoot);K.Clear(trayRoot);
            K.Clear(topLayer);BuildTop();
            if(game.tutorial!=null){game.tutorial.Update(b,forecast);BuildCoach();}
        }

        // Per-beat forecast: what happens to each enemy hit with the current plan.
        string HitOutcome(int beat,int enemy)
        {
            if(forecast==null)return "hit";
            var ev=forecast.events.FirstOrDefault(e=>e.beat==beat&&e.enemy==enemy&&(e.kind=="hit"||e.kind=="trade"||e.kind=="block"||e.kind=="dodge"||e.kind=="cancel"||e.kind=="guard"||e.kind=="evade"));
            return ev==null?"none":ev.kind;
        }

        // ------------------------------------------------------------- timeline
        void BuildTimeline5()
        {
            if(timelineRoot==null)return;
            K.Clear(timelineRoot);
            var b=game.beat;var s=b.s;
            var tl=timelineRoot;
            float W=BCW*FrameN;
            // label row
            var moves=b.Moves();
            K.Txt(tl,"LƯỢT "+b.turn+" · KHUNG "+FrameN+" NHỊP",BX,LY,260,26,16,Art.Gold,TextAnchor.MiddleLeft,Art.Heavy,1.4f);
            BuildMovePanel(tl,b,moves);
            K.Panel(tl,"panel_dark",BX-10,BY-4,W+20,EH+PH+16,new Color(1,1,1,.86f));
            // enemy lane
            for(int c=1;c<=FrameN;c++)
            {
                float x=ColX(c);
                K.Rect(tl,x,BY,BCW-4,EH,new Color(.12f,.08f,.06f,.55f));
                bool hb=b.HiddenBeat&&c==1;
                K.Txt(tl,(b.HiddenBeat?c-1:c).ToString(),x+4,BY+2,20,18,14,hb?Art.Gold:Art.Muted,TextAnchor.UpperLeft,Art.Heavy);
                if(hb){K.Txt(tl,"ẨN",x,BY+14,BCW-4,26,13,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.2f);Tip.Attach(K.Hit(tl,x,BY,BCW-4,EH).gameObject,"Nhịp 0 · Tiên Cơ Lệnh|Địch không thể đánh vào nhịp này.");}
                if(c>1)K.Rect(tl,x-3,BY,2,EH+PH+8,new Color(1,1,1,.12f));
                var here=b.hits.Where(h=>h.beat==c&&s.enemies[h.enemy].hp>0).ToList();
                for(int k=0;k<here.Count;k++)
                {
                    var h=here[k];var foe=s.enemies[h.enemy];
                    float ix=x+(BCW-4)/2-here.Count*23+k*46+2,iy=BY+3;
                    string oc=HitOutcome(c,h.enemy);
                    Color back=oc=="block"||oc=="dodge"?new Color(.3f,.8f,.45f,.95f):oc=="trade"?new Color(1f,.6f,.2f,.95f):oc=="cancel"?new Color(.5f,.5f,.5f,.8f):h.Harms?new Color(.85f,.2f,.15f,.95f):new Color(.3f,.5f,.8f,.9f);
                    // 04/11 UX: Ý Đồ mới đã là ấn tròn → bỏ ấn đỏ chồng phía sau; màu kết quả là vòng sáng sau ấn, số sát thương to hơn
                    K.Img(tl,Art.UI("dot"),ix-3,iy-3,48,48,back);
                    string icon=Art.IntentIcon(new Enemy{kind=h.kind,hp=1});
                    var mk=K.Img(tl,Art.UI(icon),ix,iy,42,42);
                    if(h.Harms)K.Txt(mk.transform,h.damage.ToString(),20,20,30,26,22,Color.white,TextAnchor.MiddleCenter,Art.Title,2.6f);
                    if(alive(s)>1)K.Txt(mk.transform,(h.enemy+1).ToString(),-8,-8,16,16,12,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
                    string res=oc=="block"?"Đỡ trọn":oc=="dodge"?"Né được":oc=="trade"?"Đổi đòn: cả hai cùng trúng":oc=="cancel"?"Bị hủy (Thất Thế)":oc=="hit"?"Trúng đòn":"";
                    Tip.Attach(mk.gameObject,data.Enemy(foe.id).name+" · Nhịp "+c+"|"+h.name+(h.Harms?" · "+h.damage+" sát thương":h.kind=="guard"?" · +"+h.amount+" Đỡ":" · né đòn kế của bạn")+(res!=""?"\n<b>Với kế hoạch hiện tại:</b> "+res:""));
                }
            }
            // player lane
            var usedBeats=new HashSet<int>();
            for(int i=0;i<b.plan.Count;i++)
            {
                var p=b.plan[i];
                for(int x=p.start;x<=p.End;x++)usedBeats.Add(x);
                float sx=ColX(p.start)+2,sw=p.beats*BCW-8;
                RectTransform node;
                if(p.kind=="discard")
                {
                    node=K.Node(tl,"discard",sx,PY,sw,PH);
                    K.Rect(node,0,0,sw,PH,new Color(.25f,.22f,.2f,.9f));
                    SlotOutline(node,0,0,sw,PH,Art.Muted);
                    K.Txt(node,"BỎ BÀI",0,20,sw,30,17,Art.Paper,TextAnchor.MiddleCenter,Art.Heavy);
                    K.Txt(node,"rút 1 lá",0,46,sw,22,13,Art.Muted,TextAnchor.MiddleCenter,Art.Light);
                    Tip.Attach(node.gameObject,"Ô bỏ bài|Đã bỏ 1 lá và rút 1 lá mới. Nhịp này đứng yên: trúng đòn nếu địch đánh vào đây.");
                }
                else
                {
                    var st=b.Stat(p.card);
                    node=K.Node(tl,"slot"+i,sx,PY,sw,PH);
                    var mini=MiniCard(node,p.card,0,0,sw,PH);
                    var inMove=moves.FirstOrDefault(m=>i>=m.fromSlot&&i<=m.toSlot);
                    if(inMove!=null){var tag=K.Img(node,Art.UI("btn_gold",30),sw-58,-12,62,24,null,true,3f);K.Txt(tag.transform,"+"+Mathf.RoundToInt((BeatEngine.ChainMul(inMove.move)-1)*100)+"%",0,0,62,24,14,Art.TextOnLight,TextAnchor.MiddleCenter,Art.Heavy);Tip.Attach(tag.gameObject,"Liên chiêu|Lá này nằm trong "+inMove.move.name+": +"+Mathf.RoundToInt((BeatEngine.ChainMul(inMove.move)-1)*100)+"% sát thương.");}
                    if(!placedSeen.Contains(p.card)){placedSeen.Add(p.card);if(!animating&&!qaStill)PopPlaced(node,sw,PH);}
                    if(p.beats>1)
                    {
                        // charging beats: a striped band then the strike beat
                        for(int k=0;k<p.beats-1;k++)K.Rect(node,k*BCW+6,PH-8,BCW-12,4,new Color(1f,.8f,.3f,.8f));
                        K.Txt(node,p.beats+" NHỊP",sw-64,2,60,18,12,Art.Bright,TextAnchor.MiddleRight,Art.Heavy,1.4f);
                    }
                    var hit=K.Hit(node,0,0,sw,PH);
                    AttachPeek(hit.gameObject,node,p.card);
                    int idx=i;
                    K.Click(hit.gameObject,()=>{HidePeek();Tip.Hide();if(animating)return;if(game.beat.RemoveAt(idx)){Sfx.Play("card");beatShiftFrom=idx;RefreshCombat();}});
                    if(beatShiftFrom>=0&&i>=beatShiftFrom)
                    {
                        Vector2 home=node.anchoredPosition;
                        node.anchoredPosition=home+new Vector2(BCW,0);
                        Tw.Move(node,home,.18f,null,.06f*(i-beatShiftFrom));
                    }
                }
            }
            beatShiftFrom=-1;
            for(int c=1;c<=FrameN;c++)
            {
                if(usedBeats.Contains(c))continue;
                float x=ColX(c)+2;
                var col=new Color(.95f,.85f,.6f,.35f);
                SlotOutline(tl,x,PY,BCW-8,PH,col);
                K.Txt(tl,"đứng yên",x,PY+PH/2-12,BCW-8,24,13,col,TextAnchor.MiddleCenter,Art.Light);
            }
            // gold underline below each recognised kiếm pháp
            foreach(var m in moves)
            {
                var a=b.plan[m.fromSlot];var z=b.plan[m.toSlot];
                float x0=ColX(a.start)+4,x1=ColX(z.End)+BCW-8;
                K.Rect(tl,x0,PY+PH+4,x1-x0,5,Art.Gold);
                Tip.Attach(K.Hit(tl,x0,PY+PH,x1-x0,12).gameObject,m.move.name+"|"+MoveText(m.move)+(m.cost>0?" · tốn "+m.cost+" Nội Lực":"")+"\nKích hoạt ở lá cuối (nhịp "+z.End+"). Thưởng thêm "+Mathf.RoundToInt(BeatEngine.MoveK*100)+"% sát thương chiêu.");
            }
        }

        // Kiếm pháp panel above the timeline: what the chain becomes, its bonus damage and effect.
        void BuildMovePanel(RectTransform tl,BeatEngine b,List<BeatEngine.MoveHit> moves)
        {
            float px=BX-10,py=LY-92,pw=BCW*FrameN+20,ph=84;
            if(moves.Count>0)
            {
                var bg=K.Panel(tl,"panel_dark",px,py,pw,ph,new Color(1f,.93f,.75f,.95f));
                K.Rect(tl,px+6,py+6,6,ph-12,Art.Gold);
                var mv=moves[moves.Count-1].move;   // the newest chain on the frame
                int dealt=forecast!=null?forecast.events.Where(e=>e.kind=="move"&&e.id==mv.id).Sum(e=>e.amount):0;
                string title="✦ "+mv.name+(moves.Count>1?"  (+"+(moves.Count-1)+" kiếm pháp khác)":"");
                K.Txt(tl,title,px+22,py+6,pw-200,36,24,Art.Bright,TextAnchor.MiddleLeft,Art.Title,1.6f);
                if(dealt>0)K.Txt(tl,"+"+dealt,px+pw-180,py+4,170,40,32,Art.Hex(0xFF9A5A),TextAnchor.MiddleRight,Art.Title,2f);
                var fx=BeatEngine.MoveEffect(mv);
                string line=(mv.damage>0?"Sát thương thưởng"+(mv.hits>1?" ("+mv.hits+" đòn)":""):mv.block>0?"+"+mv.block+" Hộ Thể":"")+" · Liên chiêu +"+Mathf.RoundToInt((BeatEngine.ChainMul(mv)-1)*100)+"% cho "+mv.slots.Length+" lá"+(fx!=""?" · "+fx:"")+(mv.cost>0?" · tốn "+mv.cost+" Nội Lực":"");
                if(mv.cost>0&&b.QiShort)line="<color=#FF6A4A>⚠ Thiếu Nội Lực: cần "+b.PlannedCost+", có "+b.PlannedQi+" — chiêu sẽ không nổ</color>";
                K.Txt(tl,line,px+22,py+44,pw-34,32,16,Art.Paper,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
                Tip.Attach(bg.gameObject,mv.name+"|"+SlotNames(mv)+"\n"+MoveText(mv));
                return;
            }
            var next=b.NextMoves();
            if(next.Count>0)
            {
                var nm=next[0];var mv=nm.move;
                var bg=K.Panel(tl,"panel_dark",px,py,pw,ph,new Color(1,1,1,.82f));
                K.Txt(tl,"Sắp thành  "+mv.name+"  ("+nm.have+"/"+mv.slots.Length+")",px+18,py+6,pw-200,34,21,Art.Gold,TextAnchor.MiddleLeft,Art.Title,1.4f);
                if(mv.damage>0)K.Txt(tl,"≈ +"+Mathf.RoundToInt(mv.damage*BeatEngine.MoveK),px+pw-180,py+4,170,38,26,Art.Muted,TextAnchor.MiddleRight,Art.Title,1.6f);
                var fx=BeatEngine.MoveEffect(mv);
                K.Txt(tl,"Đặt tiếp ngay sau: <b>"+nm.need+"</b>"+(fx!=""?" · "+fx:"")+(mv.cost>0?" · cần "+mv.cost+" Nội Lực":"")+(next.Count>1?" · hoặc "+next[1].move.name:""),px+18,py+44,pw-30,32,16,Art.Paper,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
                Tip.Attach(bg.gameObject,mv.name+"|"+SlotNames(mv)+"\n"+MoveText(mv));
                return;
            }
            // nothing on the frame yet: remind which kiếm pháp the hand can start
            var hand=b.s.hand.Select(c=>c.id).ToList();
            var startable=b.KnownMoves().Select(id=>data.moves.FirstOrDefault(m=>m.id==id)).Where(m=>m!=null&&m.slots.Length<=FrameN&&m.slots.All(sl=>sl.Split('|').Any(hand.Contains))).ToList();
            if(startable.Count>0&&game.tutorial==null) // Học Kiếm: bảng hướng dẫn và mũi tên ▼ đã chỉ việc cần làm, gợi ý này chỉ đè chữ
            {
                var bg=K.Panel(tl,"panel_dark",px,py+30,pw,54,new Color(1,1,1,.7f));
                K.Txt(tl,"Tay bài ghép được: "+string.Join("  ·  ",startable.Take(3).Select(m=>m.name+" ("+string.Join("→",m.slots.Select(sl=>data.Card(sl.Split('|').First(hand.Contains)).name))+")")),px+16,py+34,pw-28,46,16,Art.Bright,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
                Tip.Attach(bg.gameObject,"Kiếm pháp|Đặt các lá liền nhau theo đúng thứ tự trên khung: chiêu nổ ở lá cuối, cộng sát thương thưởng và hiệu ứng, mọi lá trong chiêu mạnh hơn.");
            }
        }

        // ------------------------------------------------------------- HUD
        void BuildHud5()
        {
            K.Clear(hudRoot);
            var b=game.beat;var s=b.s;
            int qiTotal=b.PlannedQi,qiLeft=qiTotal-b.PlannedCost;
            var orb=K.Img(hudRoot,Art.UI("orb_qi"),OrbCX-OrbR,OrbCY-OrbR,OrbR*2,OrbR*2);
            K.Txt(orb.transform,qiLeft+"/"+qiTotal,0,26,OrbR*2,70,48,qiLeft<0?Art.ThemeSonBright:Art.TextOnLight,TextAnchor.MiddleCenter,Art.Title);
            K.Txt(orb.transform,"NỘI LỰC",0,90,OrbR*2,26,15,Art.TextOnLight,TextAnchor.MiddleCenter,Art.Heavy);
            Tip.Attach(orb.gameObject,"Nội Lực|Đầy lại mỗi lượt ("+BeatEngine.BaseQi+"). Mỗi lá vàng tốn 1 Nội Lực; vài lá và kiếm pháp nặng cũng tốn (ghi trong mô tả lá). Điều Tức, Tụ Khí cộng 2.");
            K.Txt(hudRoot,"Nhịp đã dùng "+b.UsedBeats+"/"+FrameN,OrbCX-100,OrbCY-OrbR-40,200,24,16,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.3f);
            // D2 Kiếm Ý: 5 pips above the Nội Lực orb, what the next damaging kiếm pháp gets, and what this plan would add
            int yiNext=forecast!=null?forecast.yiGain:0;
            K.Txt(hudRoot,"KIẾM Ý "+s.yi+"/"+BeatEngine.YiMax+(s.yi>0?" · chiêu kế ×"+(1+BeatEngine.YiStep*s.yi).ToString("0.##"):""),OrbCX-120,OrbCY-OrbR-104,240,24,15,s.yi>0?Art.Bright:Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.3f);
            for(int k=0;k<BeatEngine.YiMax;k++)K.Img(hudRoot,Art.UI(k<s.yi?"pip_on":"pip_off"),OrbCX-68+k*28,OrbCY-OrbR-76,24,24,null,true);
            if(yiNext>0)K.Txt(hudRoot,"+"+yiNext,OrbCX+76,OrbCY-OrbR-78,40,28,18,Art.Hex(0x9AE6A0),TextAnchor.MiddleLeft,Art.Heavy,1.3f);
            var yiHit=K.Hit(hudRoot,OrbCX-120,OrbCY-OrbR-106,240,56);
            Tip.Attach(yiHit.gameObject,"Kiếm Ý|+1 mỗi khi đọc đúng một đòn có sát thương của địch: NÉ bằng lá né, ĐỠ TRỌN (lá thủ hoặc Hộ Thể hấp thụ hết), hoặc TRẦN ĐÒN mà vẫn còn sống. Tối đa "+BeatEngine.YiMax+", giữ qua các lượt trong trận.\nKiếm pháp gây sát thương kế tiếp được ×(1 + "+Mathf.RoundToInt(BeatEngine.YiStep*100)+"% mỗi điểm) rồi tiêu hết. Kiếm pháp thủ không tiêu Kiếm Ý."+(yiNext>0?"\nKế hoạch hiện tại: +"+yiNext+" Kiếm Ý.":""));
            // piles
            var draw=K.Img(hudRoot,Art.UI("card_back"),28,SafeB-82,58,82,null,false,1,true);
            K.Txt(draw.transform,s.draw.Count.ToString(),0,22,58,38,28,Color.white,TextAnchor.MiddleCenter,Art.Title,2);
            K.Txt(hudRoot,"CHỒNG RÚT",8,SafeB-108,98,22,13,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.3f);
            Tip.Attach(draw.gameObject,"Chồng rút|"+s.draw.Count+" thẻ. Mỗi lượt cả bộ bài được xào lại và rút 7.");
            var disc=K.Img(hudRoot,Art.UI("card_back"),1920-28-58,SafeB-82,58,82,new Color(.6f,.6f,.6f),false,1,true);
            K.Txt(disc.transform,s.discard.Count.ToString(),0,22,58,38,28,Color.white,TextAnchor.MiddleCenter,Art.Title,2);
            K.Txt(hudRoot,"CHỒNG BỎ",1920-106,SafeB-108,98,22,13,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.3f);
            Tip.Attach(disc.gameObject,"Chồng bỏ|"+s.discard.Count+" thẻ.");
            // forecast + actions
            const float ax=1558,aw=264;
            if(forecast!=null)
            {
                bool danger=forecast.taken>=s.hp;
                // L7 (03/11): bản dự kiến không tính xúc xắc, nên nói rõ thay vì làm ra vẻ chắc chắn (xem đoạn "chưa tính xúc xắc" bên dưới)
                // 04/11 UX: số "gây" vàng, "nhận" đỏ, chữ to hơn, tự co khi dòng dài
                string f="Dự kiến: gây <color=#FFD35A>"+forecast.dealt+"</color> · nhận <color=#FF7A6A>"+forecast.taken+"</color>"+(forecast.breaks>0?" · Thất Thế":"")+(forecast.yiGain>0?" · +"+forecast.yiGain+" Kiếm Ý":"")+(b.C(9)>0?" · chưa tính xúc xắc":"");
                var ft=K.Txt(hudRoot,f,ax-50,768,aw+80,40,21,danger?Art.Hex(0xFF8070):Art.Paper,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
                ft.supportRichText=true;ft.resizeTextForBestFit=true;ft.resizeTextMaxSize=21;ft.resizeTextMinSize=13;
            }
            var exec=K.Button(hudRoot,"XUẤT CHIÊU",ax,812,aw,84,Btn.Red,Execute5,!animating,34);
            if(b.plan.Count>0)exec.gameObject.AddComponent<Pulse>();
            Tip.Attach(exec.gameObject,"Xuất chiêu (Enter)|Chạy hết 5 Nhịp. Nhịp trống là đứng yên: trúng đòn nếu địch đánh vào đó.");
            var dis=K.Button(hudRoot,discardMode?"Chọn lá để bỏ…":"Bỏ bài · 1 Nhịp",ax,904,aw/2+20,48,discardMode?Btn.Gold:Btn.Dark,()=>{discardMode=!discardMode;Sfx.Play("card");RefreshCombat();},!animating&&b.FirstFree(1)>0,16);
            Tip.Attach(dis.gameObject,"Ô bỏ bài (D)|Bỏ 1 lá trên tay, rút 1 lá mới. Tốn 1 Nhịp (đứng yên ở nhịp đó).");
            var clr=K.Button(hudRoot,"Gỡ hết",ax+aw/2+28,904,aw/2-28,48,Btn.Jade,()=>{game.beat.Clear();Sfx.Play("card");RefreshCombat();},!animating&&b.plan.Any(p=>p.card!=null),16);
            Tip.Attach(clr.gameObject,"Gỡ hết (Esc)|Đưa mọi lá trên khung về tay. Ô bỏ bài đã dùng thì giữ nguyên.");
            var log=K.Button(hudRoot,"Nhật ký",ax,962,aw/2-4,40,Btn.Dark,()=>OpenOverlay("log"),true,15);
            Tip.Attach(log.gameObject,"Nhật ký chiến đấu|Xem lại mọi đòn đã ra trong trận.");
            var bag=K.Button(hudRoot,"Hành Trang",ax+aw/2+4,962,aw/2-4,40,Btn.Paper,()=>OpenOverlay("bag"),true,15);
            Tip.Attach(bag.gameObject,"Hành Trang|Xem vật phẩm đang mang và hiệu ứng của chúng (chỉ xem trong trận).");
        }

        // ------------------------------------------------------------- hand
        void BuildHand5()
        {
            K.Clear(handRoot);
            var b=game.beat;var s=b.s;
            int n=s.hand.Count;if(n==0)return;
            float cw=172,ch=240,span=HandR-HandL;
            float step=Mathf.Min(cw*.94f,(span-cw)/Math.Max(1,n-1));
            float total=step*(n-1)+cw,start=HandL+(span-total)/2;
            bool peek=PeekDetails;
            float hoverScale=peek?1.12f:1.4f,lift=peek?44:72;
            for(int i=0;i<n;i++)
            {
                int k=i;var c=s.hand[i];
                float t=n==1?0:(i-(n-1)/2f)/((n-1)/2f);
                float x=start+i*step,y=SafeB-ch-8+t*t*8;
                string why=b.CanPlace(i);
                bool can=why=="";
                int steps=can?b.StepsAfter(c):-1;
                var holder=K.Node(handRoot,"slot"+i,x,y,cw,ch);
                holder.localRotation=Quaternion.Euler(0,0,-t*5);
                bool dealMe=dealing;
                if(discardMode)CardView(holder,c,0,0,cw,ch,false,false,new Color(.9f,.4f,.3f,1),"BỎ LÁ NÀY",true);
                else if(steps>=0)CardView(holder,c,0,0,cw,ch,false,false,ComboAura[Mathf.Min(3,steps)],ComboBadge[Mathf.Min(3,steps)],true);
                else CardView(holder,c,0,0,cw,ch,false,!can,null,null,true);
                var hit=K.Hit(holder,0,0,cw,ch);
                var hov=hit.gameObject.AddComponent<Hover>();
                Vector2 home=holder.anchoredPosition;
                if(dealMe)DealIn(holder,i,-t*5);
                bool dragging=false;
                hov.enter=()=>{if(!holder||dragging||dragCard>=0||animating)return;holder.SetAsLastSibling();holder.localRotation=Quaternion.identity;Tw.Move(holder,home+new Vector2(0,lift),.1f);holder.localScale=new Vector3(hoverScale,hoverScale,1);Sfx.Play("hover",.3f);};
                hov.exit=()=>{if(!holder||dragging)return;holder.localRotation=Quaternion.Euler(0,0,-t*5);Tw.Move(holder,home,.1f);holder.localScale=Vector3.one;};
                AttachPeek(hit.gameObject,holder,c);
                var dh=hit.gameObject.AddComponent<DragHandle>();
                dh.onClick=()=>{HidePeek();PlaceCard5(k,0);};
                dh.onBegin=()=>{
                    if(animating)return;
                    dragging=true;dragCard=k;HidePeek();Tip.Hide();
                    holder.SetAsLastSibling();holder.localRotation=Quaternion.identity;holder.localScale=new Vector3(1.05f,1.05f,1);
                    var cg=holder.gameObject.GetComponent<CanvasGroup>()??holder.gameObject.AddComponent<CanvasGroup>();cg.blocksRaycasts=false;cg.alpha=.92f;
                    ShowDrop5(k,PointerStage());Sfx.Play("card",.5f);
                };
                dh.onDrag=()=>{
                    if(!dragging||!holder)return;
                    var p=PointerStage();
                    holder.anchoredPosition=new Vector2(p.x,-p.y);
                    ShowDrop5(k,p);
                };
                dh.onEnd=()=>{
                    if(!dragging)return;
                    dragging=false;dragCard=-1;ShowDrop(false,false);
                    if(!holder)return;
                    var cg=holder.gameObject.GetComponent<CanvasGroup>();if(cg){cg.blocksRaycasts=true;cg.alpha=1;}
                    var p=PointerStage();
                    if(OverTimeline(p)){HidePeek();PlaceCard5(k,ColAt(p));return;}
                    holder.localScale=Vector3.one;holder.localRotation=Quaternion.Euler(0,0,-t*5);Tw.Move(holder,home,.15f);
                };
            }
        }
        // Drop preview: highlights the beats the dragged card would take.
        void ShowDrop5(int handIndex,Vector2 p)
        {
            var b=game.beat;
            if(dropGlow==null){dropGlow=K.Node(handRoot.parent,"drop",0,0,1920,1080);dropGlow.SetSiblingIndex(handRoot.GetSiblingIndex());}
            K.Clear(dropGlow);
            if(handIndex<0||handIndex>=b.s.hand.Count)return;
            int beats=discardMode?1:b.Beats(b.s.hand[handIndex]);
            int col=ColAt(p);
            int at=col>0&&b.Free(col,beats)?col:b.FirstFree(beats);
            bool over=OverTimeline(p);
            if(at<=0){K.Txt(dropGlow,"Không đủ Nhịp trống",BX,PY-26,TLW,24,16,Art.Hex(0xFF9080),TextAnchor.MiddleCenter,Art.Heavy,1.4f);return;}
            var colr=over?new Color(1f,.79f,.24f,.95f):new Color(1f,.95f,.8f,.45f);
            float x=ColX(at),w=beats*BCW-4;
            K.Img(dropGlow,Art.UI("card_glow"),x-20,PY-20,w+40,PH+40,new Color(colr.r,colr.g,colr.b,over?.9f:.4f));
            SlotOutline(dropGlow,x,PY,w,PH,colr);
            K.Txt(dropGlow,over?"Thả vào Nhịp "+at+(beats>1?"–"+(at+beats-1):""):"Kéo lên khung nhịp",BX,PY-26,TLW,24,16,colr,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
        }
        void PlaceCard5(int handIndex,int at)
        {
            if(animating)return;
            var b=game.beat;
            if(discardMode)
            {
                if(b.Discard(handIndex,at)){Sfx.Play("draw");discardMode=false;RefreshCombat();}
                else FloatText(new Vector2(BX+BCW*2.5f,PY-20),"Không còn Nhịp trống",Art.Paper,30);
                return;
            }
            string why=b.CanPlace(handIndex,at>0?at:-1);
            if(why!=""&&at>0)why=b.CanPlace(handIndex);       // dropped on a busy beat: fall back to first free
            else if(why==""&&at>0){b.Place(handIndex,at);Sfx.Play("card");Tip.Hide();RefreshCombat();return;}
            if(why!=""){FloatText(new Vector2(BX+BCW*2.5f,PY-20),why,Art.Hex(0xFF9080),28);return;}
            b.Place(handIndex);Sfx.Play("card");Tip.Hide();RefreshCombat();
        }

        // ------------------------------------------------------------- execute + playback
        void Execute5()
        {
            if(game.screen!="combat"||animating||game.beat==null)return;
            var b=game.beat;var s=b.s;
            // Học Kiếm: Xuất Chiêu waits until the current lesson step asks for it
            if(game.tutorial!=null&&!game.tutorial.CanExecute(b)){FloatText(new Vector2(1500,740),"Làm theo khung hướng dẫn trước",Art.Gold,30);if(coachRoot)Tw.Shake(coachRoot,8,.25f);return;}
            discardMode=false;
            int hp0=s.hp;
            int turnPlayed=b.turn;
            var o=b.Execute();
            if(game.tutorial!=null){game.tutorial.Executed(turnPlayed);if(coachRoot)Destroy(coachRoot.gameObject);}
            lastSnap=-1;ClearTallies();
            animating=true;screenLocked=true;
            HidePeek();Tip.Hide();
            // the hand steps back while the frame plays so nothing covers the timeline
            foreach(Transform c in handRoot){var rt=(RectTransform)c;rt.localScale=Vector3.one;var cg=c.GetComponent<CanvasGroup>()??c.gameObject.AddComponent<CanvasGroup>();cg.alpha=.45f;cg.blocksRaycasts=false;}
            const float step=.72f; // room for melee dashes / projectiles to travel
            int lastBeat=o.events.Count>0?o.events.Max(e=>e.beat):1;
            // beat cursor travelling across the timeline (the timeline still shows the plan just played)
            var cursor=K.Node(fxLayer,"cursor",ColX(1),BY-6,BCW-4,EH+PH+20);
            K.Img(cursor,Art.UI("card_glow"),-16,-16,BCW+28,EH+PH+52,new Color(1f,.85f,.35f,.55f));
            Vector2 cursorHome=cursor.anchoredPosition; // move relative to where Place() put it (pivot-agnostic)
            Choreograph(o.events,step,lastBeat);
            for(int beat=1;beat<=lastBeat;beat++)
            {
                int bt=beat;float t0=(beat-1)*step;
                Tw.After(t0,()=>{if(cursor)Tw.Move(cursor,cursorHome+new Vector2(ColX(bt)-ColX(1),0),.12f);});
                int hitK=0;bool enemyPhase=false;
                foreach(var ev in o.events.Where(e=>e.beat==beat))
                {
                    int idx=o.events.IndexOf(ev);
                    if(ev.kind=="hit"||ev.kind=="trade"||ev.kind=="block"||ev.kind=="dodge")enemyPhase=true;
                    float impact;
                    if(ev.kind=="dmg")
                    {
                        // every blow lands on its own tick so multi-hit cards and kiếm pháp rattle off one by one
                        impact=enemyPhase?t0+.42f+hitK*.08f:t0+Arrive+hitK*.09f;hitK++;
                        var e2=ev;Tw.After(impact,()=>AddTally(e2.enemy,e2.amount));
                    }
                    else
                    {
                        PlayEvent(ev,t0);
                        impact=ev.kind=="fire"?t0+Arrive:ev.kind=="reveal"?t0+.08f:ev.kind=="move"?t0+.22f:ev.kind=="break"?t0+.18f:ev.kind=="status"?t0+.45f:t0+.38f;
                    }
                    // HP/Thế bars drain at the moment each blow lands, not at the end of the turn
                    Tw.After(impact,()=>ApplySnap(ev,idx));
                }
            }
            float total=lastBeat*step+.5f;
            Tw.After(total-.1f,FinishTallies);
            Tw.After(total+.35f,()=>{
                if(cursor)Destroy(cursor.gameObject);
                ResetFighters();
                animating=false;
                game.CheckCombat();
                if(game.screen!="combat")
                {
                    bool win=game.screen=="reward"||game.screen=="tutorial_end"||(game.screen=="end"&&game.run.hp>0);
                    if(win){Sfx.Play("win");Banner("THẮNG TRẬN",Art.Bright,.8f);CoinShower();HeroAct("victory");}
                    else{Banner("KIẾM CHƯA TẬN Ý",Art.Hex(0xFF7060),.9f);}
                    Tw.After(1.1f,()=>{screenLocked=false;Dirty();});
                }
                else{screenLocked=false;RefreshCombat();Banner("LƯỢT "+game.beat.turn,Art.Paper,.35f);}
            });
        }
        Vector2 FoeTop(int i)
        {
            var s=game.beat.s;var feet=EnemyFeet(Mathf.Clamp(i,0,s.enemies.Count-1),s.enemies.Count);
            return new Vector2(feet.x,feet.y-300);
        }
        int lastSnap=-1;
        // ---- Balatro-style damage tally: each hit pops a number off the enemy, and a running total above
        // its head ticks up, punches bigger and heats from white to gold to red as it grows.
        class Tally{public RectTransform root;public Text txt;public int total,shown;public float heat;}
        readonly Dictionary<int,Tally> tallies=new Dictionary<int,Tally>();
        void ClearTallies(){foreach(var t in tallies.Values)if(t.root)Destroy(t.root.gameObject);tallies.Clear();}
        void AddTally(int j,int amount)
        {
            if(game.beat==null||j<0||amount<=0)return;
            var s=game.beat.s;if(j>=s.enemies.Count)return;
            var top=FoeTop(j);
            FoeAct(j,"hurt");
            if(j<enemySprites.Count&&enemySprites[j]){HitTint(enemySprites[j],new Color(1f,.4f,.35f),.25f);var sc=SpriteCenter(enemySprites[j]);Burst(sc+new Vector2(UnityEngine.Random.Range(-40,40),UnityEngine.Random.Range(-60,30)),Art.Hex(0xFFE0A0),6,200,9,.4f,300);}
            // the single hit: bounces out sideways and falls away
            var pop=K.Txt(fxLayer,amount.ToString(),top.x-80+UnityEngine.Random.Range(-50,50),top.y+40,160,70,44,Color.white,TextAnchor.MiddleCenter,Art.Title,3f,true);
            var prt=pop.rectTransform;var pg=pop.gameObject.AddComponent<CanvasGroup>();Vector2 p0=prt.anchoredPosition;float dx=UnityEngine.Random.Range(-60f,60f);
            Tw.Run(.7f,k=>{if(!prt)return;float up=Mathf.Sin(k*Mathf.PI)*70;prt.anchoredPosition=p0+new Vector2(dx*k,up-k*20);float sc=k<.15f?Mathf.Lerp(.4f,1.35f,k/.15f):Mathf.Lerp(1.35f,1f,(k-.15f)/.85f);prt.localScale=new Vector3(sc,sc,1);pg.alpha=k<.7f?1:1-(k-.7f)/.3f;},()=>{if(prt)Destroy(prt.gameObject);});
            Tally t;
            if(!tallies.TryGetValue(j,out t)||!t.root)
            {
                t=new Tally();
                t.root=K.Node(fxLayer,"tally"+j,top.x-150,top.y-70,300,90);
                t.txt=K.Txt(t.root,"0",0,0,300,90,64,Color.white,TextAnchor.MiddleCenter,Art.Title,4f,true);
                tallies[j]=t;
            }
            int from=t.total;t.total+=amount;int to=t.total;
            float maxHp=Mathf.Max(1,s.enemies[j].maxHp);
            t.heat=Mathf.Clamp01(t.total/(maxHp*.6f));
            Color col=t.heat<.5f?Color.Lerp(Color.white,Art.Bright,t.heat*2):Color.Lerp(Art.Bright,Art.Hex(0xFF5A3A),(t.heat-.5f)*2);
            var tt=t;var rt=t.root;
            Sfx.Play("coin",.35f,1f+Mathf.Min(1f,tt.heat)*.6f);
            Tw.Run(.22f,k=>{if(!rt||tt.txt==null)return;tt.shown=Mathf.RoundToInt(Mathf.Lerp(from,to,k));tt.txt.text=tt.shown.ToString();tt.txt.color=col;
                float big=1.55f+tt.heat*.5f;float sc=k<.35f?Mathf.Lerp(1f,big,k/.35f):Mathf.Lerp(big,1f+tt.heat*.25f,(k-.35f)/.65f);rt.localScale=new Vector3(sc,sc,1);
                rt.localRotation=Quaternion.Euler(0,0,Mathf.Sin(k*Mathf.PI*3)*(4+tt.heat*6)*(1-k));});
        }
        void FinishTallies()
        {
            foreach(var t in tallies.Values)
            {
                var rt=t.root;if(!rt)continue;
                var g=rt.gameObject.AddComponent<CanvasGroup>();
                Tw.Scale(rt,rt.localScale.x*1.25f,rt.localScale.x,.2f);
                Tw.Fade(g,1,0,.35f,.35f,()=>{if(rt)Destroy(rt.gameObject);});
            }
            tallies.Clear();
        }
        // Show the fighters as they were right after event #idx (the engine has already resolved the whole turn).
        void ApplySnap(BeatEvent ev,int idx)
        {
            if(game.beat==null||ev.foeHp==null||idx<=lastSnap||!combatBuilt)return;
            lastSnap=idx;
            var s=game.beat.s;
            int hp=s.hp,blk=s.block;
            var keep=s.enemies.Select(e=>new int[]{e.hp,e.posture,e.block}).ToList();
            s.hp=ev.heroHp;s.block=Math.Max(0,ev.heroBlock);
            for(int i=0;i<s.enemies.Count&&i<ev.foeHp.Length;i++){s.enemies[i].hp=ev.foeHp[i];s.enemies[i].posture=ev.foePost[i];s.enemies[i].block=ev.foeBlock[i];}
            try{BuildEnemies();BuildHeroStatus();}
            finally
            {
                s.hp=hp;s.block=blk;
                for(int i=0;i<s.enemies.Count;i++){s.enemies[i].hp=keep[i][0];s.enemies[i].posture=keep[i][1];s.enemies[i].block=keep[i][2];}
            }
        }
        void PlayEvent(BeatEvent ev,float t0)
        {
            var s=game.beat.s;
            Vector2 hero=new Vector2(HeroFeet.x,HeroFeet.y-320);
            Action<int,string,Color,int> onFoe=(j,txt,col,size)=>{
                if(j==-2){for(int k=0;k<s.enemies.Count;k++){int kk=k;FloatText(FoeTop(kk),txt,col,size);}}
                else if(j>=0)FloatText(FoeTop(j),txt,col,size);
            };
            switch(ev.kind)
            {
                case "fire":
                    Tw.After(t0,()=>{
                        if(ev.amount>0||ev.enemy!=-1)
                        {
                            var idxs=ev.enemy==-2?Enumerable.Range(0,s.enemies.Count).Where(z=>s.enemies[z].hp>0||z<enemySprites.Count&&enemySprites[z]&&enemySprites[z].gameObject.activeSelf).ToList():ev.enemy>=0?new List<int>{ev.enemy}:new List<int>();
                            bool hasId=!string.IsNullOrEmpty(ev.id);
                            string grp=hasId&&data.cards.Any(cd=>cd.id==ev.id)?data.Card(ev.id).group:"Kiếm";
                            if(hasId)HeroAct(CardAction(ev.id,grp));
                            if(hasId&&IsRangedCard(ev.id))
                            {
                                // ranged: the sword-light leaves the blade and flies to the target
                                Sfx.Play("slash",1,1.3f);
                                foreach(var j in idxs)PinkCrescent(HeroTip(),FoeCenter(j),Arrive-.02f);
                                Tw.After(Arrive-.02f,()=>CardFx(ev));
                            }
                            else
                            {
                                // melee: dash all the way to the target, strike, come back
                                                                Tw.After(Arrive-.03f,()=>{Sfx.Play("slash");if(hasId)CardFx(ev);});
                            }
                            foreach(var j in idxs)
                            {
                                int jj=j;Tw.After(Arrive,()=>{var pj=jj<enemySprites.Count?Pup(enemySprites[jj]):null;if(pj!=null)pj.Shake(16,.3f);PixAt("hit",FoeFloor(jj,-40));});
                                if(!string.IsNullOrEmpty(ev.id))continue; // Hoa Sơn pink sword-light replaces the plain slash
                                if(Pix.On&&PixAt("slash_red",StrikeFeet(j))!=null)continue;
                                var feet=EnemyFeet(j,s.enemies.Count);
                                var fx=K.Img(fxLayer,Art.UI("fx_slash"),feet.x-200,feet.y-330,400,200,Art.Cream);
                                fx.rectTransform.localRotation=Quaternion.Euler(0,0,UnityEngine.Random.Range(-35,15));
                                var g=fx.gameObject.AddComponent<CanvasGroup>();Tw.Scale(fx.transform,.6f,1.15f,.2f);Tw.Fade(g,1,0,.35f,.05f,()=>{if(fx)Destroy(fx.gameObject);});
                            }
                        }
                        else {Sfx.Play("card",.6f);FloatText(new Vector2(hero.x,hero.y+60),ev.text,Art.Paper,30);if(!string.IsNullOrEmpty(ev.id)&&data.cards.Any(cd=>cd.id==ev.id)){HeroAct(CardAction(ev.id,data.Card(ev.id).group));CardFx(ev);}}
                    });
                    break;
                case "move":
                    Tw.After(t0+.2f,()=>{Banner(ev.text,Art.Bright,.3f);Sfx.Play("heavy");Tw.Shake(screenLayer,10,.25f);MoveBurst();MoveFx(ev);HeroAct("spin");});
                    break;
                case "break":Tw.After(t0+.18f,()=>{Sfx.Play("heavy",.8f,.8f);onFoe(ev.enemy,"THẤT THẾ",Art.Gold,46);ShatterFx(ev.enemy);FoeAct(ev.enemy,"stagger");if(ev.enemy>=0){PixAt("crit_gold",FoeFloor(ev.enemy,-20));PixAt("stun_gold",FoeFloor(ev.enemy,0)+new Vector2(0,-84),false,.1f,1.1f);}});break;
                case "kill":Tw.After(t0+.25f,()=>Sfx.Play("heavy",.7f,.7f));break;
                case "phase":
                    Tw.After(t0+.3f,()=>{Sfx.Play("heavy",1f,.6f);Flash(new Color(.5f,0,0,.35f),.6f);Tw.Shake(screenLayer,22,.5f);Banner("DẠNG 2 · "+ev.text,Art.Hex(0xFF5A3A),.9f);
                        if(ev.enemy>=0&&ev.enemy<enemySprites.Count&&enemySprites[ev.enemy]){var sp=enemySprites[ev.enemy];Revive(sp);Tw.Scale(sp,1.25f,1f,.5f);PixAt("darkboom",FoeFloor(ev.enemy));RingFx(SpriteCenter(sp),Art.Hex(0xFF3A2A,.9f),620,.7f);Burst(SpriteCenter(sp),Art.Hex(0xFF5A3A),24,320,14,.8f,60);}});
                    break;
                case "movefx":Tw.After(t0+.3f,()=>FloatText(new Vector2(hero.x,hero.y-40),ev.text,Art.Bright,34));break;
                case "reveal":Tw.After(t0,()=>onFoe(ev.enemy,"LỘ SƠ HỞ",Art.Gold,40));break;
                case "fizzle":Tw.After(t0,()=>FloatText(hero,ev.text,Art.Muted,30));break;
                case "qi":Tw.After(t0,()=>FloatText(hero,"+"+ev.amount+" Nội Lực",Art.BlockBlue,36));break;
                case "yi":Tw.After(t0+.5f,()=>{FloatText(new Vector2(hero.x,hero.y-70),"+1 Kiếm Ý ("+ev.amount+")",Art.Bright,32);PixAt("burst_gold",new Vector2(HeroFeet.x,FeetY-60));});break;
                case "guard":Tw.After(t0+.25f,()=>{Sfx.Play("block");onFoe(ev.enemy,"+"+ev.amount+" Đỡ",Art.BlockBlue,40);FoeAct(ev.enemy,"block");});break;
                case "evade":Tw.After(t0+.25f,()=>{onFoe(ev.enemy,ev.text,Art.Green,38);FoeAct(ev.enemy,"dodge");});break;
                case "cancel":Tw.After(t0+.25f,()=>onFoe(ev.enemy,"Đòn bị hủy",Art.Muted,36));break;
                case "hit":case "trade":case "block":case "dodge":
                    EnemyAttackFx(ev,t0);
                    Tw.After(t0+.38f,()=>{
                        if(ev.kind=="dodge"){Sfx.Play("hover",1,1.6f);FloatText(hero,"NÉ!",Art.Green,52);Afterimage(heroSprite,new Vector2(90,0),new Color(.55f,1f,.85f,.8f));HeroAct("dodge");}
                        else if(ev.kind=="block"){Sfx.Play("block");FloatText(hero,"ĐỠ",Art.BlockBlue,50);HeroAct("block");PixAt("parry",new Vector2(HeroFeet.x+110,FeetY));RingFx(SpriteCenter(heroSprite),Art.Hex(0x7FB8FF,.9f),360,.4f);Burst(SpriteCenter(heroSprite)+new Vector2(80,0),Art.Hex(0xBFE0FF),8,220,8,.35f,200);}
                        else
                        {
                            Sfx.Play("hurt");var ph=Pup(heroSprite);if(ph!=null)ph.Shake(20,.3f);HitTint(heroSprite,new Color(1f,.35f,.3f),.3f);HeroAct("hurt");PixAt("hit",new Vector2(HeroFeet.x+40,FeetY),true);
                            if(ev.amount>0){Flash(new Color(.6f,0,0,.22f));FloatText(hero,(ev.kind=="trade"?"ĐỔI ĐÒN −":"−")+ev.amount,ev.kind=="trade"?Art.Hex(0xFFA040):Art.Hex(0xFF6A5A),ev.kind=="trade"?48:60);}
                        }
                    });
                    break;
                case "status":Tw.After(t0+.45f,()=>{FloatText(hero,"−"+ev.amount+" "+ev.text,Art.Green,34);PixAt("poison",new Vector2(HeroFeet.x,FeetY+12),false,0,1.4f);});break;
            }
        }
        void UsePotion5(int i)
        {
            if(game.beat==null||animating||game.run.potions[i]<=0)return;
            if(game.beat.Potion(i)){Sfx.Play("coin");FloatText(new Vector2(HeroFeet.x,HeroFeet.y-360),"Dụng dược",Art.Green,40);RefreshCombat();}
        }
    }

}
// ===== Học Kiếm (07/11): coach panel over the 5-beat combat screen + the closing screen =====
namespace HoaSon.UI
{
    public partial class GameUI
    {
        RectTransform coachRoot;
        // where each lesson points (stage coordinates, top-left origin)
        Rect CoachFocus(string f)
        {
            float W=BCW*FrameN;
            switch(f)
            {
                case "timeline":return new Rect(BX-10,BY-4,W+20,EH+PH+16);
                case "move":return new Rect(BX-10,LY-92,W+20,84);
                case "forecast":return new Rect(1508,764,364,48);
                case "exec":return new Rect(1558,812,264,84);
                case "yi":return new Rect(OrbCX-124,OrbCY-OrbR-110,248,64);
                case "qi":return new Rect(OrbCX-OrbR-6,OrbCY-OrbR-6,OrbR*2+12,OrbR*2+12);
                case "hand":return new Rect(HandL,SafeB-262,HandR-HandL,262);
            }
            if(f.StartsWith("beat")){int n;if(int.TryParse(f.Substring(4),out n)&&n>=1&&n<=FrameN)return new Rect(ColX(n)-2,BY-4,BCW,EH+PH+16);}
            return new Rect(0,0,0,0);
        }
        void BuildCoach()
        {
            var t=game.tutorial;var st=t.Current;
            if(st==null||animating)return;
            coachRoot=K.Node(topLayer,"coach",0,0,1920,1080);
            // highlight: soft glow, gold outline and a bouncing marker above the target
            var r=CoachFocus(st.focus);
            if(r.width>0&&!(st.free&&t.hidden))
            {
                // QA 07/11: card_glow + Pulse painted an opaque block over the target — now a breathing translucent fill + double gold frame
                var fill=K.Rect(coachRoot,r.x,r.y,r.width,r.height,new Color(1f,.85f,.35f,.10f));
                Tw.Run(60f,k=>{if(fill)fill.color=new Color(1f,.85f,.35f,.06f+.10f*(Mathf.Sin(Time.time*4)+1)*.5f);});
                SlotOutline(coachRoot,r.x-4,r.y-4,r.width+8,r.height+8,Art.Gold);
                SlotOutline(coachRoot,r.x-1,r.y-1,r.width+2,r.height+2,new Color(1f,.9f,.55f,.8f));
                var mark=K.Txt(coachRoot,"▼",r.x+r.width/2-30,r.y-58,60,50,44,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,2.4f);
                var mrt=mark.rectTransform;Vector2 m0=mrt.anchoredPosition;
                Tw.Run(60f,k=>{if(mrt)mrt.anchoredPosition=m0+new Vector2(0,Mathf.Abs(Mathf.Sin(Time.time*4))*12);});
            }
            if(st.free&&t.hidden)return;
            // the lesson card, top centre (clear of the fighters' heads and the kiếm pháp panel)
            float px=580,py=96,pw=760,ph=212;
            K.Panel(coachRoot,"panel_paper",px,py,pw,ph,new Color(1,1,1,.97f));
            K.Hit(coachRoot,px,py,pw,ph); // swallow clicks on the card itself
            int total=t.steps.Count(z=>!z.free),at=Mathf.Min(t.index+1,total);
            K.Txt(coachRoot,"HỌC KIẾM"+(st.free?"":" · "+at+"/"+total),px+32,py+18,300,24,15,Art.Hex(0x8A5A2A),TextAnchor.MiddleLeft,Art.Heavy);
            K.Txt(coachRoot,st.title,px+32,py+40,pw-64,40,30,Art.Hex(0xA8322A),TextAnchor.MiddleLeft,Art.Title);
            var body=K.Txt(coachRoot,st.text,px+32,py+84,pw-64,76,21,Art.TextOnDark,TextAnchor.UpperLeft,Art.Body);
            body.supportRichText=true;body.resizeTextForBestFit=true;body.resizeTextMaxSize=21;body.resizeTextMinSize=15;
            float by=py+ph-50;
            if(st.manual)K.Button(coachRoot,"Tiếp ▶",px+pw-212,by,180,40,Btn.Red,()=>{game.tutorial.Next();Sfx.Play("card");RefreshCombat();},true,19);
            else if(st.free)K.Button(coachRoot,"Đã hiểu",px+pw-212,by,180,40,Btn.Jade,()=>{game.tutorial.hidden=true;RefreshCombat();},true,19);
            else K.Txt(coachRoot,st.exec?"Bấm XUẤT CHIÊU để tiếp tục":"Làm theo để tiếp tục",px+pw-372,by,340,40,16,Art.Hex(0x8A5A2A),TextAnchor.MiddleRight,Art.Heavy);
            K.Button(coachRoot,"Bỏ qua Học Kiếm",px+32,by,200,40,Btn.Dark,GoMainMenu,true,16);
        }
        void BuildTutorialEnd()
        {
            K.Img(screenLayer,Art.UI("vignette"),0,0,1920,1080);
            K.Title(screenLayer,"HỌC KIẾM VIÊN MÃN",0,150,1920,130,92,Art.Bright);
            K.Txt(screenLayer,"Sư huynh thu kiếm, gật đầu: \"Đủ để hạ sơn rồi.\"",260,290,1400,50,28,Art.Paper,TextAnchor.MiddleCenter,Art.Light,1.4f);
            K.Panel(screenLayer,"panel_paper",460,370,1000,370);
            K.Txt(screenLayer,"ĐIỀU ĐÃ HỌC",500,392,920,34,22,Art.Hex(0xA8322A),TextAnchor.MiddleLeft,Art.Heavy);
            string[] lessons=
            {
                "Đọc đòn địch trên khung trước, thủ đúng nhịp nó đánh",
                "Nhịp để trống là đứng yên: trúng đòn nếu địch đánh vào đó",
                "Lá liền nhau đúng thứ tự thành kiếm pháp, nổ ở lá cuối",
                "Né, đỡ trọn hoặc trần đòn mà sống: +1 Kiếm Ý, kiếm pháp kế mạnh hơn",
                "Nội Lực đầy lại mỗi lượt; mỗi lá vàng tốn 1, Điều Tức cộng 2"
            };
            for(int i=0;i<lessons.Length;i++)K.Txt(screenLayer,"✦  "+lessons[i],500,436+i*56,920,48,22,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Body);
            K.Txt(screenLayer,"Quên luật thì mở Cài đặt → Hướng dẫn, hoặc rê chuột vào bất kỳ thứ gì trên màn hình.",260,760,1400,36,19,Art.Gold,TextAnchor.MiddleCenter,Art.Light);
            K.Button(screenLayer,"Về Hoa Sơn Kiếm Các",460,830,480,90,Btn.Paper,()=>{game.QuitTutorial();game.screen="menu";Dirty();},true,28);
            K.Button(screenLayer,"HẠ SƠN",980,830,480,90,Btn.Red,()=>{game.New();Dirty();},true,32);
        }
    }
}
