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
        public static Vector2 Center(RectTransform rt){return rt.anchoredPosition;}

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

        public static Button Button(Transform parent,string label,float x,float y,float w,float h,Btn style,Action onClick,bool enabled=true,int size=0,Sprite icon=null)
        {
            var rt=Node(parent,"btn:"+label,x,y,w,h);
            var bg=rt.gameObject.AddComponent<Image>();
            string spr=style==Btn.Red?"btn_red":style==Btn.Jade?"btn_jade":style==Btn.Paper?"btn_paper":style==Btn.Gold?"btn_gold":"btn_dark";
            bg.sprite=Art.UI(spr,40);bg.type=Image.Type.Sliced;bg.pixelsPerUnitMultiplier=h<60?2.6f:2f;
            bg.color=enabled?Color.white:new Color(.55f,.55f,.52f,1);
            var b=rt.gameObject.AddComponent<Button>();
            b.transition=Selectable.Transition.None;
            b.interactable=enabled;
            if(onClick!=null)b.onClick.AddListener(()=>{Sfx.Play("click");onClick();});
            rt.gameObject.AddComponent<HoverScale>().enabledHover=enabled;
            Color ink=style==Btn.Paper||style==Btn.Gold?Art.Ink:Art.Cream;
            if(!enabled)ink=new Color(ink.r,ink.g,ink.b,.65f);
            int fs=size>0?size:Mathf.Clamp(Mathf.RoundToInt(h*.38f),16,34);
            float lx=14;
            if(icon!=null){Img(rt,icon,12,(h-h*.62f)/2,h*.62f,h*.62f);lx=14+h*.62f;}
            var t=Txt(rt,label,lx,4,w-lx-14,h-8,fs,ink,TextAnchor.MiddleCenter,Art.Heavy,style==Btn.Paper||style==Btn.Gold?0:1.4f);
            return b;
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
    public class HoverScale:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
    {
        public bool enabledHover=true;public float amount=1.06f;
        float target=1;bool over;
        public void OnPointerEnter(PointerEventData e){if(!enabledHover)return;over=true;target=amount;Sfx.Play("hover",.25f);}
        public void OnPointerExit(PointerEventData e){over=false;target=1;}
        public void OnPointerDown(PointerEventData e){if(enabledHover)target=.95f;}
        public void OnPointerUp(PointerEventData e){target=over&&enabledHover?amount:1;}
        void Update(){float s=Mathf.Lerp(transform.localScale.x,target,Time.unscaledDeltaTime*16);transform.localScale=new Vector3(s,s,1);}
    }

    // Tooltip: one shared paper panel that follows the pointer.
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

    // Lightweight tween runner (no external dependencies).
    public class Tw:MonoBehaviour
    {
        static Tw inst;
        public static Tw I{get{if(inst==null){var go=new GameObject("Tweens");DontDestroyOnLoad(go);inst=go.AddComponent<Tw>();}return inst;}}
        public static float OutBack(float t){const float c1=1.70158f,c3=c1+1;return 1+c3*Mathf.Pow(t-1,3)+c1*Mathf.Pow(t-1,2);}
        public static float OutCubic(float t){return 1-Mathf.Pow(1-t,3);}
        public static float InOut(float t){return t<.5f?4*t*t*t:1-Mathf.Pow(-2*t+2,3)/2;}
        public static float Speed=1;   // combat playback speed (Cài đặt → Tốc độ hoạt ảnh)
        public static Coroutine Run(float dur,Action<float> step,Action done=null,float delay=0){return I.StartCoroutine(I.Co(dur,step,done,delay));}
        IEnumerator Co(float dur,Action<float> step,Action done,float delay)
        {
            float w=0;while(w<delay){w+=Time.unscaledDeltaTime*Speed;yield return null;}
            float t=0;
            while(t<dur)
            {
                try{step(t/dur);}catch(MissingReferenceException){yield break;}catch(NullReferenceException){yield break;}
                t+=Time.unscaledDeltaTime*Speed;
                yield return null;
            }
            try{step(1);if(done!=null)done();}catch(MissingReferenceException){}catch(NullReferenceException){}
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

    // Procedural sound effects so the game ships without audio files.
    public static class Sfx
    {
        static AudioSource src;
        static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        public static bool Mute{get{return Settings.Mute;}set{Settings.Mute=value;}}
        public static void Init(GameObject host){src=host.AddComponent<AudioSource>();src.playOnAwake=false;}
        public static void Play(string name,float vol=1,float pitch=1)
        {
            if(Mute||src==null)return;
            AudioClip c;
            if(!clips.TryGetValue(name,out c)){c=Make(name);clips[name]=c;}
            if(c==null)return;
            src.pitch=pitch;
            src.PlayOneShot(c,vol*Settings.Volume);
        }
        static AudioClip Make(string name)
        {
            int rate=22050;float len=.12f;
            switch(name){case "slash":len=.28f;break;case "heavy":len=.45f;break;case "block":len=.22f;break;case "hurt":len=.35f;break;case "coin":len=.3f;break;case "card":len=.09f;break;case "win":len=1.1f;break;case "hover":len=.04f;break;case "draw":len=.07f;break;case "page":len=.25f;break;}
            int n=(int)(rate*len);var d=new float[n];var rng=new System.Random(name.GetHashCode());
            for(int i=0;i<n;i++)
            {
                float t=i/(float)rate,k=1-i/(float)n,noise=(float)(rng.NextDouble()*2-1),v=0;
                switch(name)
                {
                    case "click":v=Mathf.Sin(t*2*Mathf.PI*(900-2000*t))*k*k*.35f;break;
                    case "hover":v=Mathf.Sin(t*2*Mathf.PI*1400)*k*.08f;break;
                    case "card":case "draw":v=noise*k*k*.25f+Mathf.Sin(t*6000)*k*.04f;break;
                    case "slash":v=noise*Mathf.Pow(k,1.5f)*.5f*Mathf.Clamp01(t*60)+Mathf.Sin(t*2*Mathf.PI*(2400-5000*t))*k*.12f;break;
                    case "heavy":v=noise*Mathf.Pow(k,2)*.55f+Mathf.Sin(t*2*Mathf.PI*(140-120*t))*k*.6f;break;
                    case "block":v=Mathf.Sin(t*2*Mathf.PI*(320-200*t))*k*k*.55f+noise*k*k*k*.2f;break;
                    case "hurt":v=Mathf.Sin(t*2*Mathf.PI*(180-80*t))*k*.5f+noise*k*k*.25f;break;
                    case "coin":v=(Mathf.Sin(t*2*Mathf.PI*1760)+Mathf.Sin(t*2*Mathf.PI*2640)*(t>.08f?1:0))*k*.18f;break;
                    case "page":v=noise*Mathf.Sin(k*Mathf.PI)*.22f;break;
                    case "win":{float f=t<.25f?523:t<.5f?659:t<.75f?784:1046;v=(Mathf.Sin(t*2*Mathf.PI*f)+.4f*Mathf.Sin(t*4*Mathf.PI*f))*k*.22f;break;}
                    default:v=Mathf.Sin(t*2*Mathf.PI*660)*k*.2f;break;
                }
                d[i]=v;
            }
            var clip=AudioClip.Create(name,n,1,rate,false);clip.SetData(d,0);return clip;
        }
    }
}

namespace HoaSon.UI
{
    // Player settings, stored in PlayerPrefs (survive restarts).
    public static class Settings
    {
        static int I(string k,int d){try{return PlayerPrefs.GetInt(k,d);}catch{return d;}}
        static void S(string k,int v){try{PlayerPrefs.SetInt(k,v);PlayerPrefs.Save();}catch{}}
        public static float Volume{get{return I("set_vol",80)/100f;}set{S("set_vol",Mathf.Clamp(Mathf.RoundToInt(value*100),0,100));}}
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
