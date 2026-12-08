using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace HoaSon.UI
{
    public partial class GameUI
    {
        float Cell{get{var r=game.run;if(r==null)return 118;return Mathf.Min(118f,Mathf.Min(740f/Inventory.W(r),600f/Inventory.H(r)));}}
        const float GridX=200,GridY=260;
        int invSelected=-1;bool invRotate;
        RectTransform invGhost;int invDragging=-1;RectTransform invPreview;

        bool invView; // read-only bag shown as an overlay during combat
        RectTransform IL{get{return invView?overlayLayer:screenLayer;}}
        void BuildInventory()
        {
            if(invView)K.Title(IL,"Hành Trang",0,40,1920,80,56,Art.Paper);
            if(invView)K.Txt(IL,"Chỉ xem trong trận — sắp xếp lại ở bản đồ, cửa hàng hoặc sau trận.",300,112,1320,36,22,Art.Gold,TextAnchor.MiddleCenter,Art.Light);
            else Header("Hành Trang",Journey.BeatMode?"Balo "+Inventory.W(game.run)+"×"+Inventory.H(game.run)+" ô, lớn thêm mỗi chương. Kéo vật vào lưới để kích hoạt · R / chuột phải: xoay.":"Kéo vật phẩm vào lưới để kích hoạt. R hoặc chuột phải khi kéo: xoay. Kéo ra kho để tháo.");
            var r=game.run;
            int W=Inventory.W(r),H=Inventory.H(r);
            K.Panel(IL,"panel_wood",GridX-40,GridY-40,W*Cell+80,H*Cell+80);
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)
            {
                bool locked=Inventory.Locked(r,x,y);
                var cell=K.Img(IL,Art.UI(locked?"inv_locked":"inv_cell"),GridX+x*Cell,GridY+y*Cell,Cell-4,Cell-4,null,false,1,true);
                int cx=x,cy=y;
                if(!locked&&!invView)K.Click(cell.gameObject,()=>InvClickCell(cx,cy));
                else Tip.Attach(cell.gameObject,"Ô khóa|Mở bằng dịch vụ Mở rộng lưới tại Thương nhân.");
            }
            invPreview=K.Node(IL,"preview",0,0,1920,1080);
            for(int i=0;i<r.gear.Count;i++)
            {
                var g=r.gear[i];if(g.x<0)continue;
                var z=Inventory.Size(data,g);
                float px=GridX+g.x*Cell,py=GridY+g.y*Cell;
                var it=data.Item(g.id);
                var rc=Art.RarityColor(it.rarity);
                K.Rect(IL,px+1,py+1,z.x*Cell-6,z.y*Cell-6,new Color(rc.r,rc.g,rc.b,.9f));
                var box=K.Panel(IL,"panel_paper",px+4,py+4,z.x*Cell-12,z.y*Cell-12);
                box.color=i==invSelected?new Color(Art.ThemeSon.r,Art.ThemeSon.g,Art.ThemeSon.b,.28f):Art.ThemePanel;
                box.raycastTarget=true;
                var icon=K.Img(box.transform,Art.ItemIcon(it),8,8,z.x*Cell-28,z.y*Cell-28,Art.ItemTint(it));
                icon.preserveAspect=true; // new hand-drawn icons are square-ish: never stretch them
                if(g.rotated&&z.x!=z.y)icon.rectTransform.localRotation=Quaternion.Euler(0,0,90);
                if(g.rotated&&z.x!=z.y){var rt=icon.rectTransform;rt.sizeDelta=new Vector2(z.y*Cell-28,z.x*Cell-28);}
                if(it.tag=="sword")K.Txt(box.transform,g.rotated?"◀ nối":"▲ nối",6,4,90,24,15,Art.Red,TextAnchor.MiddleLeft,Art.Heavy);
                bool boosted=Inventory.Boosted(data,r,g),inSet=it.sect!=""&&Inventory.SetActive(data,r,it.sect)&&r.gear.Any(o=>o!=g&&o.x>=0&&data.Item(o.id).sect==it.sect&&Inventory.Touch(data,g,o));
                if(boosted)K.Txt(box.transform,"✦",z.x*Cell-46,2,32,30,24,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
                if(inSet)K.Txt(box.transform,Loc.En?"SET":"BỘ",4,z.y*Cell-40,50,24,14,Art.Jade,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
                if(it.tag=="tassel"&&!Inventory.Linked(data,r,g.id))K.Txt(box.transform,"chưa nối",4,z.y*Cell-40,z.x*Cell-20,24,13,Art.Red,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
                if(!invView)SetupDrag(box.gameObject,i);
                Tip.Attach(box.gameObject,it.name+"|"+Art.ItemLine(it)+"\n"+it.description+(boosted?"\n<color=#C8963E>✦ Được ngọc cường hóa.</color>":"")+(inSet?"\n<color=#3E7A5E>Bộ "+Art.SectName(it.sect)+": "+Art.SetBonus(it.sect)+"</color>":""));
            }
            // link status
            float sy=GridY+H*Cell+50;
            var status=new List<string>();
            foreach(var t in r.gear.Where(o=>o.x>=0&&data.Item(o.id).tag=="tassel"))status.Add(data.Item(t.id).name+": "+(Inventory.Linked(data,r,t.id)?"<color=#8CC85A>đã nối</color>":"<color=#FF8070>chưa nối</color>"));
            foreach(var sect in new[]{"mai","tung","trieu"})if(Inventory.SetActive(data,r,sect))status.Add("<color=#8CC85A>Bộ "+Art.SectName(sect)+"</color>: "+Art.SetBonus(sect));
            int boostedCount=r.gear.Count(o=>Inventory.Boosted(data,r,o));
            if(boostedCount>0)status.Add("<color=#E8B860>✦ "+boostedCount+" vật được ngọc cường hóa</color>");
            if(Journey.BeatMode)
            {
                int empty=ItemsV3.EmptyCells(data,r);var nb=ItemsV3.Bag[Mathf.Min(4,r.chapter+1)];
                K.Txt(IL,"Ô trống: "+empty+" · Đang đặt "+r.gear.Count(o=>o.x>=0)+" món"+(r.bagLock>=0?" · <color=#C080FF>Hư Không Kiếm Hạp: balo không lớn thêm</color>":r.chapter<4?" · Chương sau: "+nb.x+"×"+nb.y:""),GridX-40,sy,800,30,18,Art.Paper,TextAnchor.UpperLeft,Art.Heavy,1.2f);
                var acc=new List<string>();
                if(r.v3knife>0)acc.Add("Huyết Tế Đao +"+r.v3knife+" sát thương");
                if(r.v3whet>0)acc.Add("Đá Mài +"+r.v3whet);
                if(r.v3tower>0)acc.Add("Kiếm Ngân Tháp +"+r.v3tower.ToString("0.00")+"×");
                if(r.v3streak>0)acc.Add("Liên Thắng Kỳ +"+Mathf.RoundToInt(r.v3streak*100)+"%");
                if(r.v3gourd>0)acc.Add("Thôn Thiên Hồ Lô +"+Mathf.RoundToInt(r.v3gourd*100)+"%");
                if(r.v3yin>0)acc.Add("Âm Dương Tiền +"+(r.v3yin*100).ToString("0.#")+"%");
                var knifeG=ItemsV3.Find(r,33);
                if(knifeG!=null){var kz=Inventory.Size(data,knifeG);Gear food=null;for(int b=0;b<kz.y&&food==null;b++)food=Inventory.At(data,r,knifeG.x+kz.x,knifeG.y+b);acc.Add(food!=null?"<color=#FF8070>Trận tới Huyết Tế Đao sẽ nuốt "+data.Item(food.id).name+"</color>":"Huyết Tế Đao: ô bên phải đang trống");}
                if(acc.Count>0)K.Txt(IL,"Tích lũy: "+string.Join(" · ",acc),GridX-40,sy+64,800,40,15,Art.Bright,TextAnchor.UpperLeft,Art.Heavy,1.2f);
                K.Txt(IL,"Kính Chiếu Hồn chép món ngay bên phải · Thủy Nguyệt Kính chép món ở ô góc trên trái · Chuỗi Hạt Gỗ mạnh theo số món kề bên.",GridX-40,sy+36,800,30,15,Art.Muted,TextAnchor.MiddleLeft,Art.Light);
            }
            else
            {
            K.Txt(IL,status.Count==0?"Chưa có liên kết nào.":string.Join("   ·   ",status),GridX-40,sy,800,56,18,Art.Paper,TextAnchor.UpperLeft,Art.Heavy,1.2f);
            K.Txt(IL,"Kiếm tuệ: ô ngay ngoài chuôi · Ngọc: cường hóa vật bên phải · Hai vật cùng môn phái chạm nhau: hiệu ứng bộ.",GridX-40,sy+60,800,30,16,Art.Muted,TextAnchor.MiddleLeft,Art.Light);
            }
            // stash list
            float lx=1000,ly=240;
            var stashPanel=K.Panel(IL,"panel_dark",lx,ly,860,640);
            stashPanel.raycastTarget=true;stashPanel.gameObject.name="stash";
            K.Title(IL,"Kho & trang bị",lx,ly+16,860,40,30,Art.Gold);
            var content=Scroll(IL,lx+24,ly+66,812,550,r.gear.Count*96);
            for(int i=0;i<r.gear.Count;i++)
            {
                var g=r.gear[i];var it=data.Item(g.id);int k=i;
                var row=K.Panel(content,"panel_paper",0,i*96,800,88);
                row.color=i==invSelected?new Color(Art.ThemeSon.r,Art.ThemeSon.g,Art.ThemeSon.b,.28f):g.x>=0?new Color(Art.Jade.r,Art.Jade.g,Art.Jade.b,.18f):Art.ThemePanel;
                row.raycastTarget=true;
                K.Rect(row.transform,0,0,8,88,Art.RarityColor(it.rarity));
                var ri=K.Img(row.transform,Art.ItemIcon(it),16,8,72,72,Art.ItemTint(it));ri.preserveAspect=true;
                K.Txt(row.transform,(g.x>=0?"◆ ":"")+it.name,96,6,300,38,22,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Title);
                K.Txt(row.transform,Art.ItemLine(it)+(g.x>=0?" · đang đặt":" · trong kho"),96,44,300,30,14,Art.Hex(0x6A5030),TextAnchor.MiddleLeft,Art.Heavy);
                K.Txt(row.transform,it.description,400,6,390,76,15,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Light);
                if(!invView)SetupDrag(row.gameObject,i);
            }
            if(invView){K.Button(IL,"Đóng · Esc",1660,900,200,60,Btn.Red,CloseOverlay,true,22);return;}
            // selection controls
            float bx=1000,by=900;
            if(invSelected>=0&&invSelected<r.gear.Count)
            {
                var g=r.gear[invSelected];
                K.Button(IL,invRotate?"Xoay: ngang":"Xoay: dọc",bx,by,200,60,Btn.Paper,()=>{invRotate=!invRotate;Dirty();},true,20);
                K.Button(IL,"Đưa về kho",bx+214,by,200,60,Btn.Dark,()=>{g.x=-1;g.y=-1;invSelected=-1;Dirty();},g.x>=0,20);
                var sit=data.Item(g.id);
                bool lastSword=sit.tag=="sword"&&r.gear.Count(o=>data.Item(o.id).tag=="sword")<=1;
                int price=sit.SellPrice;
                var sell=K.Button(IL,sit.Cursed?"Không bán được":"Bán · +"+price+" Bạc",bx+428,by,220,60,Btn.Red,()=>{r.gear.RemoveAt(invSelected);invSelected=-1;r.silver+=price;game.notice="Đã bán "+sit.name+" được "+price+" Bạc.";Sfx.Play("coin");Dirty();},!lastSword&&!sit.Cursed,20);
                if(lastSword)Tip.Attach(sell.gameObject,"Không thể bán|Đây là thanh kiếm cuối cùng của bạn.");
                else if(sit.Cursed)Tip.Attach(sell.gameObject,"Vật nguyền rủa|Chỉ trừ bỏ được tại Trạm nghỉ.");
            }
            else
            {
                bool any=r.gear.Any(o=>o.x<0);
                var auto=K.Button(IL,"Tự xếp vật trong kho",bx,by,420,60,Btn.Jade,()=>{int n=0;foreach(var o in r.gear.Where(q=>q.x<0).ToList())if(Inventory.AutoPlace(data,r,o))n++;game.notice=n>0?"Đã xếp "+n+" vật.":"Không còn chỗ trống phù hợp.";Sfx.Play("block",.6f);Dirty();},any,20);
                Tip.Attach(auto.gameObject,"Tự xếp|Kiếm tuệ ưu tiên ô nối chuôi, ngọc ưu tiên ô bên trái một vật. Kiếm thứ hai luôn nằm trong kho làm kiếm dự bị.");
            }
            K.Button(IL,"Trở về",1660,900,200,60,Btn.Red,()=>{invSelected=-1;game.screen=returnScreen;if(returnScreen=="map")game.Save();Dirty();},true,22);
            if(game.notice!="")K.Txt(IL,game.notice,GridX-40,1000,1600,40,19,Art.Bright,TextAnchor.MiddleLeft,Art.Light,1);
        }

        void InvClickCell(int x,int y)
        {
            var r=game.run;
            if(invSelected>=0)
            {
                TryPlace(invSelected,x,y,invRotate);
                return;
            }
            int found=r.gear.FindIndex(g=>{var z=Inventory.Size(data,g);return g.x>=0&&x>=g.x&&x<g.x+z.x&&y>=g.y&&y<g.y+z.y;});
            invSelected=found;if(found>=0)invRotate=r.gear[found].rotated;
            Dirty();
        }
        bool TryPlace(int index,int x,int y,bool rotated)
        {
            var r=game.run;var g=r.gear[index];
            if(!Inventory.Fits(data,r,g,x,y,rotated)){game.notice="Không vừa: trùng vật phẩm, ô khóa hoặc vượt lưới.";Sfx.Play("hurt",.4f);Dirty();return false;}
            if(data.Item(g.id).tag=="sword"&&r.gear.Any(o=>o!=g&&o.x>=0&&data.Item(o.id).tag=="sword")){game.notice="Chỉ trang bị một trường kiếm.";Dirty();return false;}
            g.x=x;g.y=y;g.rotated=rotated;invSelected=-1;game.notice="Đã bố trí "+data.Item(g.id).name+".";Sfx.Play("block",.6f);Dirty();return true;
        }

        void SetupDrag(GameObject go,int index)
        {
            var d=go.AddComponent<DragHandle>();
            d.onClick=()=>{invSelected=invSelected==index?-1:index;invRotate=game.run.gear[index].rotated;Dirty();};
            d.onBegin=()=>BeginInvDrag(index);
            d.onDrag=DragInv;
            d.onEnd=EndInvDrag;
            d.onRight=()=>{invRotate=!invRotate;UpdateGhost();};
        }
        void BeginInvDrag(int index)
        {
            invDragging=index;invRotate=game.run.gear[index].rotated;
            invGhost=K.Node(fxLayer,"ghost",0,0,Cell,Cell);
            var cg=invGhost.gameObject.AddComponent<CanvasGroup>();cg.blocksRaycasts=false;cg.alpha=.9f;
            UpdateGhost();Sfx.Play("card");
        }
        void UpdateGhost()
        {
            if(invGhost==null||invDragging<0)return;
            K.Clear(invGhost);
            var g=game.run.gear[invDragging];
            var size=Inventory.Size(data,new Gear(g.id){rotated=invRotate});
            invGhost.sizeDelta=new Vector2(size.x*Cell,size.y*Cell);
            var bg=K.Panel(invGhost,"panel_paper",0,0,size.x*Cell,size.y*Cell,new Color(1,1,1,.85f));
            var git=data.Item(g.id);
            var icon=K.Img(invGhost,Art.ItemIcon(git),10,10,size.x*Cell-20,size.y*Cell-20,Art.ItemTint(git));icon.preserveAspect=true;
            if(invRotate&&size.x!=size.y){icon.rectTransform.localRotation=Quaternion.Euler(0,0,90);icon.rectTransform.sizeDelta=new Vector2(size.y*Cell-20,size.x*Cell-20);}
        }
        Vector2 PointerStage()
        {
            Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,Input.mousePosition,null,out local);
            return new Vector2(local.x+960,540-local.y);
        }
        void DragInv()
        {
            if(invGhost==null)return;
            if(Input.GetKeyDown(KeyCode.R)){invRotate=!invRotate;UpdateGhost();}
            var p=PointerStage();var sz=invGhost.sizeDelta;
            K.Place(invGhost,p.x-sz.x/2,p.y-sz.y/2,sz.x,sz.y);
            // preview cells
            K.Clear(invPreview);
            int cx,cy;
            if(CellUnder(p,sz,out cx,out cy))
            {
                var g=game.run.gear[invDragging];
                bool ok=Inventory.Fits(data,game.run,g,cx,cy,invRotate);
                var size=Inventory.Size(data,new Gear(g.id){rotated=invRotate});
                for(int a=0;a<size.x;a++)for(int b=0;b<size.y;b++)
                    K.Rect(invPreview,GridX+(cx+a)*Cell,GridY+(cy+b)*Cell,Cell-4,Cell-4,ok?new Color(.4f,.9f,.4f,.35f):new Color(1,.2f,.2f,.35f));
            }
        }
        bool CellUnder(Vector2 p,Vector2 sz,out int cx,out int cy)
        {
            // top-left cell of the ghost
            float gx=p.x-sz.x/2+Cell/2,gy=p.y-sz.y/2+Cell/2;
            cx=Mathf.FloorToInt((gx-GridX)/Cell);cy=Mathf.FloorToInt((gy-GridY)/Cell);
            return cx>=0&&cy>=0&&cx<Inventory.W(game.run)&&cy<Inventory.H(game.run);
        }
        void EndInvDrag()
        {
            if(invGhost==null)return;
            var p=PointerStage();var sz=invGhost.sizeDelta;
            Destroy(invGhost.gameObject);invGhost=null;K.Clear(invPreview);
            int idx=invDragging;invDragging=-1;
            int cx,cy;
            if(CellUnder(p,sz,out cx,out cy)){TryPlace(idx,cx,cy,invRotate);return;}
            if(p.x>1000){var g=game.run.gear[idx];if(g.x>=0){g.x=-1;g.y=-1;game.notice="Đã đưa "+data.Item(g.id).name+" về kho.";Sfx.Play("card");}}
            Dirty();
        }
    }

    public class DragHandle:MonoBehaviour,IPointerClickHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public Action onClick,onBegin,onDrag,onEnd,onRight;
        bool dragging;
        public void OnPointerClick(PointerEventData e)
        {
            if(dragging)return;
            if(e.button==PointerEventData.InputButton.Left&&onClick!=null)onClick();
            if(e.button==PointerEventData.InputButton.Right&&onRight!=null)onRight();
        }
        public void OnBeginDrag(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left)return;dragging=true;if(onBegin!=null)onBegin();}
        public void OnDrag(PointerEventData e){if(dragging&&onDrag!=null)onDrag();}
        public void OnEndDrag(PointerEventData e){if(!dragging)return;dragging=false;if(onEnd!=null)onEnd();}
        void Update(){if(dragging&&Input.GetMouseButtonDown(1)&&onRight!=null)onRight();}
    }
}
