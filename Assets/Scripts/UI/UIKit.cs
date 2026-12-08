using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace HoaSon.UI
{
    public enum Btn { Red, Jade, Paper, Dark, Gold }

    // Small builder library: every element is placed in a 1920x1080 top-left coordinate space.
    public static class K
    {
        public static RectTransform Node(Transform parent,string name)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.layer=5;
            var rt=(RectTransform)go.transform;
            rt.SetParent(parent,false);
            return rt;
        }
        public static RectTransform Place(RectTransform rt,float x,float y,float w,float h)
        {
            rt.anchorMin=rt.anchorMax=new Vector2(0,1);
            rt.pivot=new Vector2(.5f,.5f);
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x+w/2,-(y+h/2));
            return rt;
        }
        public static RectTransform Node(Transform parent,string name,float x,float y,float w,float h){return Place(Node(parent,name),x,y,w,h);}
        public static RectTransform Fill(RectTransform rt,float inset=0)
        {
            rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.pivot=new Vector2(.5f,.5f);
            rt.offsetMin=new Vector2(inset,inset);rt.offsetMax=new Vector2(-inset,-inset);
            return rt;
        }

        public static Image Img(Transform parent,Sprite sprite,float x,float y,float w,float h,Color? color=null,bool sliced=false,float ppu=1,bool raycast=false)
        {
            var rt=Node(parent,sprite!=null?sprite.name:"img",x,y,w,h);
            var img=rt.gameObject.AddComponent<Image>();
            img.sprite=sprite;
            img.color=color??Color.white;
            img.raycastTarget=raycast;
            if(sliced&&sprite!=null){img.type=Image.Type.Sliced;img.pixelsPerUnitMultiplier=ppu;}
            if(sprite==null&&color==null)img.color=new Color(0,0,0,0);
            return img;
        }
        // Keeps aspect, anchored to bottom-centre of the box (for characters).
        public static Image Fit(Transform parent,Sprite sprite,float x,float y,float w,float h,bool bottom=true)
        {
            if(sprite==null)return Img(parent,null,x,y,w,h,new Color(0,0,0,0));
            float aspect=sprite.rect.width/sprite.rect.height;
            float fw=Mathf.Min(w,h*aspect),fh=fw/aspect;
            if(Art.Unit(sprite)>1){float sc=Mathf.Max(1,Mathf.Floor(fh/sprite.rect.height));fw=sprite.rect.width*sc;fh=sprite.rect.height*sc;} // hình pixel: phóng theo số nguyên cho điểm ảnh đều
            float fx=x+(w-fw)/2,fy=bottom?y+h-fh:y+(h-fh)/2;
            return Img(parent,sprite,fx,fy,fw,fh);
        }
        public static Image Rect(Transform parent,float x,float y,float w,float h,Color c,bool raycast=false)
        {
            var img=Img(parent,null,x,y,w,h,c,false,1,raycast);
            img.color=c;
            return img;
        }
        public static Image Panel(Transform parent,string kind,float x,float y,float w,float h,Color? tint=null)
        {
            return Img(parent,Art.UI(kind,44),x,y,w,h,tint,true,2f);
        }

        public static Text Txt(Transform parent,string text,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter,Font font=null,float outline=0,bool shadow=false)
        {
            var rt=Node(parent,"txt",x,y,w,h);
            var t=rt.gameObject.AddComponent<Text>();
            t.font=font??Art.Body;
            t.text=Loc.T(text); // Ngôn ngữ (09/11): English is applied here, at display time only
            t.fontSize=size;
            t.color=color;
            t.alignment=align;
            t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate;
            t.supportRichText=true;
            t.resizeTextForBestFit=true;
            t.resizeTextMaxSize=size;
            t.resizeTextMinSize=Mathf.Max(10,size*6/10);
            t.lineSpacing=1.05f;
            if(outline>0)
            {
                var o=rt.gameObject.AddComponent<Outline>();
                o.effectColor=Art.Ink;o.effectDistance=new Vector2(outline,-outline);
                var o2=rt.gameObject.AddComponent<Outline>();
                o2.effectColor=Art.Ink;o2.effectDistance=new Vector2(-outline,outline);
            }
            if(shadow)
            {
                var s=rt.gameObject.AddComponent<Shadow>();
                s.effectColor=new Color(0,0,0,.6f);s.effectDistance=new Vector2(2,-3);
            }
            return t;
        }
        public static Text Title(Transform parent,string text,float x,float y,float w,float h,int size,Color? color=null,TextAnchor align=TextAnchor.MiddleCenter)
        {
            Color c=color??Art.Paper;
            bool dark=c.r*.3f+c.g*.59f+c.b*.11f<.45f;
            return Txt(parent,text,x,y,w,h,size,c,align,Art.Title,dark?0:(size>=40?3:2),!dark);
        }

        /// <summary>Chọn ảnh nền cho nút theo kiểu màu (đỏ = hành động chính, ngọc = an toàn, giấy/vàng = phụ, tối = trung tính).</summary>
        static string ButtonSprite(Btn style)
        {
            switch(style)
            {
                case Btn.Red:   return "btn_red";
                case Btn.Jade:  return "btn_jade";
                case Btn.Paper: return "btn_paper";
                case Btn.Gold:  return "btn_gold";
                default:        return "btn_dark";
            }
        }

        /// <summary>
        /// Dựng một nút bấm (hàm UI được dùng nhiều nhất trong game). Toạ độ x,y tính từ góc trên-trái, trong khung 1920×1080.
        /// Phản hồi UX của nút: (1) phóng to nhẹ khi rê chuột + tiếng "hover" (HoverScale), (2) tiếng "click" khi bấm,
        /// (3) khi <paramref name="enabled"/>=false nút xám đi, chữ mờ, không bấm được và không phóng to.
        /// </summary>
        /// <param name="style">Kiểu màu nút, xem <see cref="Btn"/>.</param>
        /// <param name="onClick">Việc cần làm khi bấm. Tiếng click do nút tự phát, nơi gọi không cần phát lại.</param>
        /// <param name="size">Cỡ chữ; 0 = tự tính theo chiều cao nút (38% chiều cao, trong khoảng 16–34).</param>
        public static Button Button(Transform parent,string label,float x,float y,float w,float h,Btn style,Action onClick,bool enabled=true,int size=0,Sprite icon=null)
        {
            // 1. Nền nút: ảnh 9-mảnh (sliced) để kéo giãn mà không méo viền; nút thấp (<60) dùng viền mảnh hơn.
            var rt=Node(parent,"btn:"+label,x,y,w,h);
            var bg=rt.gameObject.AddComponent<Image>();
            bg.sprite=Art.UI(ButtonSprite(style),40);
            bg.type=Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier=h<60?2.6f:2f;
            bg.color=enabled?Color.white:new Color(.55f,.55f,.52f,1);

            // 2. Hành vi: Unity Button không tự đổi màu (transition None) vì ta tự xử lý hover/xám ở trên.
            var button=rt.gameObject.AddComponent<Button>();
            button.transition=Selectable.Transition.None;
            button.interactable=enabled;
            if(onClick!=null)button.onClick.AddListener(()=>{Sfx.Play("click");onClick();});
            rt.gameObject.AddComponent<HoverScale>().enabledHover=enabled;

            // 3. Chữ: màu mực cho nút sáng (giấy/vàng), màu kem cho nút tối; nút bị khoá thì mờ đi.
            bool lightButton=style==Btn.Paper||style==Btn.Gold;
            Color ink=lightButton?Art.Ink:Art.Cream;
            if(!enabled)ink=new Color(ink.r,ink.g,ink.b,.65f);
            int fontSize=size>0?size:Mathf.Clamp(Mathf.RoundToInt(h*.38f),16,34);

            // 4. Biểu tượng (nếu có) nằm bên trái, chữ nhường chỗ bằng cách dời mép trái vào.
            float textLeft=14;
            if(icon!=null)
            {
                float iconSize=h*.62f;
                Img(rt,icon,12,(h-iconSize)/2,iconSize,iconSize);
                textLeft=14+iconSize;
            }
            Txt(rt,label,textLeft,4,w-textLeft-14,h-8,fontSize,ink,TextAnchor.MiddleCenter,Art.Heavy,lightButton?0:1.4f);
            return button;
        }
        public static Button IconButton(Transform parent,Sprite icon,float x,float y,float s,Action onClick,string tip=null,Btn style=Btn.Dark)
        {
            var b=Button(parent,"",x,y,s,s,style,onClick);
            Img(b.transform,icon,s*.16f,s*.16f,s*.68f,s*.68f);
            if(tip!=null)Tip.Attach(b.gameObject,tip);
            return b;
        }
        public static T On<T>(GameObject go) where T:Component{var c=go.GetComponent<T>();return c!=null?c:go.AddComponent<T>();}
        public static void Clear(Transform t){for(int i=t.childCount-1;i>=0;i--)UnityEngine.Object.Destroy(t.GetChild(i).gameObject);}
        public static Clickable Click(GameObject go,Action onClick,Action onRight=null)
        {
            var c=On<Clickable>(go);c.onClick=onClick;c.onRight=onRight;
            var g=go.GetComponent<Graphic>();if(g!=null)g.raycastTarget=true;
            return c;
        }
        // Invisible hit area.
        public static Image Hit(Transform parent,float x,float y,float w,float h){return Rect(parent,x,y,w,h,new Color(0,0,0,0),true);}

        // Bar with ink frame (hp style).
        public static Image Bar(Transform parent,float x,float y,float w,float h,float value,Color fill,string label,int size=18)
        {
            Img(parent,Art.UI("bar_frame",18),x,y,w,h,null,true,2.4f);
            float inset=h*.2f;
            var f=Img(parent,Art.UI("bar_fill",12),x+inset,y+inset,Mathf.Max(0,(w-inset*2)*Mathf.Clamp01(value)),h-inset*2,fill,true,3f);
            if(label!=null)Txt(parent,label,x,y,w,h,size,Color.white,TextAnchor.MiddleCenter,Art.Heavy,1.6f);
            return f;
        }
    }

    public class Clickable:MonoBehaviour,IPointerClickHandler
    {
        public Action onClick,onRight;
        public void OnPointerClick(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left&&onClick!=null)onClick();
            if(e.button==PointerEventData.InputButton.Right&&onRight!=null)onRight();
        }
    }
    public class Hover:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        public Action enter,exit;
        public void OnPointerEnter(PointerEventData e){if(enter!=null)enter();}
        public void OnPointerExit(PointerEventData e){if(exit!=null)exit();}
        void OnDisable(){if(exit!=null)exit();}
    }
    // Soft breathing glow that keeps its own colour (Throb would recolour it).
    public class AuraPulse:MonoBehaviour
    {
        public Color baseColor=Color.white;
        UnityEngine.UI.Image img;
        void Start(){img=GetComponent<UnityEngine.UI.Image>();}
        void Update(){if(img){float k=.62f+.38f*(Mathf.Sin(Time.time*4.2f)+1)*.5f;img.color=new Color(baseColor.r,baseColor.g,baseColor.b,baseColor.a*k);}}
    }
    /// <summary>
    /// Phản hồi khi rê chuột / nhấn lên một phần tử UI: phóng to nhẹ (rê), thu nhỏ (nhấn) và phát tiếng "hover" nhỏ.
    /// Kích thước không nhảy ngay mà trượt mượt về mục tiêu mỗi khung hình (nội suy Lerp), nên cảm giác "mềm".
    /// </summary>
    public class HoverScale:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
    {
        const float PressScale=.95f;   // thu nhỏ khi đang nhấn giữ
        const float Smoothing=16f;     // càng lớn càng đổi cỡ nhanh
        public bool enabledHover=true; // false: nút bị khoá, không có phản hồi nào
        public float amount=1.06f;     // độ phóng to khi rê chuột (1,06 = +6%)
        float target=1;                // cỡ mong muốn hiện tại
        bool over;                     // chuột đang nằm trên phần tử?

        public void OnPointerEnter(PointerEventData e)
        {
            if(!enabledHover)return;
            over=true;
            target=amount;
            Sfx.Play("hover",.25f);
        }
        public void OnPointerExit(PointerEventData e){over=false;target=1;}
        public void OnPointerDown(PointerEventData e){if(enabledHover)target=PressScale;}
        public void OnPointerUp(PointerEventData e){target=over&&enabledHover?amount:1;}
        void Update()
        {
            float cur=transform.localScale.x;
            // đã (gần) tới cỡ mong muốn thì thôi: khỏi ghi localScale mỗi khung hình (ghi là Unity phải tính lại bố cục/lưới vẽ)
            if(Mathf.Abs(cur-target)<0.0005f)
            {
                if(cur!=target)transform.localScale=new Vector3(target,target,1);
                return;
            }
            float scale=Mathf.Lerp(cur,target,Time.unscaledDeltaTime*Smoothing);
            transform.localScale=new Vector3(scale,scale,1);
        }
    }

    /// <summary>
    /// CHÚ GIẢI (tooltip): chỉ có MỘT bảng giấy dùng chung, đi theo con trỏ chuột. Gắn cho một phần tử bằng <see cref="Attach"/>:
    /// rê chuột vào thì hiện (<see cref="Show"/>), rời ra thì ẩn (<see cref="Hide"/>). Chuỗi có dạng "Tiêu đề|Nội dung" (dấu | tách
    /// hai phần). Bảng tự đổi chiều cao theo nội dung và tự lật sang bên kia con trỏ khi sắp tràn mép màn hình.
    /// </summary>
    public class Tip:MonoBehaviour
    {
        static Tip inst;
        RectTransform rt;Text title,body;CanvasGroup group;string current;
        public static void Init(RectTransform layer)
        {
            var root=K.Node(layer,"tooltip",0,0,380,140);
            inst=root.gameObject.AddComponent<Tip>();
            inst.rt=root;
            inst.group=root.gameObject.AddComponent<CanvasGroup>();inst.group.blocksRaycasts=false;inst.group.alpha=0;
            var bg=root.gameObject.AddComponent<Image>();bg.sprite=Art.UI("panel_paper",44);bg.type=Image.Type.Sliced;bg.pixelsPerUnitMultiplier=2.4f;bg.raycastTarget=false;
            inst.title=K.Txt(root,"",22,14,336,32,24,Art.Red,TextAnchor.UpperLeft,Art.Title);
            inst.body=K.Txt(root,"",22,48,336,80,19,Art.Ink,TextAnchor.UpperLeft,Art.Light);
            inst.body.resizeTextForBestFit=false;inst.body.verticalOverflow=VerticalWrapMode.Overflow;
        }
        public static void Attach(GameObject go,string text)
        {
            var g=go.GetComponent<Graphic>();if(g!=null)g.raycastTarget=true;
            var h=K.On<Hover>(go);
            h.enter=()=>Show(text);h.exit=()=>Hide(text);
        }
        public static void Show(string text)
        {
            if(inst==null)return;
            inst.current=text;
            string[] parts=text.Split(new[]{'|'},2);
            inst.title.text=Loc.T(parts.Length>1?parts[0]:"");
            inst.body.text=Loc.T(parts.Length>1?parts[1]:parts[0]);
            float bodyH=Mathf.Max(30,inst.body.preferredHeight);
            float top=parts.Length>1?48:18;
            inst.body.rectTransform.anchoredPosition=new Vector2(inst.body.rectTransform.anchoredPosition.x,-(top+bodyH/2));
            inst.body.rectTransform.sizeDelta=new Vector2(336,bodyH);
            inst.rt.sizeDelta=new Vector2(380,top+bodyH+20);
            inst.group.alpha=1;
            inst.transform.SetAsLastSibling();
        }
        public static void Hide(string text=null){if(inst!=null&&(text==null||inst.current==text)){inst.group.alpha=0;inst.current=null;}}
        void LateUpdate()
        {
            if(group.alpha<=0)return;
            var parent=(RectTransform)rt.parent;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Input.mousePosition,null,out local);
            // parent pivot is centre; convert to top-left space.
            float px=local.x+parent.rect.width/2,py=parent.rect.height/2-local.y;
            float w=rt.sizeDelta.x,h=rt.sizeDelta.y;
            float x=px+26,y=py+20;
            if(x+w>1900)x=px-w-20;
            if(y+h>1070)y=py-h-16;
            K.Place(rt,x,y,w,h);
        }
    }

    /// <summary>
    /// Bộ chạy HOẠT ẢNH nhẹ tự viết (không dùng thư viện ngoài). Một hoạt ảnh = "trong dur giây, mỗi khung hình gọi step(t) với
    /// t chạy từ 0 đến 1". Các hàm tiện ích (Move, Scale, Fade, Shake, Lunge) đều xây trên <see cref="Run"/>. Hàm "easing"
    /// (OutBack, OutCubic, InOut) uốn t để chuyển động có đà: nhanh rồi chậm dần, hoặc vọt quá một chút rồi về. Tốc độ chung chỉnh qua Tw.Speed.
    /// </summary>
    public class Tw:MonoBehaviour
    {
        static Tw inst;
        public static Tw I{get{if(inst==null){var go=new GameObject("Tweens");DontDestroyOnLoad(go);inst=go.AddComponent<Tw>();}return inst;}}
        public static float OutBack(float t){const float c1=1.70158f,c3=c1+1;return 1+c3*Mathf.Pow(t-1,3)+c1*Mathf.Pow(t-1,2);}
        public static float OutCubic(float t){return 1-Mathf.Pow(1-t,3);}
        public static float InOut(float t){return t<.5f?4*t*t*t:1-Mathf.Pow(-2*t+2,3)/2;}
        public static float Speed=1;   // combat playback speed (Cài đặt → Tốc độ hoạt ảnh)
        /// <summary>Chạy một hoạt ảnh: chờ <paramref name="delay"/> giây, rồi trong <paramref name="dur"/> giây gọi step(t) với t từ 0→1, cuối cùng gọi done. Nếu đối tượng bị huỷ giữa chừng thì dừng êm, không báo lỗi.</summary>
        public static Coroutine Run(float dur,Action<float> step,Action done=null,float delay=0){return I.StartCoroutine(I.Co(dur,step,done,delay));}
        IEnumerator Co(float dur,Action<float> step,Action done,float delay)
        {
            float w=0;while(w<delay){w+=Time.unscaledDeltaTime*Speed;yield return null;}
            float t=0;
            while(t<dur)
            {
                // MissingReferenceException = đối tượng UI đã bị huỷ giữa chừng (chuyển màn): bình thường, dừng êm.
                // NullReferenceException = lỗi thật trong hàm step/done: vẫn dừng hoạt ảnh nhưng GHI LOG để không bị nuốt mất.
                try{step(t/dur);}
                catch(MissingReferenceException){yield break;}
                catch(NullReferenceException e){Debug.LogException(e);yield break;}
                t+=Time.unscaledDeltaTime*Speed;
                yield return null;
            }
            try{step(1);if(done!=null)done();}
            catch(MissingReferenceException){}
            catch(NullReferenceException e){Debug.LogException(e);}
        }
        public static void After(float delay,Action a){Run(0.0001f,_=>{},a,delay);}
        public static void Move(RectTransform rt,Vector2 to,float dur,Func<float,float> ease=null,float delay=0,Action done=null)
        {
            if(rt==null)return;Vector2 from=rt.anchoredPosition;ease=ease??OutCubic;
            Run(dur,t=>{if(rt)rt.anchoredPosition=Vector2.LerpUnclamped(from,to,ease(t));},done,delay);
        }
        public static void Scale(Transform tr,float from,float to,float dur,Func<float,float> ease=null,float delay=0)
        {
            if(tr==null)return;ease=ease??OutBack;
            tr.localScale=new Vector3(from,from,1);
            Run(dur,t=>{if(tr){float s=Mathf.LerpUnclamped(from,to,ease(t));tr.localScale=new Vector3(s,s,1);}},null,delay);
        }
        public static void Fade(CanvasGroup g,float from,float to,float dur,float delay=0,Action done=null)
        {
            if(g==null)return;g.alpha=from;
            Run(dur,t=>{if(g)g.alpha=Mathf.Lerp(from,to,t);},done,delay);
        }
        public static void Shake(RectTransform rt,float amp,float dur,float delay=0)
        {
            if(rt==null||!Settings.Shake)return;Vector2 home=rt.anchoredPosition;
            Run(dur,t=>{if(rt){float a=amp*(1-t);rt.anchoredPosition=home+new Vector2(UnityEngine.Random.Range(-a,a),UnityEngine.Random.Range(-a*.5f,a*.5f));}},()=>{if(rt)rt.anchoredPosition=home;},delay);
        }
        public static void Lunge(RectTransform rt,Vector2 offset,float dur,float delay=0)
        {
            if(rt==null)return;Vector2 home=rt.anchoredPosition;
            Run(dur,t=>{if(rt){float k=t<.35f?OutCubic(t/.35f):1-InOut((t-.35f)/.65f);rt.anchoredPosition=home+offset*k;}},()=>{if(rt)rt.anchoredPosition=home;},delay);
        }
    }

    /// <summary>
    /// ÂM THANH. Game không có file âm thanh nào: mỗi tiếng ("click", "slash", "coin"...) được TỰ TẠO bằng toán
    /// ở lần đầu cần dùng rồi nhớ lại (cache). Một tiếng là dãy "mẫu âm" (số từ −1 đến 1) lấy 22.050 lần mỗi giây.
    /// Ba nguyên liệu để pha tiếng:
    ///   • sóng sin: âm có cao độ (tiếng "ting" của đồng xu); tần số giảm dần theo thời gian tạo tiếng vút/rơi;
    ///   • tiếng ồn ngẫu nhiên (noise): tiếng xẹt gió, va chạm, lật giấy;
    ///   • đường bao tắt dần (envelope): nhân với hệ số giảm từ 1 về 0 để tiếng nhỏ dần, không bị "cắt" gắt.
    /// Muốn thêm một tiếng mới chỉ cần: (1) khai độ dài ở <see cref="LengthOf"/>, (2) thêm công thức ở <see cref="Sample"/>.
    /// </summary>
    public static class Sfx
    {
        const int SampleRate=22050;     // số mẫu mỗi giây: đủ rõ cho hiệu ứng ngắn, bộ nhớ nhỏ
        const float DefaultLength=.12f; // độ dài (giây) của tiếng không khai riêng
        static AudioSource src;         // "chiếc loa" duy nhất của game
        const float Gain=.5f;           // hệ số giảm chung cho MỌI tiếng hiệu ứng (0,5 ≈ nhỏ đi một nửa, −6 dB): chỉnh ở đây nếu vẫn to/nhỏ
        static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>(); // cache: tên → âm đã tạo
        public static bool Mute{get{return Settings.Mute;}set{Settings.Mute=value;}}

        /// <summary>Gắn loa (AudioSource) vào đối tượng chủ. Gọi một lần lúc game khởi động.</summary>
        public static void Init(GameObject host){src=host.AddComponent<AudioSource>();src.playOnAwake=false;}

        /// <summary>
        /// Phát tiếng <paramref name="name"/>. <paramref name="vol"/> là âm lượng riêng của tiếng (0–1);
        /// âm lượng thật = vol × Âm lượng trong Cài đặt × <see cref="Gain"/>. <paramref name="pitch"/> = 1 là cao độ gốc, lớn hơn thì cao hơn.
        /// Không làm gì nếu đang tắt tiếng hoặc chưa gọi <see cref="Init"/>.
        /// </summary>
        public static void Play(string name,float vol=1,float pitch=1)
        {
            if(Mute||src==null)return;
            AudioClip clip;
            if(!clips.TryGetValue(name,out clip)){clip=Make(name);clips[name]=clip;}   // lần đầu: tạo rồi nhớ
            if(clip==null)return;
            src.pitch=pitch;
            src.PlayOneShot(clip,vol*Settings.Volume*Gain);
        }

        /// <summary>Độ dài (giây) của từng tiếng; tiếng không có trong bảng dùng <see cref="DefaultLength"/>.</summary>
        static float LengthOf(string name)
        {
            switch(name)
            {
                case "slash":  return .28f;   // vút kiếm
                case "heavy":  return .45f;   // đòn nặng
                case "block":  return .22f;   // đỡ đòn
                case "hurt":   return .35f;   // trúng đòn
                case "coin":   return .3f;    // nhận / tiêu Bạc
                case "card":   return .09f;   // đặt lá bài
                case "win":    return 1.1f;   // thắng trận
                case "hover":  return .04f;   // rê chuột (rất ngắn, nhẹ)
                case "draw":   return .07f;   // rút bài
                case "page":   return .25f;   // lật trang
                default:       return DefaultLength;
            }
        }

        /// <summary>Đóng gói dãy mẫu âm do <see cref="Render"/> tính thành một AudioClip của Unity.</summary>
        static AudioClip Make(string name)
        {
            float[] samples=Render(name);
            var clip=AudioClip.Create(name,samples.Length,1,SampleRate,false);   // 1 kênh (mono)
            clip.SetData(samples,0);
            return clip;
        }

        /// <summary>
        /// Tính toàn bộ mẫu âm của một tiếng. Chỉ dùng toán thuần (không gọi Unity) nên kiểm thử được độc lập.
        /// Với mỗi mẫu thứ i ta chuẩn bị 3 số rồi giao cho <see cref="Sample"/> pha trộn:
        ///   t = thời điểm (giây) · fade = đường bao, giảm đều từ 1 về 0 · noise = số ngẫu nhiên trong [−1, 1].
        /// Bộ ngẫu nhiên được gieo bằng tên tiếng nên cùng tên luôn cho cùng một "tiếng ồn".
        /// </summary>
        internal static float[] Render(string name)
        {
            int count=(int)(SampleRate*LengthOf(name));
            var samples=new float[count];
            var rng=new System.Random(name.GetHashCode());
            for(int i=0;i<count;i++)
            {
                float t=i/(float)SampleRate;
                float fade=1-i/(float)count;
                float noise=(float)(rng.NextDouble()*2-1);
                samples[i]=Sample(name,t,fade,noise);
            }
            return samples;
        }

        /// <summary>
        /// Công thức của từng tiếng tại thời điểm t. Ký hiệu: k = đường bao (fade) tắt dần; 2π·f·t là một sóng sin tần số f (Hz);
        /// "(900−2000t)" nghĩa là tần số trượt dần theo t (tiếng vút xuống); các hệ số như .35f là độ to của thành phần đó.
        /// </summary>
        static float Sample(string name,float t,float k,float noise)
        {
            switch(name)
            {
                case "click":   // tiếng bấm: sóng sin tần số rơi nhanh từ 900 Hz, tắt rất nhanh (k²)
                    return Mathf.Sin(t*2*Mathf.PI*(900-2000*t))*k*k*.35f;
                case "hover":   // rê chuột: một nốt 1400 Hz rất nhỏ
                    return Mathf.Sin(t*2*Mathf.PI*1400)*k*.08f;
                case "card":    // đặt/rút bài: tiếng sột soạt (noise) cộng một chút sóng cao
                case "draw":
                    return noise*k*k*.25f+Mathf.Sin(t*6000)*k*.04f;
                case "slash":   // vút kiếm: gió (noise) bật lên tức thì + sóng trượt từ 2400 Hz xuống
                    return noise*Mathf.Pow(k,1.5f)*.5f*Mathf.Clamp01(t*60)+Mathf.Sin(t*2*Mathf.PI*(2400-5000*t))*k*.12f;
                case "heavy":   // đòn nặng: noise mạnh + tiếng trầm trượt từ 140 Hz xuống
                    return noise*Mathf.Pow(k,2)*.55f+Mathf.Sin(t*2*Mathf.PI*(140-120*t))*k*.6f;
                case "block":   // đỡ đòn: tiếng kim loại trầm (320 Hz rơi dần) + chút noise cuối
                    return Mathf.Sin(t*2*Mathf.PI*(320-200*t))*k*k*.55f+noise*k*k*k*.2f;
                case "hurt":    // trúng đòn: tiếng đục (180 Hz rơi dần) + noise
                    return Mathf.Sin(t*2*Mathf.PI*(180-80*t))*k*.5f+noise*k*k*.25f;
                case "coin":    // đồng xu: nốt 1760 Hz, sau 0,08 giây thêm nốt 2640 Hz tạo tiếng "ting-ting"
                    return (Mathf.Sin(t*2*Mathf.PI*1760)+Mathf.Sin(t*2*Mathf.PI*2640)*(t>.08f?1:0))*k*.18f;
                case "page":    // lật trang: noise có hình quả đồi (to ở giữa, nhỏ hai đầu)
                    return noise*Mathf.Sin(k*Mathf.PI)*.22f;
                case "win":     // thắng trận: bốn nốt đi lên (523 → 659 → 784 → 1046 Hz), mỗi nốt kèm hoạ âm gấp đôi
                {
                    float f=t<.25f?523:t<.5f?659:t<.75f?784:1046;
                    return (Mathf.Sin(t*2*Mathf.PI*f)+.4f*Mathf.Sin(t*4*Mathf.PI*f))*k*.22f;
                }
                default:        // tiếng mặc định: nốt 660 Hz
                    return Mathf.Sin(t*2*Mathf.PI*660)*k*.2f;
            }
        }
    }
}

namespace HoaSon.UI
{
    /// <summary>
    /// Cài đặt của người chơi (âm lượng, tắt tiếng, hiệu ứng, tốc độ hoạt ảnh...). Lưu bằng PlayerPrefs của Unity
    /// nên còn nguyên khi tắt mở lại game. Mỗi thuộc tính tự đọc/ghi: không cần gọi "Lưu" riêng.
    /// Âm lượng lưu dạng số nguyên 0–100 (tránh sai số số thực), đọc ra thành 0–1.
    /// </summary>
    public static class Settings
    {
        // Bộ nhớ đệm: đọc PlayerPrefs đúng một lần cho mỗi khoá (trước đây GameUI.Update đọc "set_speed" MỖI KHUNG HÌNH).
        // Mọi chỗ ghi các khoá này đều đi qua S() nên bộ đệm luôn đúng.
        static readonly Dictionary<string,int> cache=new Dictionary<string,int>();
        static int I(string k,int d)
        {
            int v;if(cache.TryGetValue(k,out v))return v;
            try{v=PlayerPrefs.GetInt(k,d);}catch{v=d;}
            cache[k]=v;return v;
        }
        static void S(string k,int v){cache[k]=v;try{PlayerPrefs.SetInt(k,v);PlayerPrefs.Save();}catch{}}
        public static float Volume{get{return I("set_vol",80)/100f;}set{S("set_vol",Mathf.Clamp(Mathf.RoundToInt(value*100),0,100));}}
        public static float MusicVolume{get{return I("set_music",40)/100f;}set{S("set_music",Mathf.Clamp(Mathf.RoundToInt(value*100),0,100));}}   // nhạc nền, mặc định 40%
        public static bool Mute{get{return I("set_mute",0)==1;}set{S("set_mute",value?1:0);}}
        public static bool Particles{get{return I("set_fx",1)==1;}set{S("set_fx",value?1:0);}}
        public static bool Shake{get{return I("set_shake",1)==1;}set{S("set_shake",value?1:0);}}
        public static bool Flash{get{return I("set_flash",1)==1;}set{S("set_flash",value?1:0);}}
        public static int SpeedIdx{get{return Mathf.Clamp(I("set_speed",0),0,2);}set{S("set_speed",value);}}
        public static readonly float[] Speeds={1f,1.5f,2f};
        public static float AnimSpeed{get{return Speeds[SpeedIdx];}}
        public static bool Fullscreen{get{return Screen.fullScreen;}set{Screen.fullScreen=value;S("set_full",value?1:0);}}
    }
}
