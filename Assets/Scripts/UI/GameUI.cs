using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace HoaSon.UI
{
    /// <summary>
    /// GỐC CỦA TOÀN BỘ GIAO DIỆN (uGUI vẽ bằng code, không có prefab). Luật chơi nằm ở <c>Journey</c>/<c>BeatEngine</c>; lớp này chỉ
    /// HIỂN THỊ trạng thái <c>game.screen</c> và chuyển thao tác chuột/phím thành lời gọi vào luật chơi.
    /// Cách hoạt động: mỗi khi trạng thái đổi, đánh dấu "bẩn" bằng <see cref="Dirty"/>; vòng <see cref="Update"/> thấy cờ bẩn thì
    /// XOÁ màn cũ và DỰNG LẠI màn hiện tại từ đầu (<see cref="Rebuild"/>) — đơn giản, ít lỗi hơn việc sửa từng phần tử.
    /// Lớp được chia thành nhiều file (partial): GameUI (khung), Screens (menu/cửa hàng/nghỉ...), MapScreen, BeatScreen, CombatScreen,
    /// InventoryScreen, Overlays (bảng phủ).
    /// </summary>
    public partial class GameUI:MonoBehaviour
    {
        public Journey game;
        public GameData data;
        RectTransform stage,bgLayer,screenLayer,topLayer,overlayLayer,fxLayer,tipLayer;
        Image bgImage,bgShade;
        string shown="",overlay="";
        bool dirty=true,screenLocked;
        int target;
        string returnScreen="map";
        bool qa;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot()
        {
            if(FindObjectOfType<GameUI>()==null)new GameObject("Hoa Sơn Kiếm Lộ").AddComponent<GameUI>();
        }
        /// <summary>Khởi động game: nạp dữ liệu, tạo camera nếu thiếu, tạo bộ nhớ lượt chơi (Journey), bật âm thanh và dựng khung giao diện. Chế độ QA (-qaCapture) tự chụp ảnh các màn rồi thoát.</summary>
        void Awake()
        {
            Application.targetFrameRate=60;
            if(Camera.main==null)
            {
                var cam=new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag="MainCamera";
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Art.Ink;
                cam.gameObject.AddComponent<AudioListener>();
            }
            data=GameData.Load();
            qa=Environment.GetCommandLineArgs().Contains("-qaCapture");
            game=new Journey(data,qa?System.IO.Path.Combine(Application.temporaryCachePath,"StsQA"):null);
            Sfx.Init(gameObject);
            if(!qa)Music.Init(gameObject);   // chế độ QA tự chụp ảnh thì để im lặng
            BuildCanvas();
            if(qa)StartCoroutine(Capture());
        }

        /// <summary>
        /// Dựng khung Canvas một lần: bộ nhận sự kiện chuột, Canvas tự co giãn theo cỡ cửa sổ (chuẩn 1920×1080), nền toàn màn hình
        /// và 6 LỚP xếp chồng từ dưới lên: nền · màn chính · thanh trên · bảng phủ · hiệu ứng · chú giải. Màn nào cũng chỉ vẽ vào lớp của mình.
        /// </summary>
        void BuildCanvas()
        {
            if(FindObjectOfType<EventSystem>()==null)
            {
                var es=new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            var canvasObject=new GameObject("Canvas",typeof(RectTransform));
            var canvas=canvasObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=10;
            var scaler=canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Shrink;
            canvasObject.AddComponent<GraphicRaycaster>();
            var canvasRoot=(RectTransform)canvasObject.transform;

            // Nền phủ kín mọi tỉ lệ màn hình; "sân khấu" (stage) luôn 1920×1080 và nằm giữa.
            var backgroundFill=K.Fill(K.Node(canvasRoot,"bg-full"));
            bgImage=backgroundFill.gameObject.AddComponent<Image>();
            backgroundFill.gameObject.AddComponent<BgDrift>();
            bgImage.preserveAspect=false;
            bgImage.raycastTarget=false;
            bgImage.color=Art.Ink;
            stage=K.Node(canvasRoot,"stage");
            stage.anchorMin=stage.anchorMax=new Vector2(.5f,.5f);
            stage.pivot=new Vector2(.5f,.5f);
            stage.sizeDelta=new Vector2(1920,1080);
            stage.anchoredPosition=Vector2.zero;

            bgLayer=Layer("bg");
            bgShade=K.Rect(bgLayer,0,0,1920,1080,new Color(0,0,0,0));
            screenLayer=Layer("screen");
            topLayer=Layer("top");
            overlayLayer=Layer("overlay");
            fxLayer=Layer("fx");
            tipLayer=Layer("tip");
            Tip.Init(tipLayer);
        }
        RectTransform Layer(string name){var rt=K.Node(stage,name,0,0,1920,1080);return rt;}

        /// <summary>Báo "màn hình đã cũ, cần dựng lại". Gọi sau mọi thao tác làm đổi trạng thái (mua đồ, chọn thưởng...). Dựng lại diễn ra ở khung hình kế tiếp.</summary>
        public void Dirty(){dirty=true;}

        /// <summary>
        /// Chạy mỗi khung hình (60 lần/giây): (1) màn trong trạng thái game đổi thì tự đánh dấu bẩn, (2) bẩn thì dựng lại màn,
        /// (3) chỉnh tốc độ hoạt ảnh (chỉ trong trận mới theo Cài đặt), (4) đọc phím tắt, (5) cập nhật hoạt ảnh trận đấu đang chạy.
        /// </summary>
        void Update()
        {
            if(game.screen!=shown&&!screenLocked)dirty=true;
            if(dirty&&!screenLocked){dirty=false;Rebuild();}
            Tw.Speed=game.screen=="combat"?Settings.AnimSpeed:1f;
            HandleKeys();
            if(game.screen=="combat"&&shown=="combat")CombatTick();
        }

        /// <summary>
        /// DỰNG LẠI MÀN HIỆN TẠI: ẩn chú giải, xoá sạch lớp màn và lớp thanh trên, đặt nền theo chương, rồi gọi hàm Build… ứng với
        /// <c>game.screen</c> ("map" → BuildMap, "shop" → BuildShop...). Hầu hết màn có thêm thanh trên (<see cref="BuildTop"/>).
        /// Nếu đang mở bảng phủ (bộ bài, cài đặt...) thì vẽ chồng lên cuối cùng.
        /// </summary>
        void Rebuild()
        {
            HidePeek();
            Tip.Hide();
            K.Clear(screenLayer);
            K.Clear(topLayer);
            shown=game.screen;
            combatBuilt=false;
            Music.Play(Music.TrackFor(game.screen));   // trận đánh: nhạc chiến; còn lại: nhạc nền chung (cùng bài thì không làm gì)
            SetBackground();
            switch(game.screen)
            {
                case "menu":         BuildMenu();break;
                case "map":          BuildTop();BuildMap();break;
                case "combat":       BuildTop();BuildCombat();break;
                case "reward":       BuildTop();BuildReward();break;
                case "inventory":    BuildTop();BuildInventory();break;
                case "deck":         BuildTop();BuildDeck();break;
                case "shop":         BuildTop();BuildShop();break;
                case "rest":         BuildTop();BuildRest();break;
                case "mentor":       BuildTop();BuildMentor();break;
                case "event":        BuildTop();BuildEvent();break;
                case "end":          BuildEnd();break;
                case "tutorial_end": BuildTutorialEnd();break;
                default:             BuildTop();BuildMap();break;
            }
            if(overlay!="")BuildOverlay();
        }

        /// <summary>Chọn ảnh nền theo màn và chương (menu có nền riêng; mỗi chương một nền; trạm nghỉ có cảnh riêng) và độ tối của lớp phủ (trận đấu sáng hơn để nhìn rõ).</summary>
        void SetBackground()
        {
            string bg=game.screen=="menu"||game.run==null?"bg_menu":"bg_ch"+(game.run.chapter+1);
            if(game.screen=="rest")bg=Art.Has("Bg/scene_rest")?"scene_rest":bg;
            var sprite=Art.Get("Bg/"+bg);
            if(sprite==null)sprite=Art.Get("Bg/bg_ch"+((game.run!=null?game.run.chapter:0)%2+1));
            if(sprite==null)sprite=Art.Get("Bg/bg_ch1");
            bgImage.sprite=sprite;
            bgImage.color=sprite!=null?Color.white:Art.Ink;
            float shade=game.screen=="combat"?.2f:game.screen=="menu"?.15f:.5f;
            bgShade.color=new Color(.05f,.04f,.03f,shade);
        }

        // ------------------------------------------------------------- top bar
        void BuildTop()
        {
            if(game.run==null)return;
            var r=game.run;
            K.Img(topLayer,Art.UI("top_bar",110),0,0,1920,84,null,true,120f/84f); // 04/11: thanh gỗ hoa mai, cắt 9 mảnh để hai đầu hoa không bị kéo giãn
            bool inCombat=game.screen=="combat"&&game.battle!=null;
            if(!inCombat)
            {
                var heart=K.Img(topLayer,Art.UI("ic_heart"),24,14,52,52);
                Tip.Attach(heart.gameObject,"Sinh lực|Hồi tại Trạm nghỉ, sự kiện và Kim Sang Dược trên bản đồ.");
                K.Txt(topLayer,r.hp+"/"+r.maxHp,80,14,120,52,28,Art.Hex(0xF0A49A),TextAnchor.MiddleLeft,Art.Heavy,1.5f);
            }
            float ox=inCombat?-486:-306; // HP is shown under the hero in combat
            var coin=K.Img(topLayer,Art.UI("ic_coin"),510+ox,16,48,48);
            Tip.Attach(coin.gameObject,"Bạc|Mua thẻ, trang bị, kiếm pháp (Thương nhân, Người hướng dẫn) hoặc đặt cược vòng quay kiếm pháp.");
            K.Txt(topLayer,r.silver.ToString(),562+ox,14,90,52,28,Art.Bright,TextAnchor.MiddleLeft,Art.Heavy,1.5f);
            string[] pn={"Kim Sang Dược","Hồi Khí Đan","Thanh Tâm Hoàn","Giải Độc Đan"};
            string[] pd=Journey.BeatMode?new[]{"Trong trận: xóa Xuất Huyết, +8 Sinh lực. Trên bản đồ: hồi 20 Sinh lực.","+2 Nội Lực trong lượt này.","+8 Hộ Thể trong lượt này.","Xóa toàn bộ Độc."}:new[]{"Trong trận: xóa 2 Xuất Huyết. Trên bản đồ: hồi 20 Sinh lực.","+2 Nội Lực, +1 Khí Nghịch.","-2 Khí Nghịch (Ngọc Bội nối Dược Nang: -3). Nếu Khí Nghịch đang 0: +1 Kiếm Ý.","-3 Độc, giảm 20% độc cuối chu kỳ."};
            for(int i=0;i<4;i++)
            {
                int k=i;
                float x=660+ox+i*62;
                var slot=K.Img(topLayer,Art.UI("seal_dark"),x,14,54,54);
                if(r.potions[i]>0)
                {
                    K.Img(slot.transform,Art.UI("potion_"+i),8,6,38,40);
                    K.Txt(slot.transform,r.potions[i].ToString(),30,30,28,26,20,Color.white,TextAnchor.MiddleCenter,Art.Heavy,1.5f);
                }
                else slot.color=new Color(1,1,1,.45f);
                Tip.Attach(slot.gameObject,pn[i]+" ("+r.potions[i]+")|"+pd[i]+(game.screen=="combat"?"\nPhím "+(i+1)+(game.beat!=null?" · không tốn Nhịp.":" · tốn 1 Nhịp."):"")+"\nTúi thuốc: "+Inventory.PotionCount(r)+"/"+Inventory.PotionCap(data,r)+" (Dược Nang +2).");
                K.Click(slot.gameObject,()=>UsePotionFromBar(k));
            }
            string where="Chương "+(r.chapter+1)+" · "+data.chapters[r.chapter].name+"  ·  Tầng "+Mathf.Min(game.Rows,r.row+1)+"/"+game.Rows+(r.ascension>0?"  ·  Kiếm Cảnh "+r.ascension:"");
            var whereTxt=K.Title(topLayer,where,inCombat?560:740,10,inCombat?1060:880,60,inCombat?22:28,inCombat?Art.Muted:Art.Gold);whereTxt.resizeTextForBestFit=true;whereTxt.resizeTextMaxSize=inCombat?22:28;whereTxt.resizeTextMinSize=16;
            // right side: only what you need while playing — the rest lives in Cài đặt
            float bx=1920-24-4*64;
            K.IconButton(topLayer,Art.UI("ic_bag"),bx,12,58,OpenBag,"Hành Trang|"+(inCombat?"Xem balo (chỉ xem trong trận).":"Sắp xếp vật phẩm trong balo."));
            var deck=K.IconButton(topLayer,Art.UI("ic_deck"),bx+64,12,58,()=>OpenOverlay("deck"),"Bộ bài|Xem toàn bộ "+r.deck.Count+" thẻ.");
            K.Txt(deck.transform,r.deck.Count.ToString(),30,32,30,26,18,Color.white,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
            K.IconButton(topLayer,Art.UI("ic_book"),bx+128,12,58,()=>OpenOverlay("book"),"Kiếm Phổ (Tab)|Tra công thức ghép chiêu.");
            K.IconButton(topLayer,Art.UI("ic_gear"),bx+192,12,58,()=>OpenOverlay("settings"),"Cài đặt (Esc)|Âm thanh, hiển thị, tốc độ trận, hướng dẫn, về màn hình chính.");
        }
        void OpenBag()
        {
            if(game.run==null)return;
            if(game.screen=="combat"){OpenOverlay("bag");return;}
            if(game.screen=="inventory")return;
            returnScreen=game.screen;game.screen="inventory";Dirty();
        }
        void UsePotionFromBar(int i)
        {
            if(game.screen=="combat"){if(game.beat!=null)UsePotion5(i);else UsePotion(i);return;}
            if(i==0&&game.run.potions[0]>0&&game.run.hp<game.run.maxHp&&game.screen=="map")
            {
                game.run.potions[0]--;game.run.hp=Math.Min(game.run.maxHp,game.run.hp+20);game.Save();
                Sfx.Play("coin");FloatText(new Vector2(380,120),"+20",Art.Green,40);Dirty();
            }
        }

        // ------------------------------------------------------------- keys
        void HandleKeys()
        {
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if((overlay=="evwheel"||overlay=="wheel")&&wheelSpinning)return;   // let the wheel finish
                if(overlay=="evwheel"&&evResult!=""){evResult="";evWheel=-1;screenLocked=false;CloseOverlay();Dirty();return;}
                if(overlay!=""){CloseOverlay();return;}
                if(game.screen!="combat"){OpenOverlay("settings");return;}   // Esc = settings / pause menu
                if(game.screen=="combat"&&game.beat!=null){if(discardMode)discardMode=false;else game.beat.Clear();Sfx.Play("card");RefreshCombat();return;}
                if(game.screen=="combat"&&game.battle!=null){game.battle.Cancel();Sfx.Play("card");RefreshCombat();return;}
            }
            if(Input.GetKeyDown(KeyCode.Tab)&&game.run!=null&&game.screen!="menu"){if(overlay=="book")CloseOverlay();else OpenOverlay("book");return;}
            if(overlay!="")return;
            if(game.screen=="combat"&&game.beat!=null&&!animating)
            {
                var bb=game.beat;
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){Execute5();return;}
                if(Input.GetKeyDown(KeyCode.Backspace)){int last=bb.plan.FindLastIndex(p=>p.card!=null);if(last>=0&&bb.RemoveAt(last)){Sfx.Play("card");RefreshCombat();}return;}
                if(Input.GetKeyDown(KeyCode.D)){discardMode=!discardMode;Sfx.Play("card");RefreshCombat();return;}
                if(Input.GetKeyDown(KeyCode.C)){PeekDetails=!PeekDetails;HidePeek();RefreshCombat();return;}
                for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i)){UsePotion5(i);return;}
                if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow))CycleTarget(Input.GetKeyDown(KeyCode.RightArrow)?1:-1);
                return;
            }
            if(game.screen=="combat"&&game.battle!=null&&!animating)
            {
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){Execute();return;}
                if(Input.GetKeyDown(KeyCode.Backspace)){if(game.battle.Undo()){Sfx.Play("card");RefreshCombat();}return;}
                if(Input.GetKeyDown(KeyCode.W)){Wait();return;}
                if(Input.GetKeyDown(KeyCode.Q)){Swap();return;}
                if(Input.GetKeyDown(KeyCode.C)){PeekDetails=!PeekDetails;HidePeek();RefreshCombat();return;}
                for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i)){UsePotion(i);return;}
                if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow))CycleTarget(Input.GetKeyDown(KeyCode.RightArrow)?1:-1);
            }
        }

        // ------------------------------------------------------------- overlays
        void OpenOverlay(string name){overlay=name;overlayScroll=Vector2.zero;BuildOverlay();Sfx.Play("page");}
        void CloseOverlay(){overlay="";HidePeek();K.Clear(overlayLayer);Tip.Hide();}
        Vector2 overlayScroll;

        // ------------------------------------------------------------- shared visuals
        public void FloatText(Vector2 topLeft,string text,Color color,int size=54,float rise=90)
        {
            var t=K.Txt(fxLayer,text,topLeft.x-150,topLeft.y-40,300,90,size,color,TextAnchor.MiddleCenter,Art.Title,3f,true);
            var rt=t.rectTransform;var g=t.gameObject.AddComponent<CanvasGroup>();
            Vector2 start=rt.anchoredPosition;
            Tw.Scale(rt,.4f,1.15f,.25f);
            Tw.Run(1.1f,k=>{if(rt){rt.anchoredPosition=start+new Vector2(0,rise*Tw.OutCubic(k));g.alpha=k<.6f?1:1-(k-.6f)/.4f;}},()=>{if(rt)Destroy(rt.gameObject);});
        }
        void Flash(Color c,float dur=.35f)
        {
            if(!Settings.Flash)return;
            var img=K.Rect(fxLayer,0,0,1920,1080,c);
            var g=img.gameObject.AddComponent<CanvasGroup>();
            Tw.Fade(g,1,0,dur,0,()=>{if(img)Destroy(img.gameObject);});
        }
        void Banner(string text,Color color,float hold=1.0f)
        {
            var root=K.Node(fxLayer,"banner",0,400,1920,200);
            K.Rect(root,0,40,1920,120,new Color(0,0,0,.55f));
            K.Title(root,text,0,30,1920,140,86,color);
            var g=root.gameObject.AddComponent<CanvasGroup>();
            Tw.Fade(g,0,1,.2f);
            Tw.Scale(root,1.3f,1f,.35f);
            Tw.Fade(g,1,0,.35f,hold,()=>{if(root)Destroy(root.gameObject);});
        }

        // Card face (khung ChatGPT 04/11: tranh 66-252, dải loại 254-282, chữ 290-390): frame by group, art window, cost orb, title ribbon, type ribbon, description.
        public RectTransform CardView(Transform parent,Card card,float x,float y,float w,float h,bool glow=false,bool dim=false,Color? aura=null,string badge=null,bool compact=false)
        {
            var d=data.Card(card.id);
            var root=K.Node(parent,"card:"+card.id,x,y,w,h);
            float s=w/300f;
            if(aura.HasValue){var au=K.Img(root,Art.UI("card_glow"),-40*s,-40*s,w+80*s,h+80*s,aura.Value);au.gameObject.AddComponent<AuraPulse>().baseColor=aura.Value;}
            else if(glow){var gl=K.Img(root,Art.UI("card_glow"),-34*s,-34*s,w+68*s,h+68*s,new Color(1f,.85f,.3f,1));gl.gameObject.AddComponent<Throb>();}
            var shadow=K.Img(root,Art.UI("card_glow"),-10*s,6*s,w+20*s,h+20*s,new Color(0,0,0,.45f));
            var artSpr=Art.Get("Cards/card_"+card.id);
            var win=K.Img(root,artSpr,24*s,66*s,252*s,186*s,artSpr!=null?Color.white:Art.GroupColor(d.group)*1.25f);
            if(artSpr==null)
            {
                string glyph=d.group=="Bộ"?"st_dodge":d.group=="Thủ"?"st_block":d.group=="Khí"?"st_buff":"intent_attack";
                K.Img(win.transform,Art.UI(glyph),(252*s-110*s)/2,(186*s-110*s)/2,110*s,110*s,new Color(1,1,1,.9f));
            }
            var frame=K.Img(root,Art.UI("card_frame_"+Art.GroupKey(d.group)),0,0,w,h);
            K.Txt(root,d.name+(card.upgraded?"+":""),40*s,22*s,220*s,40*s,Mathf.RoundToInt(27*s),card.upgraded?Art.Green:Art.Paper,TextAnchor.MiddleCenter,Art.Title,s>.6f?1.4f:1f);
            K.Txt(root,d.group.ToUpper()+" · "+(d.keyword!=""?d.keyword.ToUpper():d.stance.ToUpper()+" THẾ"),46*s,254*s,208*s,28*s,Mathf.RoundToInt(15*s),Art.Paper,TextAnchor.MiddleCenter,Art.Heavy);
            int bodyMax=Mathf.RoundToInt((compact?23:19)*s);
            var body=K.Txt(root,compact?CardTextShort(card):CardText(card),34*s,290*s,232*s,100*s,bodyMax,Art.Ink,TextAnchor.MiddleCenter,Art.Body);
            body.resizeTextForBestFit=true;body.resizeTextMaxSize=bodyMax;body.resizeTextMinSize=Mathf.Max(6,Mathf.RoundToInt(10*s));
            if(d.rarity=="rare")K.Img(root,Art.UI("dot"),w/2-7*s,238*s,14*s,14*s,Art.Hex(0x4F8FD0));
            // 09/11: lá vàng (nhóm Khí) không ghi số — luôn 1 Nhịp, tốn 1 Nội Lực (xem hướng dẫn); lá khác giữ vòng số Nhịp như cũ
            if(!(Journey.BeatMode&&BeatEngine.GoldCard(card.id)))
            {
                var orb=K.Img(root,Art.UI("orb_beat"),-8*s,-8*s,62*s,62*s);
                string beatsTxt=Journey.BeatMode?ShownBeats(card).ToString():card.id=="tamnhan"?"0":"1";
                K.Txt(orb.transform,beatsTxt,0,0,62*s,62*s,Mathf.RoundToInt(30*s),Art.Ink,TextAnchor.MiddleCenter,Art.Title);
            }
            if(!string.IsNullOrEmpty(badge)&&aura.HasValue)
            {
                var tag=K.Img(root,Art.UI("btn_dark",30),w/2-78*s,-30*s,156*s,40*s,null,true,3f);
                K.Rect(tag.transform,6*s,6*s,144*s,28*s,new Color(aura.Value.r,aura.Value.g,aura.Value.b,.9f));
                K.Txt(tag.transform,badge,0,0,156*s,40*s,Mathf.RoundToInt(19*s),Art.Ink,TextAnchor.MiddleCenter,Art.Heavy);
            }
            if(dim){var cg=root.gameObject.AddComponent<CanvasGroup>();cg.alpha=.55f;}
            return root;
        }
        // Combo distance colours: warm = close to a finished move, cool = further away.
        public static readonly Color[] ComboAura={Art.Hex(0xFFC93C),Art.Hex(0x5FD38A),Art.Hex(0x4FB3FF),Art.Hex(0xA98BFF)};
        public static readonly string[] ComboBadge={"THÀNH CHIÊU","+1 LÁ NỮA","+2 LÁ NỮA","+3 LÁ NỮA"};
        // ------------------------------------------------------------- card peek: large readable copy + details on hover
        RectTransform peekRoot;
        public static bool PeekDetails
        {
            get{try{return PlayerPrefs.GetInt("peekDetails",1)==1;}catch{return true;}}
            set{try{PlayerPrefs.SetInt("peekDetails",value?1:0);PlayerPrefs.Save();}catch{}}
        }
        public void AttachPeek(GameObject hitObject,RectTransform source,Card card,bool upgradePreview=false)
        {
            var h=hitObject.GetComponent<Hover>()??hitObject.AddComponent<Hover>();
            var oldEnter=h.enter;var oldExit=h.exit;
            h.enter=()=>{if(oldEnter!=null)oldEnter();ShowPeek(source,card,upgradePreview);};
            h.exit=()=>{if(oldExit!=null)oldExit();HidePeek();};
        }
        public void HidePeek(){if(peekRoot)Destroy(peekRoot.gameObject);peekRoot=null;}
        void ShowPeek(RectTransform source,Card card,bool upgradePreview)
        {
            HidePeek();
            if(source==null||!PeekDetails)return;
            Tip.Hide();
            var d=data.Card(card.id);
            // source rect in stage (top-left) coordinates
            var corners=new Vector3[4];source.GetWorldCorners(corners);
            Vector2 a=stage.InverseTransformPoint(corners[1]),b=stage.InverseTransformPoint(corners[3]);
            float sx=a.x+960,sy=540-a.y,sw=b.x-a.x,sh=a.y-b.y;
            const float cw=360,ch=504,pw=430,gap=18;
            float total=cw+gap+pw;
            float px=sx+sw/2-cw/2;
            float py=sy+sh/2-ch/2;
            // keep the peek away from the hovered card: above it when there is room, otherwise beside it
            if(sy-ch-80>=90)py=sy-ch-80;
            else px=sx+sw+16+total<=1900?sx+sw+16:sx-16-total;
            px=Mathf.Clamp(px,16,1904-total);py=Mathf.Clamp(py,90,1064-ch);
            peekRoot=K.Node(tipLayer,"peek",0,0,1920,1080);
            var cg=peekRoot.gameObject.AddComponent<CanvasGroup>();cg.blocksRaycasts=false;cg.interactable=false;
            peekRoot.SetAsFirstSibling();
            var big=CardView(peekRoot,card,px,py,cw,ch,false,false);
            // detail panel
            float dx=px+cw+gap,dy=py;
            K.Panel(peekRoot,"panel_paper",dx,dy,pw,ch);
            K.Title(peekRoot,d.name+(card.upgraded?"+":""),dx+20,dy+14,pw-40,44,32,Art.Red,TextAnchor.MiddleLeft);
            string rar=d.rarity=="rare"?"<color=#4F8FD0>Hiếm</color>":d.rarity=="starter"?"Khởi đầu":"Thường";
            K.Txt(peekRoot,d.group+" · "+d.keyword+" · "+rar+(Journey.BeatMode?"":" · "+d.stance+" Thế")+" · "+(Journey.BeatMode?ShownBeats(card).ToString():card.id=="tamnhan"?"0":"1")+" Nhịp"+(Journey.BeatMode?QiNote(card):""),dx+20,dy+58,pw-40,26,16,Art.Hex(0x6A5030),TextAnchor.MiddleLeft,Art.Heavy);
            var lines=new List<string>();
            if(Journey.BeatMode)
            {
                lines.Add("<b>Khung 5 Nhịp</b>\n"+BeatEngine.Text(card.id,card.upgraded));
                if(!card.upgraded)lines.Add("<b>Khi nâng cấp</b>\n"+BeatEngine.Text(card.id,true));
            }
            else
            {
                lines.Add("<b>Tán Thức</b> (đánh riêng)\n"+(card.upgraded&&d.textUp!=""?d.textUp:d.text));
                if(!card.upgraded&&d.textUp!="")lines.Add("<b>Khi nâng cấp</b>\n"+d.textUp);
            }
            if(d.imprint!=""&&!Journey.BeatMode)lines.Add( // C2 (09/11): "Ấn" chỉ có ở hệ cũ; BeatEngine không đọc imprint
                "<b>Ấn</b> (khi nằm trong kiếm pháp)\n<color=#7A4A10>"+d.imprint+"</color>");
            var learned=game.run!=null?game.run.learned:new List<string>();
            var moves=data.moves.Where(m=>m.slots.Any(sl=>sl.Split('|').Contains(card.id))).ToList();
            if(moves.Count>0)
                lines.Add("<b>Có trong kiếm pháp</b>\n"+string.Join("\n",moves.Take(5).Select(m=>((m.ultimate?game.run!=null&&game.run.ultimate==m.id:learned.Contains(m.id))?"<color=#3E7A5E>✓ ":"<color=#8A7A5A>· ")+m.name+"</color>")));
            else lines.Add("<b>Có trong kiếm pháp</b>\nChưa có kiếm pháp nào dùng lá này.");
            if(game.screen=="combat"&&game.beat!=null&&game.beat.s.hand.Contains(card)&&game.beat.StepsAfter(card)>=0)
                lines.Add("<color=#3E7A5E><b>Nối được kiếm pháp nếu đặt tiếp theo.</b></color>");
            else if(game.screen=="combat"&&game.beat==null&&game.battle!=null&&game.battle.s.hand.Contains(card)&&game.battle.CanContinue(card))
                lines.Add(game.battle.s.chain.Count==0?"<color=#3E7A5E><b>Mở đầu được một kiếm pháp đã học.</b></color>":"<color=#3E7A5E><b>Nối được chuỗi đang ghép.</b></color>");
            var body=K.Txt(peekRoot,string.Join("\n\n",lines),dx+20,dy+94,pw-40,ch-110,19,Art.TextOnDark,TextAnchor.UpperLeft,Art.Light);
            body.resizeTextForBestFit=true;body.resizeTextMaxSize=19;body.resizeTextMinSize=12;
        }

        public string CardText(Card card)
        {
            var d=data.Card(card.id);
            if(Journey.BeatMode)return BeatText(card);
            string t=card.upgraded&&d.textUp!=""?d.textUp:d.text;
            if(string.IsNullOrEmpty(t))t=d.description;
            return t+(d.imprint!=""?"\n<color=#7A4A10>Ấn: "+d.imprint+"</color>":"");
        }
        // Hand version: effect only; the imprint line moves to the hover peek / tooltip.
        public string CardTextShort(Card card)
        {
            var d=data.Card(card.id);
            if(Journey.BeatMode)return BeatText(card);
            string t=card.upgraded&&d.textUp!=""?d.textUp:d.text;
            return string.IsNullOrEmpty(t)?d.description:t;
        }
        // beats as they will really be placed (items such as Thời Sa Lậu change them)
        static string QiNote(Card c){var t=BeatEngine.Stat(c.id,c.upgraded);return t.cost>0?" · tốn "+t.cost+" Nội Lực":t.kind=="qi"&&t.qi>0?" · +"+t.qi+" Nội Lực":"";}
        int ShownBeats(Card c)
        {
            if(game.beat!=null)return game.beat.Beats(c);
            int b=BeatEngine.Stat(c.id,c.upgraded).beats;
            if(b>=2&&game.run!=null&&ItemsV3.Count(ItemsV3.Active(data,game.run),39)>0)b=Math.Max(1,b-1);
            return b;
        }
        string BeatText(Card c)
        {
            string t=BeatEngine.Text(c.id,c.upgraded);int b0=BeatEngine.Stat(c.id,c.upgraded).beats,b=ShownBeats(c);
            if(b!=b0){t=System.Text.RegularExpressions.Regex.Replace(t,"^\\d+ Nhịp[^.]*\\. ","");t=(b>1?b+" Nhịp. ":"")+t+" <color=#7A4A10>(Thời Sa Lậu: "+b0+"→"+b+" Nhịp)</color>";}
            return t;
        }
        public static string StripColor(string t){return System.Text.RegularExpressions.Regex.Replace(t??"","<[^>]+>","");}
        public string MoveText(MoveDef m)
        {
            var parts=new List<string>();
            if(Journey.BeatMode)
            {
                if(m.damage>0)parts.Add("+"+Mathf.RoundToInt(m.damage*BeatEngine.MoveK)+" sát thương"+(m.hits>1?" ("+m.hits+" đòn)":""));
                if(m.block>0)parts.Add("+"+m.block+" Hộ Thể");
                if(m.breakPower>0)parts.Add(m.breakPower+" Phá Thế");
                parts.Add("các lá trong chiêu +"+Mathf.RoundToInt(BeatEngine.ChainK*m.slots.Length*100)+"%");
                string fx=BeatEngine.MoveEffect(m);if(fx!="")parts.Add(fx);
                if(m.cost>0)parts.Add("tốn "+m.cost+" Nội Lực");
                return string.Join(" · ",parts);
            }
            if(m.damage>0)parts.Add(m.damage+" sát thương"+(m.hits>1?" ("+m.hits+" đòn)":""));
            if(m.block>0)parts.Add(m.block+" Đỡ");
            if(m.breakPower>0)parts.Add(m.breakPower+" Phá Thế");
            return string.Join(" · ",parts);
        }
        string SlotNames(MoveDef m){return string.Join(" → ",m.slots.Select(a=>string.Join("/",a.Split('|').Select(id=>data.Card(id).name))));}
    }
}
