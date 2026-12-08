using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace HoaSon.UI
{
    public partial class GameUI
    {
        // Map drawn bottom→top on a paper scroll, like Slay the Spire. Four lanes; floor count depends on the chapter.
        // Floor 1 sits just above the bottom rod, the boss just under the chapter title.
        // The boss floor gets a wider gap (1.6 steps) so the big boss seal never touches the rest stop below it.
        const float MapBottom=962,MapTop=306,BossGap=1.6f;
        float RowStep{get{return (MapBottom-MapTop)/Mathf.Max(1f,game.Rows-2+BossGap);}}
        float RowY(int row)
        {
            int last=game.Rows-1;
            return row<last?MapBottom-row*RowStep:MapBottom-(last-1)*RowStep-BossGap*RowStep;
        }
        Vector2 MapPoint(int row,int lane)
        {
            float x=960+(lane-1.5f)*190+Mathf.Sin(row*1.37f+lane*2.1f)*14;
            if(game.MergedRow(row))x=960;
            float y=RowY(row);
            return new Vector2(x,y);
        }
        /// <summary>Tên ảnh biểu tượng của từng loại nút trên bản đồ; loại lạ mặc định là biểu tượng giao chiến.</summary>
        static string NodeIcon(string kind)
        {
            switch(kind)
            {
                case "elite":    return "map_elite";
                case "boss":     return "map_boss";
                case "shop":     return "map_shop";
                case "rest":     return "map_rest";
                case "mentor":   return "map_mentor";
                case "event":    return "map_event";
                case "treasure": return "map_treasure";
                default:         return "map_combat";
            }
        }
        Image NodeImage(Transform parent,string kind,float x,float y,float s)
        {
            if(kind=="treasure"&&!Art.Has("UI/map_treasure"))
            {
                var seal=K.Img(parent,Art.UI("seal_red"),x,y,s,s,null,false,1,true);
                var bag=K.Img(seal.transform,Art.UI("item_pouch"),s*.16f,s*.14f,s*.68f,s*.68f,Art.Hex(0xFFE2A0));bag.preserveAspect=true;
                return seal;
            }
            return K.Img(parent,Art.UI(NodeIcon(kind)),x,y,s,s,null,false,1,true);
        }
        string EliteName()
        {
            var ids=data.chapters[game.run.chapter].elite.Split('|');
            return ids.Length==1?data.Enemy(ids[0]).name:"Tinh anh Hắc Thiên";
        }
        string NodeName(string kind)
        {
            switch(kind)
            {
                case "combat":return "Giao chiến";
                case "elite":return "Tinh anh";
                case "boss":return data.Enemy(data.chapters[game.run.chapter].boss).name;
                case "shop":return "Thương nhân";
                case "rest":return "Trạm nghỉ";
                case "mentor":return "Người hướng dẫn";
                case "treasure":return "Bảo rương";
                default:return "Kỳ ngộ giang hồ";
            }
        }
        string NodeTip(string kind)
        {
            switch(kind)
            {
                case "combat":return "Giao chiến|"+(game.run.combats<3?"Nhóm địch dễ (trận "+(game.run.combats+1)+"/3 đầu chương).":"Nhóm địch khó, thường đi đôi.")+" Thắng: Bạc và chọn 1 trong 3 thẻ.";
                case "elite":return "Tinh anh · "+EliteName()+"|Địch mạnh, đọc nhóm chiêu bạn lặp lại. Thắng: 15 Bạc, chọn 1 trong 3 vật (ít nhất 1 Hiếm) và 1 thẻ.";
                case "boss":return "Thủ lĩnh chương|"+NodeName("boss")+". Thắng: 1 vật Truyền thuyết, +5 Sinh lực tối đa, mở rộng Hành Trang, 30 Bạc.";
                case "shop":return "Thương nhân|Hàng đổi theo từng chuyến: vật phẩm (thỉnh thoảng có thẻ), thuốc, mở rộng lưới, tẩy thẻ.";
                case "rest":return "Trạm nghỉ|Hồi "+game.RestHeal+" Sinh lực, luyện một thẻ, hoặc trừ bỏ vật nguyền rủa.";
                case "mentor":return "Người hướng dẫn|Bán mọi kiếm pháp và Tuyệt Học (rẻ hơn 15%). Thiếu Bạc thì đặt cược vòng quay.";
                case "treasure":return "Bảo rương|Chọn 1 trong 3 vật phẩm, ít nhất 1 Hiếm. Không phải giao chiến.";
                default:return "Kỳ ngộ|Một sự kiện với hai lựa chọn; một bên an toàn, một bên đánh đổi.";
            }
        }

        // ---- scrolling map (redesign): one tall parchment column, ~150px per floor, centred on where you are
        const float MapVX=470,MapVY=150,MapVW=980,MapVH=905,MapStep=150,MapPadTop=150,MapPadBot=120,MapBossExtra=70;
        float mapScrollY=-1;int mapScrollChapter=-1;
        float MapContentH{get{return MapPadTop+MapBossExtra+(game.Rows-1)*MapStep+MapPadBot;}}
        /// <summary>
        /// Vị trí (trong cuộn giấy, trục y hướng xuống) của nút ở tầng row, làn lane. Tầng 1 nằm dưới cùng, thủ lĩnh trên cùng và cách xa hơn một chút.
        /// Mỗi làn cách nhau 200 điểm quanh giữa cuộn, cộng một độ lệch nhỏ theo hàm sin để bản đồ trông tự nhiên thay vì thẳng hàng;
        /// tầng "gộp" (cả 4 ô cùng loại) chỉ có một nút ở chính giữa.
        /// </summary>
        Vector2 MapPos(int row,int lane)
        {
            float contentHeight=MapContentH;
            int last=game.Rows-1;
            float y=contentHeight-MapPadBot-row*MapStep-(row==last?MapBossExtra:0);
            float x=MapVW/2+(lane-1.5f)*200+Mathf.Sin(row*1.37f+lane*2.1f)*16;
            if(game.MergedRow(row))x=MapVW/2;
            return new Vector2(x,y);
        }
        /// <summary>
        /// Tập các ô còn ĐI TỚI ĐƯỢC từ chỗ người chơi đang đứng (mỗi ô mã hoá thành số tầng×4+làn). Thuật toán lan dần theo tầng:
        /// bắt đầu từ các ô có thể bước vào ngay, rồi ở mỗi tầng kế giữ lại những ô có đường nối từ ít nhất một ô của "mặt trận" hiện tại.
        /// Giao diện dùng tập này để làm sáng đường còn đi được và làm mờ đường đã mất.
        /// </summary>
        HashSet<int> Reachable()
        {
            var r=game.run;
            var set=new HashSet<int>();
            int lanes=Journey.Lanes;
            var front=new List<int>();   // các làn đang đi tới được ở tầng đang xét
            for(int l=0;l<lanes;l++)if(game.CanEnter(r.row,l))front.Add(l);
            for(int row=r.row;row<game.Rows;row++)
            {
                foreach(var l in front)set.Add(row*lanes+l);
                if(row+1>=game.Rows)break;
                var next=new List<int>();
                for(int b=0;b<lanes;b++)
                {
                    if(game.MergedRow(row+1)&&b!=1)continue;   // tầng gộp chỉ có nút ở làn giữa
                    if(front.Any(a=>game.MergedRow(row)||game.MergedRow(row+1)||game.Edge(row,a,b)))next.Add(b);
                }
                front=next;
            }
            return set;
        }
        static readonly Dictionary<string,Color> NodeTint=new Dictionary<string,Color>{
            {"combat",new Color(.62f,.24f,.2f)},{"elite",new Color(.75f,.15f,.12f)},{"boss",new Color(.55f,.05f,.08f)},{"event",new Color(.25f,.42f,.6f)},
            {"treasure",new Color(.78f,.58f,.18f)},{"shop",new Color(.6f,.45f,.25f)},{"rest",new Color(.85f,.45f,.15f)},{"mentor",new Color(.2f,.45f,.62f)}};

        /// <summary>
        /// Dựng màn BẢN ĐỒ HÀNH TRÌNH. Gồm 4 vùng: dải tiêu đề chương (<see cref="BuildMapHeader"/>), cuộn giấy dọc ở giữa chứa các nút
        /// và đường nối (<see cref="BuildMapScroll"/>), bảng nhân vật + lựa chọn chặng kế bên phải (<see cref="BuildMapHeroPanel"/>),
        /// bảng chú giải bên trái (<see cref="BuildMapLegend"/>). <c>reach</c> là tập các ô còn đi tới được từ chỗ người chơi đang đứng.
        /// </summary>
        void BuildMap()
        {
            var r=game.run;int rows=game.Rows,lanes=Journey.Lanes;
            var reach=Reachable();
            BuildMapHeader(r,rows);
            BuildMapScroll(r,rows,lanes,reach);
            BuildMapHeroPanel(r,lanes);
            BuildMapLegend(rows,lanes,reach);
        }
        /// <summary>Dải tiêu đề cố định phía trên: tên chương, lời dẫn truyện và tầng hiện tại.</summary>
        void BuildMapHeader(Run r,int rows)
        {
            // ---- header ribbon (fixed)
            K.Panel(screenLayer,"panel_dark",MapVX-10,92,MapVW+20,62,new Color(1,1,1,.92f));
            K.Title(screenLayer,data.chapters[r.chapter].name,MapVX+20,92,420,62,34,Art.Gold,TextAnchor.MiddleLeft);
            K.Txt(screenLayer,data.chapters[r.chapter].story,MapVX+330,92,MapVW-460,62,16,Art.Paper,TextAnchor.MiddleLeft,Art.Light);
            K.Txt(screenLayer,"Tầng "+Mathf.Min(rows,r.row+1)+"/"+rows+"\n<size=13>cuộn chuột ▲▼</size>",MapVX+MapVW-130,94,130,58,18,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy);
        }
        /// <summary>
        /// Cuộn giấy dọc chứa bản đồ (tầng 1 ở dưới cùng, thủ lĩnh ở trên cùng). Vẽ lần lượt: nền + dải tầng, đường nối, các nút,
        /// dấu chân nhân vật; cuối cùng cuộn mượt tới tầng hiện tại và nhớ vị trí người chơi đã cuộn.
        /// </summary>
        void BuildMapScroll(Run r,int rows,int lanes,HashSet<int> reach)
        {
            // ---- scrolling body
            float H=MapContentH;
            var content=Scroll(screenLayer,MapVX,MapVY,MapVW,MapVH,H);
            var sr=content.parent.GetComponent<ScrollRect>();sr.scrollSensitivity=90;
            K.Panel(content,"panel_paper",0,0,MapVW,H,new Color(.97f,.93f,.84f));
            // floor bands: alternate shading + floor numbers, current floor highlighted
            for(int row=0;row<rows;row++)
            {
                float y=MapPos(row,0).y;bool cur=row==r.row;
                if(cur)K.Rect(content,30,y-MapStep*.45f,MapVW-60,MapStep*.9f,new Color(.95f,.75f,.35f,.18f));
                else if(row%2==0)K.Rect(content,30,y-MapStep*.45f,MapVW-60,MapStep*.9f,new Color(.55f,.42f,.25f,.05f));
                K.Txt(content,row==rows-1?"★":(row+1).ToString(),28,y-20,52,40,cur?26:18,cur?Art.Red:Art.Hex(0x9A8A6A),TextAnchor.MiddleCenter,Art.Heavy);
            }
            var paths=K.Node(content,"paths",0,0,MapVW,H);
            var nodes=K.Node(content,"nodes",0,0,MapVW,H);
            DrawMapPaths(paths,r,rows,lanes,reach);
            Vector2 heroAt=DrawMapNodes(nodes,r,rows,lanes,reach,H);
            // the hero's marker: where you stand now (below floor 1 at the start)
            var mk=K.Node(nodes,"hero",heroAt.x+34,heroAt.y-96,64,80);
            K.Img(mk,Dot(),2,48,60,30,new Color(0,0,0,.35f));
            K.Fit(mk,Art.Get("Chars/char_hero"),0,0,64,80);
            mk.gameObject.AddComponent<Bob>().amp=3;
            // scroll so the current floor sits in the lower-middle of the view; glide there from the last position
            float want=Mathf.Clamp(MapPos(Mathf.Min(r.row,rows-1),1).y-MapVH*.62f,0,Mathf.Max(0,H-MapVH));
            float from=mapScrollChapter==r.chapter&&mapScrollY>=0?mapScrollY:Mathf.Max(0,H-MapVH);
            content.anchoredPosition=new Vector2(0,from);
            Tw.Run(.6f,k=>{if(content)content.anchoredPosition=new Vector2(0,Mathf.Lerp(from,want,Tw.InOut(k)));},null,.15f);
            mapScrollY=want;mapScrollChapter=r.chapter;
            Tw.After(.8f,()=>{if(content)content.gameObject.AddComponent<ScrollMem>().on=y=>mapScrollY=y;}); // remember where the player scrolled

        }
        /// <summary>
        /// Vẽ các đường nối chấm chấm giữa hai tầng liên tiếp. Màu và độ đậm cho biết trạng thái: đỏ = đã đi qua, cam = từ chỗ đang đứng,
        /// nâu đậm = còn đi tới được, nhạt = không còn đường tới.
        /// </summary>
        void DrawMapPaths(Transform paths,Run r,int rows,int lanes,HashSet<int> reach)
        {
            for(int row=0;row<rows-1;row++)
                for(int a=0;a<lanes;a++)for(int b=0;b<lanes;b++)
                {
                    if(game.MergedRow(row)&&a!=1)continue;
                    if(game.MergedRow(row+1)&&b!=1)continue;
                    bool link=game.MergedRow(row)||game.MergedRow(row+1)||game.Edge(row,a,b);
                    if(!link)continue;
                    bool walked=row+1<r.row&&r.path.Count>row+1&&(game.MergedRow(row)||r.path[row]==a)&&(game.MergedRow(row+1)||r.path[row+1]==b);
                    bool fromHere=row+1==r.row&&r.path.Count>row&&(game.MergedRow(row)||r.path[row]==a);
                    bool ahead=reach.Contains(row*lanes+a)&&reach.Contains((row+1)*lanes+b);
                    Color c=walked?Art.Red:fromHere?Art.Hex(0xC07A2A):ahead?Art.Hex(0x7A6440):new Color(.45f,.38f,.28f,.25f);
                    DotLine(paths,MapPos(row,a),MapPos(row+1,b),c,walked?5:fromHere?5:ahead?3.5f:2.5f,walked?13:15);
                }
        }
        /// <summary>
        /// Vẽ các nút (huy hiệu tròn) của mọi tầng. Nút có thể bấm (<c>active</c>) có vòng sáng, nhún nhẹ, phóng to khi rê chuột và
        /// phát tiếng lật trang khi bấm; nút đã đi có dấu ✓, nút ngoài đường đi thì mờ. Trả về vị trí cuối cùng đã đi (để đặt dấu chân nhân vật).
        /// </summary>
        Vector2 DrawMapNodes(Transform nodes,Run r,int rows,int lanes,HashSet<int> reach,float H)
        {
            Vector2 heroAt=new Vector2(MapVW/2,H-MapPadBot+70);
            for(int row=0;row<rows;row++)
                for(int lane=0;lane<lanes;lane++)
                {
                    bool merged=game.MergedRow(row);
                    if(merged&&lane!=1)continue;
                    var p=MapPos(row,lane);
                    string kind=game.Node(row,lane);
                    bool visited=row<r.row&&r.path.Count>row&&(merged||r.path[row]==lane);
                    bool active=game.CanEnter(row,lane);
                    bool ahead=reach.Contains(row*lanes+lane);
                    if(visited)heroAt=p;
                    float sz=kind=="boss"?130:merged?92:kind=="elite"?86:78;
                    Color tint;if(!NodeTint.TryGetValue(kind,out tint))tint=Art.Ink;
                    // glow + ring under the medallion
                    if(active)
                    {
                        var g=K.Img(nodes,Dot(),p.x-sz,p.y-sz,sz*2,sz*2,new Color(1f,.8f,.35f,.7f));g.gameObject.AddComponent<AuraPulse>().baseColor=new Color(1f,.8f,.35f,.75f);
                        K.Img(nodes,Ring(),p.x-sz*.72f,p.y-sz*.72f,sz*1.44f,sz*1.44f,new Color(1f,.7f,.25f,.95f));
                    }
                    else if(ahead&&!visited)K.Img(nodes,Ring(),p.x-sz*.66f,p.y-sz*.66f,sz*1.32f,sz*1.32f,new Color(tint.r,tint.g,tint.b,.45f));
                    var node=NodeImage(nodes,kind,p.x-sz/2,p.y-sz/2,sz);
                    if(visited)node.color=new Color(.78f,.72f,.62f,1);
                    else if(!active&&!ahead&&kind!="boss")node.color=new Color(.75f,.7f,.62f,.38f);   // off your route
                    if(visited)K.Img(node.transform,Art.UI("stamp_check"),sz-34,-4,38,38);
                    // label under the node
                    bool showLabel=active||kind=="boss"||((ahead||visited)&&kind!="combat"&&kind!="event");
                    if(showLabel)
                    {
                        string nm=kind=="boss"?NodeName("boss"):kind=="elite"?"Tinh anh":NodeName(kind);
                        var lab=K.Txt(nodes,nm,p.x-100,p.y+sz/2-2,200,26,kind=="boss"?20:15,active?Art.Red:visited?Art.Hex(0x8A7A5A):new Color(tint.r*.8f,tint.g*.8f,tint.b*.8f),TextAnchor.UpperCenter,Art.Heavy);
                        if(!active&&!ahead&&!visited&&kind!="boss")lab.color=new Color(.5f,.45f,.38f,.4f);
                    }
                    if(active)
                    {
                        node.gameObject.AddComponent<HoverScale>().amount=1.15f;
                        node.gameObject.AddComponent<Bob>().amp=4;
                        int rr=row,ll=lane;
                        K.Click(node.gameObject,()=>{Sfx.Play("page");target=0;mapScrollY=-1;game.Enter(rr,ll);Dirty();});
                    }
                    Tip.Attach(node.gameObject,NodeTip(kind)+"\nTầng "+(row+1)+"/"+rows+(active?"\n<color=#3E7A5E>Bấm để đi.</color>":visited?"\nĐã đi qua.":ahead?"\nNằm trên đường đi được.":"\n<color=#A8322A>Không còn đường tới.</color>"));
                }
            return heroAt;
        }
        /// <summary>Bảng bên phải: chân dung và Sinh lực nhân vật, rồi danh sách các chặng có thể chọn ở tầng kế (mỗi chặng là một nút bấm).</summary>
        void BuildMapHeroPanel(Run r,int lanes)
        {
            // ---- right panel: hero + the choices in front of you
            float px=1470,py=150;
            K.Panel(screenLayer,"panel_dark",px,py,410,260);
            K.Fit(screenLayer,Art.Get("Chars/char_hero"),px+20,py+20,170,220);
            K.Title(screenLayer,"Lạc Thanh Phong",px+190,py+30,210,40,28,Art.Paper,TextAnchor.MiddleLeft);
            K.Txt(screenLayer,"Đệ tử Hoa Sơn",px+190,py+68,210,28,18,Art.Gold,TextAnchor.MiddleLeft,Art.Light);
            K.Bar(screenLayer,px+190,py+110,200,34,r.hp/(float)r.maxHp,Art.Hp,r.hp+"/"+r.maxHp,18);
            K.Txt(screenLayer,r.deck.Count+" thẻ · "+r.learned.Count+" chiêu đã học\n"+r.gear.Count(g=>g.x>=0)+" vật đang mang"+(r.gear.Any(g=>g.x<0)?" · <color=#E8B860>"+r.gear.Count(g=>g.x<0)+" trong kho</color>":""),px+190,py+152,210,60,16,Art.Paper,TextAnchor.UpperLeft,Art.Light);
            var choices=Enumerable.Range(0,lanes).Where(l=>game.CanEnter(r.row,l)&&!(game.MergedRow(r.row)&&l!=1)).ToList();
            float cy=py+280;
            K.Panel(screenLayer,"panel_dark",px,cy,410,70+choices.Count*70,new Color(1,1,1,.9f));
            K.Txt(screenLayer,"CHỌN CHẶNG KẾ · TẦNG "+(r.row+1),px+20,cy+12,370,30,18,Art.Gold,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
            for(int i=0;i<choices.Count;i++)
            {
                int ll=choices[i];string kind=game.Node(r.row,ll);int rr=r.row;
                var bt=K.Button(screenLayer,"   "+(kind=="boss"?NodeName("boss"):NodeName(kind)),px+20,cy+52+i*70,370,60,kind=="boss"||kind=="elite"?Btn.Red:Btn.Paper,()=>{Sfx.Play("page");target=0;mapScrollY=-1;game.Enter(rr,ll);Dirty();},true,20);
                NodeImage(bt.transform,kind,8,6,48);
                Tip.Attach(bt.gameObject,NodeTip(kind));
            }
        }
        /// <summary>Bảng chú giải bên trái: biểu tượng từng loại nút kèm số nút loại đó còn trên đường đi được, và ô thông báo.</summary>
        void BuildMapLegend(int rows,int lanes,HashSet<int> reach)
        {
            // ---- left: compact legend + notice
            float lx=50,ly=150;
            K.Panel(screenLayer,"panel_paper",lx,ly,390,500);
            K.Title(screenLayer,"Chú giải",lx,ly+12,390,40,28,Art.TextOnDark);
            string[] kinds={"combat","elite","event","treasure","shop","rest","mentor","boss"};
            for(int i=0;i<kinds.Length;i++)
            {
                int left=Enumerable.Range(0,rows*lanes).Count(ix=>reach.Contains(ix)&&game.Node(ix/lanes,ix%lanes)==kinds[i]&&!(game.MergedRow(ix/lanes)&&ix%lanes!=1));
                var ic=NodeImage(screenLayer,kinds[i],lx+24,ly+56+i*50,44);
                Tip.Attach(ic.gameObject,NodeTip(kinds[i]));
                K.Txt(screenLayer,kinds[i]=="boss"?"Thủ lĩnh":NodeName(kinds[i]),lx+82,ly+56+i*50,220,44,19,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Body);
                K.Txt(screenLayer,left>0?"×"+left:"—",lx+300,ly+56+i*50,70,44,18,left>0?Art.Red:Art.Hex(0x9A8A6A),TextAnchor.MiddleRight,Art.Heavy);
            }
            K.Txt(screenLayer,"×N = còn trên đường đi được",lx+24,ly+492-30,350,24,13,Art.Hex(0x7A6A4A),TextAnchor.MiddleLeft,Art.Light);
            if(game.notice!="")
            {
                K.Panel(screenLayer,"panel_dark",50,670,390,150,new Color(1,1,1,.95f));
                K.Txt(screenLayer,game.notice,70,680,350,130,18,Art.Paper,TextAnchor.MiddleCenter,Art.Light);
            }
        }
        void DotLine(Transform parent,Vector2 a,Vector2 b,Color c,float size,float gap)
        {
            Vector2 dir=(b-a).normalized;float trim=Mathf.Min(42f,Vector2.Distance(a,b)*.34f);a+=dir*trim;b-=dir*trim;
            float len=Vector2.Distance(a,b);
            var spr=Art.UI("dot");
            for(float d=0;d<=len;d+=gap)
            {
                var p=Vector2.Lerp(a,b,d/Mathf.Max(1,len));
                K.Img(parent,spr,p.x-size,p.y-size,size*2,size*2,c);
            }
        }
    }
    public class ScrollMem:MonoBehaviour{public Action<float> on;void Update(){if(on!=null)on(((RectTransform)transform).anchoredPosition.y);}}
    public class Throb:MonoBehaviour
    {
        Image img;void Start(){img=GetComponent<Image>();}
        void Update(){if(img){float k=(Mathf.Sin(Time.time*5)+1)*.5f;img.color=Color.Lerp(Color.white,new Color(1f,.82f,.7f),k);}}
    }
}
