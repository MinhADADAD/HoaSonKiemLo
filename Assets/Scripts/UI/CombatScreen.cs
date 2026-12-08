using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace HoaSon.UI
{
    public partial class GameUI
    {
        bool combatBuilt,animating;
        int builtRevision=-1,builtTarget=-1;
        RectTransform heroRoot,heroSprite,handRoot,trayRoot,hudRoot,beatRoot,enemiesRoot,infoRoot;
        readonly List<RectTransform> enemyRoots=new List<RectTransform>(),enemySprites=new List<RectTransform>();
        readonly CombatReadout readout=new CombatReadout();
        int hoverCard=-1,dragCard=-1;
        float[] spriteTops=new float[0];

        // Layout v4 (top → bottom): thin top bar · beat timeline (y 94–154) · open battlefield ·
        // compact combo strip (y 706–798) · hand (y 804–1052). Everything stays inside a 28px safe area.
        const float FeetY=548,SafeB=1052;
        static readonly Vector2 HeroFeet=new Vector2(360,FeetY);
        Vector2 EnemyFeet(int i,int count){return count==1?new Vector2(1520,FeetY):new Vector2(1250+i*(500f/(count-1)),FeetY);}
        static readonly Color HeroRim=new Color(.35f,.95f,.85f,.55f),EnemyRim=new Color(1f,.32f,.25f,.5f);

        // Character with a soft coloured rim behind it so it separates from the busy background.
        RectTransform Figure(Transform parent,Sprite spr,string rimPath,float x,float y,float w,float h,Color tint,Color rim)
        {
            if(spr==null){var empty=K.Node(parent,"fig",x,y,w,h);return empty;}
            float aspect=spr.rect.width/spr.rect.height;
            float fw=Mathf.Min(w,h*aspect),fh=fw/aspect,fx=x+(w-fw)/2,fy=y+h-fh;
            bool px=Art.Unit(spr)>1; // nhân vật pixel: luôn vẽ đúng 6 px màn hình mỗi ô và nằm trên lưới, để điểm ảnh đều nhau
            if(px){fw=spr.rect.width*Pix.Cell;fh=spr.rect.height*Pix.Cell;fx=Pix.Snap(x+(w-fw)/2);fy=Pix.Snap(y+h-fh);}
            // pose set present (Chars/<name>_base + _ready/_thrust/…): all poses share one padded canvas,
            // drawn at the same scale as the plain sprite with the feet on the same spot
            string nm=rimPath.Substring(rimPath.LastIndexOf('/')+1);float padShift=0;
            var padded=Art.Has("Chars/"+nm+"_base")?Art.Get("Chars/"+nm+"_base"):null;
            if(padded!=null)
            {
                float k=fh/spr.rect.height;float pw=padded.rect.width*k,ph=padded.rect.height*k;
                float ks=k/Art.Unit(spr); // px màn hình cho mỗi px của hình gốc (hình pixel lưu ở cỡ ô)
                float cx=fx+fw/2,bottom=fy+fh+PosePadBottom*ks;
                spr=padded;fw=pw;fh=ph;fx=cx-pw/2;fy=bottom-ph;rimPath="Rim/"+nm+"_base";padShift=(PosePadTop-PosePadBottom)/2*ks;
                if(px){fx=Pix.Snap(fx);fy=Pix.Snap(fy);}
            }
            var wrap=K.Node(parent,"fig",fx,fy,fw,fh);
            // inner "pose" node pivots at the feet, so the puppet can lean / squash / hop without moving the anchor
            var pose=K.Node(wrap,"pose",0,0,fw,fh);pose.pivot=new Vector2(.5f,0);pose.anchoredPosition=new Vector2(fw/2,-fh);
            var r=Art.Get(rimPath);
            if(r!=null)
            {
                float rw=fw*r.rect.width/spr.rect.width,rh=fh*r.rect.height/spr.rect.height;
                K.Img(pose,r,(fw-rw)/2,(fh-rh)/2,rw,rh,rim);
            }
            // hào quang động (chế độ Pixel): sprite sheet lặp, vẽ sau lưng nhân vật, cùng khung với tư thế _base
            if(padded!=null&&Pix.On&&Pix.Has("aura_"+nm))
            {
                var ash=Pix.Get("aura_"+nm);
                if(ash!=null){var au=K.Img(pose,ash.frames[0],0,0,fw,fh);au.name="aura";var pa=au.gameObject.AddComponent<PixAnim>();pa.sheet=ash;pa.img=au;}
            }
            var body=K.Img(pose,spr,0,0,fw,fh,tint);
            var pup=wrap.gameObject.AddComponent<Puppet>();pup.pose=pose;pup.body=body;pup.baseSprite=spr;pup.artPath=rimPath.Substring(4).EndsWith("_base")?rimPath.Substring(4,rimPath.Length-9):rimPath.Substring(4);pup.home=wrap.anchoredPosition;pup.centerShift=padShift;pup.topPad=padShift>0?padShift*2*PosePadTop/(PosePadTop-PosePadBottom):0;
            return wrap;
        }
        const float PosePadBottom=10,PosePadTop=240; // bottom padding of the pose canvases (art/rig2)
        static string RimOf(string artPath){return "Rim/"+artPath.Substring(artPath.LastIndexOf('/')+1);}

        void BuildCombat()
        {
            enemyRoots.Clear();enemySprites.Clear();
            var e=game.battle;
            K.Img(screenLayer,Art.UI("vignette"),0,0,1920,1080,new Color(1,1,1,.75f));
            AddAmbient(screenLayer,game.run!=null?game.run.chapter:0);
            heroRoot=K.Node(screenLayer,"hero",0,0,1920,1080);
            enemiesRoot=K.Node(screenLayer,"enemies",0,0,1920,1080);
            beatRoot=K.Node(screenLayer,"beats",0,0,1920,1080);
            hudRoot=K.Node(screenLayer,"hud",0,0,1920,1080);
            infoRoot=K.Node(screenLayer,"info",0,0,1920,1080);
            trayRoot=K.Node(screenLayer,"tray",0,0,1920,1080);
            timelineRoot=K.Node(screenLayer,"timeline",0,0,1920,1080);
            handRoot=K.Node(screenLayer,"hand",0,0,1920,1080);
            K.Img(heroRoot,Art.UI("shadow"),HeroFeet.x-120,HeroFeet.y-24,240,48,new Color(1,1,1,.8f));
            heroSprite=Figure(heroRoot,Art.Get("Chars/char_hero"),RimOf("Chars/char_hero"),HeroFeet.x-150,HeroFeet.y-318,300,320,Color.white,HeroRim);
            heroSprite.GetComponent<Puppet>().dir=1;
            try{PlayerPrefs.SetInt("trayHint",PlayerPrefs.GetInt("trayHint",0)+1);}catch{}
            combatBuilt=true;builtRevision=-1;
            RefreshCombat();
            BossIntro();
            if(game.beat!=null&&!string.IsNullOrEmpty(game.fightNote))
            {
                string note=game.fightNote;game.fightNote="";
                Tw.After(game.battle.s.enemies.Any(z=>z.boss)?1.6f:.3f,()=>{Banner(note.Contains("Huyết Tế")?"HUYẾT TẾ":"KHẮC ẤN",Art.Hex(0xFF6A5A),.5f);FloatText(new Vector2(960,620),note,Art.Bright,30,60);Sfx.Play("heavy",.7f,.8f);});
            }
        }

        void CombatTick()
        {
            if(!combatBuilt||game.battle==null||animating)return;
            int rev=game.beat!=null?game.beat.Revision:game.battle.Revision;
            if(rev!=builtRevision||target!=builtTarget)RefreshCombat();
        }

        void RefreshCombat()
        {
            var e=game.battle;if(e==null||!combatBuilt)return;
            if(game.beat!=null){RefreshCombat5();return;}
            var s=e.s;
            if(target<0||target>=s.enemies.Count||s.enemies[target].hp<=0)target=Math.Max(0,s.enemies.FindIndex(z=>z.hp>0));
            builtRevision=e.Revision;builtTarget=target;
            readout.Refresh(e,target);
            BuildEnemies();BuildHeroStatus();BuildBeatRuler();BuildHud();BuildTray();BuildHand();
            K.Clear(topLayer);BuildTop();
        }

        // ------------------------------------------------------------- fighters
        // Both sides share one structure under the feet: name → HP (+ block badge) → secondary row → status icons.
        void FighterPlate(Transform d,string name,bool highlight,float cx,float bw,int hp,int maxHp,int block,string blockTip)
        {
            float bx=cx-bw/2,by=FeetY+12;
            K.Txt(d,name,bx-50,by,bw+100,28,21,highlight?Art.Bright:Art.Paper,TextAnchor.MiddleCenter,Art.Title,1.6f);
            K.Bar(d,bx,by+30,bw,32,hp/(float)Math.Max(1,maxHp),Art.Hp,hp+"/"+maxHp,19);
            if(block>0)
            {
                var sh=K.Img(d,Art.UI("st_block"),bx-30,by+22,48,48);
                K.Txt(sh.transform,block.ToString(),0,5,48,40,22,Color.white,TextAnchor.MiddleCenter,Art.Title,2);
                Tip.Attach(sh.gameObject,"Đỡ Đòn|"+blockTip);
            }
        }
        void BuildEnemies()
        {
            var s=game.battle.s;
            bool rebuildSprites=enemySprites.Count!=s.enemies.Count;
            if(rebuildSprites){K.Clear(enemiesRoot);enemyRoots.Clear();enemySprites.Clear();spriteTops=new float[s.enemies.Count];}
            int alive=s.enemies.Count(z=>z.hp>0);
            for(int i=0;i<s.enemies.Count;i++)
            {
                var foe=s.enemies[i];var def=data.Enemy(foe.id);
                var feet=EnemyFeet(i,s.enemies.Count);
                float sw=foe.boss?380:def.elite?330:290,sh=foe.boss?330:def.elite?310:280;
                RectTransform root;
                if(rebuildSprites)
                {
                    root=K.Node(enemiesRoot,"enemy"+i,0,0,1920,1080);
                    enemyRoots.Add(root);
                    string artPath=Art.Has(Art.EnemyArt(def.id))||string.IsNullOrEmpty(def.art)?Art.EnemyArt(def.id):Art.EnemyArt(def.art);
                    var spr=Figure(root,Art.Enemy(def),RimOf(artPath),feet.x-sw/2,feet.y-sh,sw,sh+6,Art.EnemyTint(def),EnemyRim);
                    spriteTops[i]=-spr.anchoredPosition.y-spr.sizeDelta.y/2;var tp=spr.GetComponent<Puppet>();if(tp!=null)spriteTops[i]+=tp.topPad; // pose canvases carry empty headroom
                    var pp=spr.GetComponent<Puppet>();if(pp!=null){pp.dir=-1;pp.phase=i*1.7f;}
                    enemySprites.Add(spr);
                    int k=i;
                    var hit=K.Hit(root,feet.x-sw*.35f,feet.y-sh*.9f,sw*.7f,sh*.9f);
                    K.Click(hit.gameObject,()=>{target=k;Sfx.Play("hover",.6f);RefreshCombat();});
                    var shadowImg=K.Img(root,Art.UI("shadow"),feet.x-sw*.36f,feet.y-24,sw*.72f,48,new Color(1,1,1,.8f));shadowImg.name="shadow";shadowImg.transform.SetAsFirstSibling();
                }
                root=enemyRoots[i];
                var dyn=root.Find("dyn");if(dyn!=null)DestroyImmediate(dyn.gameObject);
                var d=K.Node(root,"dyn",0,0,1920,1080);
                bool dead=foe.hp<=0;
                var es=enemySprites[i];
                if(dead&&animating&&es.gameObject.activeSelf){if(es.GetComponent<Dying>()==null)DeathFx(es);}
                else if(!dead||es.GetComponent<Dying>()==null)es.gameObject.SetActive(!dead);
                if(dead){K.Txt(d,"ĐÃ HẠ",feet.x-120,feet.y-120,240,60,34,Art.Muted,TextAnchor.MiddleCenter,Art.Title,2);continue;}
                float top=i<spriteTops.Length&&spriteTops[i]>0?spriteTops[i]:feet.y-sh;
                float iy=Mathf.Max(184,top-80);
                if(game.beat==null){
                var seal=K.Img(d,Art.UI(Art.IntentIcon(foe)),feet.x-38,iy,76,76);
                seal.gameObject.AddComponent<Bob>().amp=4;
                if(foe.damage>0)K.Txt(seal.transform,foe.damage.ToString(),34,42,56,38,32,Color.white,TextAnchor.MiddleCenter,Art.Title,3);
                else if(foe.kind=="poison")K.Txt(seal.transform,"+"+foe.amount,34,42,56,38,28,Art.Green,TextAnchor.MiddleCenter,Art.Title,3);
                else if(foe.kind=="guard")K.Txt(seal.transform,"+"+foe.amount,34,42,56,38,28,Art.BlockBlue,TextAnchor.MiddleCenter,Art.Title,3);
                var beat=K.Img(seal.transform,Art.UI(foe.countdown<=1?"seal_red":"seal_paper"),-16,-10,38,38);
                K.Txt(beat.transform,Math.Max(0,foe.countdown).ToString(),0,0,38,38,22,foe.countdown<=1?Color.white:Art.Ink,TextAnchor.MiddleCenter,Art.Title);
                Tip.Attach(seal.gameObject,foe.intentName+" · còn "+Math.Max(0,foe.countdown)+" Nhịp|"+CombatReadout.Intent(foe)+(foe.adaptation!=""?"\n<color=#A8322A>"+foe.adaptation+"</color>":""));
                if(i<readout.Outcomes.Length&&!string.IsNullOrEmpty(readout.Outcomes[i]))
                    K.Txt(d,readout.Outcomes[i],feet.x-130,iy-26,260,24,15,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
                }
                else
                {
                    // 5-beat frame: a small row of this enemy's hits this turn (full detail on the timeline)
                    var mine=animating?new List<BeatHit>():game.beat.hits.Where(h=>h.enemy==i).ToList(); // hide next turn's intents while the frame plays
                    // review: "N2·6" was cryptic → one seal per hit (icon + damage) with "Nhịp 2" written under it
                    float gap=76,x0=feet.x-(mine.Count-1)*gap/2f;
                    for(int k=0;k<mine.Count;k++)
                    {
                        var h=mine[k];float cx=x0+k*gap;
                        // 04/11 UX: ấn Ý Đồ to 60 px, số sát thương 26 px, chữ Nhịp rõ hơn (trước: ấn 32 px chồng trong ấn đỏ, số 19 px)
                        var sl=K.Img(d,Art.UI(Art.IntentIcon(new Enemy{kind=h.kind,hp=1})),cx-30,iy-22,60,60);
                        if(h.Harms)K.Txt(sl.transform,h.damage.ToString(),30,32,38,30,26,Color.white,TextAnchor.MiddleCenter,Art.Title,2.8f);
                        K.Txt(d,"Nhịp "+h.beat,cx-36,iy+40,72,22,16,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,1.6f);
                        Tip.Attach(sl.gameObject,"Nhịp "+h.beat+" · "+h.name+"|"+(h.Harms?h.damage+" sát thương nếu Nhịp "+h.beat+" không có lá Thủ/Bộ.":h.kind=="guard"?"+"+h.amount+" Đỡ cho địch.":"Né đòn kế của bạn."));
                    }
                }
                // target marker
                bool targeted=i==target&&alive>1;
                var sh0=root.Find("shadow");if(sh0!=null)sh0.GetComponent<Image>().color=targeted?new Color(1f,.25f,.15f,1):new Color(1,1,1,.8f);
                if(targeted)
                {
                    var arrow=K.Img(d,Art.UI("target_arrow"),feet.x-22,feet.y-36,44,44);
                    arrow.rectTransform.localRotation=Quaternion.Euler(0,0,180);
                    arrow.gameObject.AddComponent<Bob>().amp=6;
                }
                float bw=foe.boss?300:s.enemies.Count>2?200:240;
                FighterPlate(d,def.name+(game.beat!=null&&foe.phase>=2?" · DẠNG 2":""),targeted,feet.x,bw,foe.hp,foe.maxHp,foe.block,"Hấp thụ sát thương trước khi mất Sinh lực.");
                float bx=feet.x-bw/2,by=FeetY+12;
                K.Bar(d,bx+16,by+68,bw-32,20,(float)foe.posture/Math.Max(1,foe.maxPosture),Art.Gold,null);
                K.Txt(d,"Thế "+foe.posture+"/"+foe.maxPosture,bx,by+66,bw,24,15,Color.white,TextAnchor.MiddleCenter,Art.Heavy,1.2f);
                var pHit=K.Hit(d,bx,by+66,bw,24);
                Tip.Attach(pHit.gameObject,game.beat!=null?"Thế|Phá Thế về 0 → Thất Thế: đòn kế tiếp của địch bị hủy, mất Đỡ/Né, nhận +30% sát thương đến hết lượt.":"Thế|Phá Thế về 0 → Thất Thế: mất Đỡ/Né, Ý Đồ chậm 1 Nhịp, đòn kế +15% và +1 Kiếm Ý.");
                var st=new List<KeyValuePair<string,string>>();
                if(foe.dodge>0)st.Add(Pair("st_dodge","Né|Né đòn kế tiếp. Chiêu chính xác hoặc nhiều đòn xuyên qua.",""));
                if(foe.flowers>0)st.Add(Pair("st_flower","Hoa Ấn|Mai Hoa chiêu nở ấn thành sát thương thêm.",foe.flowers.ToString()));
                if(foe.opening)st.Add(Pair("st_injury","Sơ Hở|Đòn kế +15% hiệu quả và +1 Kiếm Ý.",""));
                if(foe.reverse>0)st.Add(Pair("st_reverse","Nghịch Khí|Đạt 3: địch mất 10% Sinh lực.",foe.reverse.ToString()));
                StatusRow(d,st,feet.x-st.Count*20,by+96);
            }
        }
        KeyValuePair<string,string> Pair(string icon,string tip,string val){return new KeyValuePair<string,string>(icon,tip+"\u0001"+val);}
        void StatusRow(Transform parent,List<KeyValuePair<string,string>> items,float x,float y)
        {
            for(int i=0;i<items.Count;i++)
            {
                var parts=items[i].Value.Split('\u0001');
                var ic=K.Img(parent,Art.UI(items[i].Key),x+i*40,y,36,36);
                if(parts[1]!="")K.Txt(ic.transform,parts[1],16,18,28,22,17,Color.white,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
                Tip.Attach(ic.gameObject,parts[0]);
            }
        }
        void BuildHeroStatus()
        {
            var s=game.battle.s;
            var old=heroRoot.Find("dyn");if(old!=null)DestroyImmediate(old.gameObject);
            var d=K.Node(heroRoot,"dyn",0,0,1920,1080);
            float bw=280;
            FighterPlate(d,"Lạc Thanh Phong",false,HeroFeet.x,bw,s.hp,game.run.maxHp,s.block,"Hấp thụ sát thương. Hết hạn cuối mỗi chu kỳ.");
            // secondary row: current stance as a small tag (mirrors the enemy's Thế bar)
            float by=FeetY+12;
            if(game.beat==null)
            {
                var tag=K.Img(d,Art.UI("btn_dark",30),HeroFeet.x-70,by+66,140,26,null,true,3f);
                K.Txt(tag.transform,"Tư thế · "+s.stance,0,0,140,26,15,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy);
                Tip.Attach(tag.gameObject,s.stance+" Thế|Tư thế hiện tại. Lá cuối của chuỗi quyết định tư thế kế tiếp.");
            }
            var st=new List<KeyValuePair<string,string>>();
            if(s.dodge>0)st.Add(Pair("st_dodge","Né|Tránh một đòn trực diện. Không tránh độc hay diện rộng.",""));
            if(s.poison>0)st.Add(Pair("st_poison","Nhiễm Độc|Mất Sinh lực cuối mỗi chu kỳ.",s.poison.ToString()));
            if(s.bleed>0)st.Add(Pair("st_bleed","Xuất Huyết|Mất Sinh lực mỗi lần hành động.",s.bleed.ToString()));
            if(s.reverse>0)st.Add(Pair("st_reverse","Khí Nghịch|Đạt 3: -8 Sinh lực và -1 Nội Lực tối đa.",s.reverse+"/3"));
            if(s.injury>0)st.Add(Pair("st_injury","Nội Thương|Mỗi tầng giảm 1 Nội Lực tối đa.",s.injury.ToString()));
            if(s.counter>0)st.Add(Pair("st_counter","Phản Kiếm|Phản "+s.counter+" sát thương khi bị đánh trực diện.",s.counter.ToString()));
            if(s.buff!="")st.Add(Pair("st_buff",s.buff+"|Kiếm Ngộ đang cường hóa chiêu thường kế tiếp.",""));
            if(s.hidden)st.Add(Pair("st_hidden","Ẩn Thế|Chiêu kế +15% Phá Thế, không ghi vào lịch sử nhóm.",""));
            StatusRow(d,st,HeroFeet.x-st.Count*20,by+96);
        }

        // ------------------------------------------------------------- beat timeline
        // One thin strip under the top bar. Enemy intents are pinned on the beat they fire; the beats the
        // chain being built will take are shaded on the same strip, so "who strikes first" is one glance.
        const float TlX=470,TlY=94,TlW=980,TlH=60;
        void BuildBeatRuler()
        {
            K.Clear(beatRoot);
            var e=game.battle;var s=e.s;
            K.Panel(beatRoot,"panel_dark",TlX,TlY,TlW,TlH,new Color(1,1,1,.78f));
            float tx=TlX+150,tw=TlW-190,ty=TlY+42;
            int max=6;
            var m=e.Matched();
            int beats=s.chain.Count==0?0:e.Beats(m);
            K.Txt(beatRoot,beats>0?"Chiêu: "+beats+" Nhịp":"NHỊP",TlX+14,TlY+8,132,44,beats>0?16:18,beats>0?Art.Bright:Art.Gold,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
            K.Rect(beatRoot,tx,ty-2,tw,4,Art.Hex(0x6A6050));
            if(beats>0)
            {
                var band=K.Rect(beatRoot,tx,ty-7,tw*Mathf.Min(1,beats/(float)max),14,new Color(.37f,.83f,.54f,.75f));
                Tip.Attach(K.Hit(beatRoot,tx,TlY,tw*Mathf.Min(1,beats/(float)max),TlH).gameObject,"Chiêu đang ghép|Chiếm "+beats+" Nhịp. Địch có mốc nằm trong vùng xanh sẽ ra đòn trước khi chiêu kết thúc.");
            }
            for(int i=0;i<=max;i++)
            {
                float px=tx+tw*i/max;
                K.Rect(beatRoot,px-1,ty-6,2,12,Art.Hex(0x8A8070));
                K.Txt(beatRoot,i.ToString(),px-12,ty+4,24,16,13,Art.Muted,TextAnchor.MiddleCenter,Art.Heavy);
            }
            var perTick=new Dictionary<int,int>();
            for(int i=0;i<s.enemies.Count;i++)
            {
                var foe=s.enemies[i];if(foe.hp<=0)continue;
                int c=Mathf.Clamp(foe.countdown,0,max);
                int stack;perTick.TryGetValue(c,out stack);perTick[c]=stack+1;
                bool hits=beats>0&&foe.countdown<=beats;
                float mx=tx+tw*c/max-19+stack*30,my=TlY+2;
                if(hits)K.Img(beatRoot,Art.UI("seal_red"),mx-3,my-3,44,44,new Color(1,1,1,.9f));
                var mk=K.Img(beatRoot,Art.UI(Art.IntentIcon(foe)),mx,my,38,38);
                if(foe.damage>0)K.Txt(mk.transform,foe.damage.ToString(),20,18,30,24,19,Color.white,TextAnchor.MiddleCenter,Art.Title,2.2f);
                if(alive(s)>1)K.Txt(mk.transform,(i+1).ToString(),-8,-6,18,18,13,Art.Bright,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
                if(hits)mk.gameObject.AddComponent<Bob>().amp=3;
                Tip.Attach(mk.gameObject,data.Enemy(foe.id).name+"|"+foe.intentName+" sau "+foe.countdown+" Nhịp"+(foe.damage>0?" · "+foe.damage+" sát thương":"")+(hits?"\n<color=#A8322A>Sẽ ra đòn trước khi chiêu đang ghép kết thúc.</color>":""));
            }
        }
        static int alive(Combat s){return s.enemies.Count(z=>z.hp>0);}

        // ------------------------------------------------------------- HUD
        // Left: Nội Lực orb with the Kiếm Ý arc around it and the Kiếm Tâm seal. Bottom corners: draw / discard
        // piles. Right: Xuất Chiêu, Chờ / Biến Thế, then Nhật ký and the settings gear.
        const float OrbCX=196,OrbCY=930,OrbR=78;
        void BuildHud()
        {
            K.Clear(hudRoot);
            var e=game.battle;var s=e.s;
            var orb=K.Img(hudRoot,Art.UI("orb_qi"),OrbCX-OrbR,OrbCY-OrbR,OrbR*2,OrbR*2);
            K.Txt(orb.transform,s.qi+"/"+s.maxQi,0,26,OrbR*2,70,48,Art.TextOnLight,TextAnchor.MiddleCenter,Art.Title);
            K.Txt(orb.transform,"NỘI LỰC",0,90,OrbR*2,26,15,Art.TextOnLight,TextAnchor.MiddleCenter,Art.Heavy);
            Tip.Attach(orb.gameObject,"Nội Lực|Một số chiêu tốn Nội Lực. Điều Tức, Tụ Khí hồi Nội Lực.");
            // Kiếm Ý: six pips on an arc over the orb
            for(int i=0;i<6;i++)
            {
                float ang=Mathf.Deg2Rad*(160-i*28f);
                float px=OrbCX+Mathf.Cos(ang)*(OrbR+22),py=OrbCY-Mathf.Sin(ang)*(OrbR+22);
                K.Img(hudRoot,Art.UI(i<s.yi?"pip_on":"pip_off"),px-14,py-14,28,28);
            }
            K.Txt(hudRoot,"KIẾM Ý "+s.yi+"/6",OrbCX-80,OrbCY-OrbR-62,160,22,15,Art.Gold,TextAnchor.MiddleCenter,Art.Heavy,1.2f);
            var yiHit=K.Hit(hudRoot,OrbCX-OrbR-30,OrbCY-OrbR-64,OrbR*2+60,70);
            Tip.Attach(yiHit.gameObject,"Kiếm Ý|Chiêu khác nhau, Liên Thế, Phá Thế, Phản Kiếm tạo Kiếm Ý. Đủ 6 → 1 Kiếm Tâm.");
            // Kiếm Tâm seal, labelled so it is not a mystery orb
            float hx=OrbCX+OrbR+10,hy=OrbCY+6;
            var heart=K.Img(hudRoot,Art.UI(s.heart>0?"orb_heart":"seal_dark"),hx,hy,58,58,s.heart>0?Color.white:new Color(1,1,1,.7f));
            K.Txt(heart.transform,s.heart>0?s.heart.ToString():"",0,0,58,58,24,Art.TextOnLight,TextAnchor.MiddleCenter,Art.Title,1.5f);
            K.Txt(hudRoot,"Kiếm Tâm",hx-16,hy+58,90,20,13,s.heart>0?Art.Bright:Art.Muted,TextAnchor.MiddleCenter,Art.Heavy,1.2f);
            Tip.Attach(heart.gameObject,"Kiếm Tâm ("+s.heart+")|Nhận khi Kiếm Ý đủ 6. Dùng để chọn một Kiếm Ngộ cho chiêu thường kế tiếp, hoặc thi triển Tuyệt Học.");
            if(s.heart>0&&s.buff=="")
            {
                string[] names={"Nhất Niệm","Vô Ngã","Minh Kiếm"};
                string[] tips={"-1 Nhịp cho chiêu thường kế tiếp (tối thiểu 1).","Giảm tối đa 2 Nội Lực cho chiêu thường kế tiếp.","+20% sát thương và Phá Thế cho chiêu thường kế tiếp."};
                for(int i=0;i<3;i++)
                {
                    string n=names[i];
                    var bb=K.Button(hudRoot,n,28+i*150,712,142,44,Btn.Gold,()=>{if(game.battle.Empower(n)){Sfx.Play("coin");FloatText(new Vector2(HeroFeet.x,HeroFeet.y-440),n,Art.Bright,44);RefreshCombat();}},true,18);
                    Tip.Attach(bb.gameObject,n+"|"+tips[i]);
                }
            }
            // draw / discard piles in the two bottom corners
            var draw=K.Img(hudRoot,Art.UI("card_back"),28,SafeB-82,58,82,null,false,1,true);
            K.Txt(draw.transform,s.draw.Count.ToString(),0,22,58,38,28,Color.white,TextAnchor.MiddleCenter,Art.Title,2);
            Tip.Attach(draw.gameObject,"Chồng rút|"+s.draw.Count+" thẻ. Khi địch hành động, rút bù tới 7.");
            var disc=K.Img(hudRoot,Art.UI("card_back"),1920-28-58,SafeB-82,58,82,new Color(.6f,.6f,.6f),false,1,true);
            K.Txt(disc.transform,s.discard.Count.ToString(),0,22,58,38,28,Color.white,TextAnchor.MiddleCenter,Art.Title,2);
            Tip.Attach(disc.gameObject,"Chồng bỏ|"+s.discard.Count+" thẻ. Trộn lại khi chồng rút hết.");
            // action buttons
            const float ax=1558,aw=264;
            string error=e.Error(target);
            bool canExec=s.chain.Count>0&&error=="";
            var exec=K.Button(hudRoot,"XUẤT CHIÊU",ax,812,aw,84,Btn.Red,Execute,canExec&&!animating,34);
            if(canExec){exec.gameObject.AddComponent<Pulse>();}
            Tip.Attach(exec.gameObject,"Xuất chiêu (Enter)|"+(error!=""?error:"Thực hiện chuỗi đang ghép vào mục tiêu."));
            var wait=K.Button(hudRoot,"Chờ 1 Nhịp",ax,904,aw/2-4,48,Btn.Dark,Wait,!animating,18);
            Tip.Attach(wait.gameObject,"Chờ (W)|Bỏ chuỗi, để thời gian trôi 1 Nhịp.");
            var swap=K.Button(hudRoot,"Biến Thế",ax+aw/2+4,904,aw/2-4,48,Btn.Jade,Swap,s.swap>0&&s.chain.Count>=1&&s.chain.Count<=2&&!animating,18);
            Tip.Attach(swap.gameObject,"Biến Thế (Q)|Đổi 1–2 lá đang chọn lấy lá mới, 0 Nhịp. Hồi lại khi địch hành động.");
            var log=K.Button(hudRoot,"Nhật ký",ax,962,aw-62,40,Btn.Dark,()=>OpenOverlay("log"),true,15);
            Tip.Attach(log.gameObject,"Nhật ký chiến đấu|Xem lại mọi đòn đã ra trong trận.");
            K.IconButton(hudRoot,Art.UI("ic_gear"),ax+aw-54,958,48,()=>OpenOverlay("settings"),"Cài đặt|Chú giải lá bài, âm thanh, về Menu.");
        }

        // ------------------------------------------------------------- combo strip
        // A slim strip right above the hand. Empty slots are thin outlines; chosen cards show as mini cards
        // (hover = full peek). The name/effect of the chain sits to the right of the slots.
        const float TrayX=560,TrayW=800,TrayY=706,TrayH=92;
        int trayShiftFrom=-1;
        RectTransform dropGlow;
        bool OverTray(Vector2 p){return p.y<TrayY+TrayH+14&&p.y>TlY+TlH;}
        void ShowDrop(bool on,bool over)
        {
            if(!on){if(dropGlow)Destroy(dropGlow.gameObject);dropGlow=null;return;}
            if(dropGlow==null)
            {
                dropGlow=K.Node(handRoot.parent,"drop",0,0,1920,1080);
                dropGlow.SetSiblingIndex(trayRoot.GetSiblingIndex());
            }
            K.Clear(dropGlow);
            var col=over?new Color(1f,.79f,.24f,.95f):new Color(1f,.95f,.8f,.45f);
            K.Img(dropGlow,Art.UI("card_glow"),TrayX-30,TrayY-30,TrayW+60,TrayH+60,new Color(col.r,col.g,col.b,over?.9f:.4f));
            SlotOutline(dropGlow,TrayX-4,TrayY-4,TrayW+8,TrayH+8,col);
            K.Txt(dropGlow,over?"Thả để chọn":"Kéo lá vào đây",TrayX,TrayY-30,TrayW,26,16,col,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
        }
        void SlotOutline(Transform p,float x,float y,float w,float h,Color c)
        {
            K.Rect(p,x,y,w,2,c);K.Rect(p,x,y+h-2,w,2,c);K.Rect(p,x,y,2,h,c);K.Rect(p,x+w-2,y,2,h,c);
        }
        void BuildTray()
        {
            K.Clear(trayRoot);
            var e=game.battle;var s=e.s;
            float x=TrayX,w=TrayW,y=TrayY,h=TrayH;
            bool empty=s.chain.Count==0;
            K.Panel(trayRoot,"panel_paper",x,y,w,h,new Color(1,1,1,empty?.6f:.95f));
            float cw=58,ch=80,gap=8,sx=x+12,sy=y+6;
            for(int i=0;i<5;i++)
            {
                float cx=sx+i*(cw+gap);
                if(i<s.chain.Count)
                {
                    var c=s.chain[i];
                    var cv=MiniCard(trayRoot,c,cx,sy,cw,ch);
                    var hit=K.Hit(cv,0,0,cw,ch);
                    AttachPeek(hit.gameObject,cv,c);
                    int idx=i;
                    K.Click(hit.gameObject,()=>{HidePeek();Tip.Hide();if(animating)return;if(game.battle.RemoveAt(idx)){Sfx.Play("card");trayShiftFrom=idx;RefreshCombat();}});
                    // cards behind a removed one slide back into place, one after another
                    if(trayShiftFrom>=0&&i>=trayShiftFrom)
                    {
                        Vector2 home=cv.anchoredPosition;
                        cv.anchoredPosition=home+new Vector2(cw+gap,0);
                        Tw.Move(cv,home,.18f,null,.06f*(i-trayShiftFrom));
                    }
                }
                else
                {
                    var col=new Color(.35f,.27f,.16f,.45f);
                    SlotOutline(trayRoot,cx,sy,cw,ch,col);
                    K.Txt(trayRoot,(i+1).ToString(),cx,sy,cw,ch,22,col,TextAnchor.MiddleCenter,Art.Title);
                }
            }
            trayShiftFrom=-1;
            float tx=sx+5*(cw+gap)+8,tw=x+w-tx-14;
            if(empty)
            {
                bool showHint=false;try{showHint=PlayerPrefs.GetInt("trayHint",0)<=3;}catch{}
                string hint=readout.Summary!=""?readout.Summary:showHint?"Chọn thẻ theo thứ tự để ghép kiếm chiêu · Tab: Kiếm Phổ":"";
                if(hint!="")K.Txt(trayRoot,hint,tx,y+8,tw,h-16,16,Art.TextOnDark,TextAnchor.MiddleLeft,Art.Light);
                return;
            }
            var m=e.Matched();
            string error=e.Error(target);
            string title,sub;Color tc=Art.TextOnDark;
            if(m!=null)
            {
                int cost=e.Cost(m);
                var imps=s.chain.Select(c=>c.id).Distinct().Select(id=>data.Card(id)).Where(cd=>cd.imprint!="").Select(cd=>cd.name+": "+cd.imprint.ToLower()).ToList();
                title=m.name;sub=(m.ultimate?"TUYỆT HỌC · ":"")+e.Beats(m)+" Nhịp · "+cost+" Nội Lực · "+MoveText(m)+(imps.Count>0?"\n<color=#7A4A10>Ấn · "+string.Join(" · ",imps)+"</color>":"");
                tc=m.ultimate?Art.Purple:Art.Red;
            }
            else if(s.chain.Count==1)
            {
                var c0=s.chain[0];var d=data.Card(c0.id);title="Tán Thức · "+d.name;sub=e.Beats(null)+" Nhịp · "+d.keyword+" · "+StripColor(c0.upgraded&&d.textUp!=""?d.textUp:d.text);
            }
            else{title="Chuỗi chưa thành chiêu";sub="";tc=Art.Muted;}
            var tt=K.Title(trayRoot,title,tx,y+6,tw,30,24,tc,TextAnchor.MiddleLeft);tt.resizeTextForBestFit=true;tt.resizeTextMaxSize=24;tt.resizeTextMinSize=14;
            var follow=e.Available().Where(z=>e.Matches(z,true)&&z.slots.Length>s.chain.Count).Take(3)
                .Select(z=>z.name+": "+string.Join("/",z.slots[s.chain.Count].Split('|').Select(id=>data.Card(id).name))).ToList();
            string line=error!=""&&s.chain.Count>1&&m==null&&follow.Count==0?error:sub;
            if(m==null&&follow.Count>0)line="Nối tiếp → "+string.Join("  ·  ",follow);
            if(error!=""&&m!=null)line="<color=#A8322A>"+error+"</color>";
            var lt=K.Txt(trayRoot,line,tx,y+36,tw,h-40,15,Art.TextOnDark,TextAnchor.UpperLeft,Art.Light);lt.resizeTextForBestFit=true;lt.resizeTextMaxSize=15;lt.resizeTextMinSize=10;
            // aura legend + forecast sit on one slim row just above the strip
            float ly=y-28;
            float lx=x+4;
            for(int i=0;i<4;i++)
            {
                float ix=lx+i*100;
                K.Rect(trayRoot,ix,ly+5,16,16,Art.Ink);K.Rect(trayRoot,ix+2,ly+7,12,12,ComboAura[i]);
                K.Txt(trayRoot,i==0?"thành chiêu":"+"+i+" lá nữa",ix+20,ly,80,26,13,Art.Paper,TextAnchor.MiddleLeft,Art.Heavy,1.2f);
            }
            if(readout.Summary!="")K.Txt(trayRoot,readout.Summary,x+410,ly,w-410,26,15,readout.Summary.StartsWith("NGUY")?Art.Hex(0xFF8070):Art.Paper,TextAnchor.MiddleRight,Art.Heavy,1.2f);
        }
        // Small card face for the combo strip: frame colour, art/glyph and name only.
        RectTransform MiniCard(Transform parent,Card c,float x,float y,float w,float h)
        {
            var d=data.Card(c.id);
            var root=K.Node(parent,"mini:"+c.id,x,y,w,h);
            K.Rect(root,0,0,w,h,Art.GroupColor(d.group));
            var artSpr=Art.Get("Cards/card_"+c.id);
            if(artSpr!=null)
            {
                // crop-to-fill inside a mask so the art keeps its own aspect ratio in any slot size
                float bw=w-8,bh=h-40,ar=artSpr.rect.width/artSpr.rect.height;
                var win=K.Node(root,"artwin",4,18,bw,bh);win.gameObject.AddComponent<RectMask2D>();
                float iw=bw,ih=bw/ar;
                if(ih<bh){ih=bh;iw=bh*ar;}
                // keep the hero's upper body in view when the slot is much wider than the art
                float oy=ih>bh?-(ih-bh)*.3f:0;
                K.Img(win,artSpr,(bw-iw)/2,oy,iw,ih);
            }
            else
            {
                string glyph=d.group=="Bộ"?"st_dodge":d.group=="Thủ"?"st_block":d.group=="Khí"?"st_buff":"intent_attack";
                K.Img(root,Art.UI(glyph),w/2-17,22,34,34,new Color(1,1,1,.9f));
            }
            SlotOutline(root,0,0,w,h,Art.Ink);
            var nm=K.Txt(root,d.name+(c.upgraded?"+":""),2,h-22,w-4,20,12,Color.white,TextAnchor.MiddleCenter,Art.Heavy,1.4f);
            nm.resizeTextForBestFit=true;nm.resizeTextMaxSize=12;nm.resizeTextMinSize=8;
            return root;
        }

        // ------------------------------------------------------------- hand
        const float HandL=350,HandR=1540;
        void BuildHand()
        {
            K.Clear(handRoot);
            var e=game.battle;var s=e.s;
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
                int steps=e.StepsAfter(c);
                var holder=K.Node(handRoot,"slot"+i,x,y,cw,ch);
                holder.localRotation=Quaternion.Euler(0,0,-t*5);
                var card=steps>=0?CardView(holder,c,0,0,cw,ch,false,false,ComboAura[Mathf.Min(3,steps)],ComboBadge[Mathf.Min(3,steps)],true)
                    :CardView(holder,c,0,0,cw,ch,false,s.chain.Count>0&&s.chain.Count<5&&!e.CanContinue(c),null,null,true);
                var hit=K.Hit(holder,0,0,cw,ch);
                var hov=hit.gameObject.AddComponent<Hover>();
                Vector2 home=holder.anchoredPosition;
                bool dragging=false;
                hov.enter=()=>{if(!holder||dragging||dragCard>=0)return;holder.SetAsLastSibling();holder.localRotation=Quaternion.identity;Tw.Move(holder,home+new Vector2(0,lift),.1f);holder.localScale=new Vector3(hoverScale,hoverScale,1);Sfx.Play("hover",.3f);};
                hov.exit=()=>{if(!holder||dragging)return;holder.localRotation=Quaternion.Euler(0,0,-t*5);Tw.Move(holder,home,.1f);holder.localScale=Vector3.one;};
                AttachPeek(hit.gameObject,holder,c);
                // click OR drag the card up into the combo strip to pick it
                var dh=hit.gameObject.AddComponent<DragHandle>();
                dh.onClick=()=>{HidePeek();SelectCard(k,holder);};
                dh.onBegin=()=>{
                    if(animating||s.chain.Count>=5){return;}
                    dragging=true;dragCard=k;HidePeek();Tip.Hide();
                    holder.SetAsLastSibling();holder.localRotation=Quaternion.identity;holder.localScale=new Vector3(1.05f,1.05f,1);
                    var cg=holder.gameObject.GetComponent<CanvasGroup>()??holder.gameObject.AddComponent<CanvasGroup>();cg.blocksRaycasts=false;cg.alpha=.92f;
                    ShowDrop(true,false);Sfx.Play("card",.5f);
                };
                dh.onDrag=()=>{
                    if(!dragging||!holder)return;
                    var p=PointerStage();
                    holder.anchoredPosition=new Vector2(p.x,-p.y);
                    ShowDrop(true,OverTray(p));
                };
                dh.onEnd=()=>{
                    if(!dragging)return;
                    dragging=false;dragCard=-1;ShowDrop(false,false);
                    if(!holder)return;
                    var cg=holder.gameObject.GetComponent<CanvasGroup>();if(cg){cg.blocksRaycasts=true;cg.alpha=1;}
                    if(OverTray(PointerStage())){HidePeek();SelectCard(k,holder);return;}
                    holder.localScale=Vector3.one;holder.localRotation=Quaternion.Euler(0,0,-t*5);Tw.Move(holder,home,.15f);
                };
            }
        }
        string CardTip(Card c)
        {
            var e=game.battle;var d=data.Card(c.id);
            var uses=e.Available().Where(m=>m.slots.Any(sl=>sl.Split('|').Contains(c.id))).Select(m=>m.name).Take(4).ToList();
            return d.name+"|"+(uses.Count>0?"Có trong: "+string.Join(", ",uses):"Chưa có chiêu đã học dùng lá này.")+(e.CanContinue(c)?"\n<color=#3E7A5E>Nối được chuỗi hiện tại.</color>":"");
        }
        void SelectCard(int index,RectTransform from)
        {
            if(animating)return;
            var e=game.battle;
            if(e.s.chain.Count>=5){FloatText(new Vector2(960,560),"Tối đa 5 lá",Art.Paper,34);return;}
            e.Select(index);Sfx.Play("card");
            Tip.Hide();
            RefreshCombat();
        }
        void CycleTarget(int dir)
        {
            var s=game.battle.s;int n=s.enemies.Count;
            for(int k=1;k<=n;k++){int j=((target+dir*k)%n+n)%n;if(s.enemies[j].hp>0){target=j;break;}}
            RefreshCombat();
        }

        // ------------------------------------------------------------- actions + juice
        void Execute()
        {
            if(game.screen!="combat"||animating)return;
            var e=game.battle;
            string err=e.Error(target);
            if(e.s.chain.Count==0||err!=""){if(err!="")FloatText(new Vector2(960,520),err.Length>40?"Chưa xuất chiêu được":err,Art.Hex(0xFF9080),30);return;}
            var m=e.Matched();
            bool heavy=m!=null&&(m.ultimate||m.damage>=25);
            bool defensive=m!=null?(m.group=="Thủ"||m.group=="Phản"):data.Card(e.s.chain[0].id).group=="Thủ";
            Resolve(()=>game.battle.Execute(target),true,heavy,defensive,m!=null?m.name:null);
        }
        void Wait(){if(game.screen=="combat"&&!animating)Resolve(()=>{game.battle.Wait();return true;},false,false,false,null);}
        void Swap(){if(game.screen=="combat"&&!animating&&game.battle.Swap()){Sfx.Play("draw");RefreshCombat();}}
        void UsePotion(int i){if(game.screen=="combat"&&!animating&&game.run.potions[i]>0)Resolve(()=>game.battle.Potion(i),false,false,true,null);}

        void Resolve(Func<bool> action,bool attack,bool heavy,bool defensive,string moveName)
        {
            var s=game.battle.s;
            int hp=s.hp,block=s.block,dodge=s.dodge;
            int tgt=target;
            int[] oldHp=s.enemies.Select(z=>z.hp).ToArray();
            int[] oldIntent=s.enemies.Select(z=>z.intentIndex).ToArray();
            int[] oldBlock=s.enemies.Select(z=>z.block).ToArray();
            if(!action())return;
            var after=game.battle.s;
            animating=true;
            float t0=0;
            if(moveName!=null)Banner(moveName,Art.Bright,.45f);
            if(attack&&!defensive)
            {
                Tw.Lunge(heroSprite,new Vector2(120,0),.42f);
                t0=.14f;
            }
            else if(defensive){Sfx.Play("block");Tw.Scale(heroSprite,1.06f,1f,.3f);}
            // hits on enemies
            for(int i=0;i<after.enemies.Count&&i<oldHp.Length;i++)
            {
                int dmg=Math.Max(0,oldHp[i]-after.enemies[i].hp);
                int idx=i;var feet=EnemyFeet(i,after.enemies.Count);
                if(dmg>0)
                {
                    Tw.After(t0,()=>{
                        Sfx.Play(heavy?"heavy":"slash");
                        if(idx<enemySprites.Count){Tw.Shake(enemySprites[idx],heavy?26:16,.35f);}
                        var fx=K.Img(fxLayer,Art.UI("fx_slash"),feet.x-200,feet.y-330,400,200,Art.Cream);
                        fx.rectTransform.localRotation=Quaternion.Euler(0,0,UnityEngine.Random.Range(-35,15));
                        var g=fx.gameObject.AddComponent<CanvasGroup>();Tw.Scale(fx.transform,.6f,1.15f,.2f);Tw.Fade(g,1,0,.35f,.05f,()=>{if(fx)Destroy(fx.gameObject);});
                        FloatText(new Vector2(feet.x+UnityEngine.Random.Range(-40,40),feet.y-300),dmg.ToString(),heavy?Art.Bright:Color.white,heavy?78:62);
                        if(heavy){Tw.Shake(screenLayer,14,.3f);}
                    });
                }
                else if(attack&&i==tgt&&oldBlock[i]>after.enemies[i].block&&after.enemies[i].hp>0)
                    Tw.After(t0,()=>{Sfx.Play("block");FloatText(new Vector2(feet.x,feet.y-300),"Đỡ",Art.BlockBlue,44);});
                if(oldHp[i]>0&&after.enemies[i].hp<=0)Tw.After(t0+.25f,()=>{Sfx.Play("heavy",.7f,.7f);});
            }
            // enemies that acted lunge at the hero
            float t1=t0+.32f;
            bool anyActed=false;
            for(int i=0;i<after.enemies.Count&&i<oldIntent.Length;i++)
            {
                if(after.enemies[i].intentIndex!=oldIntent[i]&&oldHp[i]>0&&i<enemySprites.Count)
                {
                    anyActed=true;int idx=i;
                    Tw.After(t1+i*.12f,()=>{if(idx<enemySprites.Count)Tw.Lunge(enemySprites[idx],new Vector2(-110,0),.4f);});
                }
            }
            int lost=Math.Max(0,hp-after.hp);
            if(lost>0)
                Tw.After(anyActed?t1+.15f:t0,()=>{Sfx.Play("hurt");Tw.Shake(heroSprite,20,.35f);Tw.Shake(screenLayer,10,.25f);Flash(new Color(.6f,0,0,.28f));FloatText(new Vector2(HeroFeet.x,HeroFeet.y-320),"-"+lost,Art.Hex(0xFF6A5A),64);});
            else if(dodge>after.dodge)
                Tw.After(t1+.15f,()=>{Sfx.Play("hover",1,1.6f);FloatText(new Vector2(HeroFeet.x,HeroFeet.y-320),"NÉ!",Art.Green,56);Tw.Lunge(heroSprite,new Vector2(-60,0),.3f);});
            else if(after.block>block)
                Tw.After(t0,()=>FloatText(new Vector2(HeroFeet.x-120,HeroFeet.y-260),"+"+(after.block-block)+" Đỡ",Art.BlockBlue,44));
            float total=Mathf.Max(.35f,(anyActed?t1+.5f:t0+.4f));
            screenLocked=true;
            Tw.After(total,()=>{
                animating=false;
                game.CheckCombat();
                if(game.screen!="combat")
                {
                    bool win=game.screen=="reward"||(game.screen=="end"&&game.run.hp>0);
                    if(win){Sfx.Play("win");Banner("THẮNG TRẬN",Art.Bright,.8f);}
                    else{Banner("KIẾM CHƯA TẬN Ý",Art.Hex(0xFF7060),.9f);}
                    Tw.After(1.1f,()=>{screenLocked=false;Dirty();});
                }
                else{screenLocked=false;RefreshCombat();}
            });
            RefreshCombat();
        }
    }

    // Idle breathing for characters.
    public class Breathe:MonoBehaviour
    {
        public float phase;float baseY;bool init;
        void Update()
        {
            var rt=(RectTransform)transform;
            float s=1+Mathf.Sin(Time.time*1.8f+phase)*.012f;
            rt.localScale=new Vector3(1,s,1);
        }
    }
    public class Bob:MonoBehaviour
    {
        public float amp=5;Vector2 home;bool init;float ph;
        void Start(){home=((RectTransform)transform).anchoredPosition;init=true;ph=UnityEngine.Random.value*6;}
        void Update(){if(!init)return;((RectTransform)transform).anchoredPosition=home+new Vector2(0,Mathf.Sin(Time.time*2.6f+ph)*amp);}
    }
    public class Pulse:MonoBehaviour
    {
        Image img;void Start(){img=GetComponent<Image>();}
        void Update(){if(img)img.color=Color.Lerp(Color.white,new Color(1.25f,1.1f,.9f),(Mathf.Sin(Time.time*4)+1)*.5f);}
    }
}

// ===== animation layer (was UI/Anim.cs; merged so a fresh file can't miss Unity's first compile pass) =====
namespace HoaSon.UI
{
    // Extra motion layer (all procedural, no new art):
    //  · ambient particles per chapter (embers, spores, blood sparks, mist, dark wisps) + slow background drift
    //  · hit flash on whoever takes damage, spark bursts, block ring, dodge afterimage
    //  · enemy death: tilt, sink, fade with an ink burst
    //  · kiếm pháp gold burst, Thất Thế shatter, boss intro, victory coin shower
    //  · hand is dealt from the draw pile each turn, cards pop when laid on the timeline
    public partial class GameUI
    {
        // ---------------------------------------------------------------- procedural sprites
        static Sprite dotSpr,ringSpr;static int fxVer=-1;
        // chế độ Pixel: các hình sinh bằng code được làm thô theo ô; đổi chế độ thì vẽ lại
        static void FxSync(){if(fxVer==Pix.Version)return;fxVer=Pix.Version;dotSpr=ringSpr=null;petalSpr=blossomSpr=streakSpr=null;}
        static Sprite PixSprite(Texture2D tex,int cw,int ch,int levels=3)
        {
            if(Pix.On)tex=Pix.Crunch(tex,cw,ch,levels);
            return Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100);
        }
        public static Sprite Dot(){FxSync();if(dotSpr==null)dotSpr=MakeRadial(64,r=>{float a=Mathf.Clamp01(1-r);return a*a;},10);return dotSpr;}
        public static Sprite Ring(){FxSync();if(ringSpr==null)ringSpr=MakeRadial(128,r=>Mathf.Exp(-Mathf.Pow((r-.82f)/.07f,2)),44);return ringSpr;}
        static Sprite MakeRadial(int n,Func<float,float> alpha,int cells=16)
        {
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;
            var px=new Color32[n*n];float c=(n-1)/2f;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){float r=Mathf.Sqrt((x-c)*(x-c)+(y-c)*(y-c))/c;px[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*Mathf.Clamp01(r>1?0:alpha(r))));}
            tex.SetPixels32(px);tex.Apply();
            return PixSprite(tex,cells,cells);
        }

        // ---------------------------------------------------------------- ambient
        void AddAmbient(Transform parent,int chapter,bool menu=false)
        {
            if(!Settings.Particles)return;
            var root=K.Node(parent,"ambient",0,0,1920,1080);
            var amb=root.gameObject.AddComponent<Ambient>();
            if(menu)
            {
                amb.Setup(Art.Hex(0xFFB060),18,new Vector2(-6,-28),3,8,.6f,22);
                var pr=K.Node(parent,"petals",0,0,1920,1080).gameObject.AddComponent<Ambient>();pr.UsePetals(Petal());pr.Setup(Color.white,22,new Vector2(45,70),18,30,.85f,40); // Hoa Sơn plum petals drifting down
                return;
            }
            switch(Mathf.Clamp(chapter,0,4))
            {
                case 0:amb.Setup(Art.Hex(0xFFC870),26,new Vector2(4,-22),3,8,.7f,26);break;        // lantern embers / fireflies
                case 1:amb.Setup(Art.Hex(0x9BE07A),30,new Vector2(10,-12),6,14,.38f,30);break;     // poison spores
                case 2:amb.Setup(Art.Hex(0xFF5A3A),34,new Vector2(-8,-46),2.5f,7,.8f,14);break;    // blood sparks
                case 3:amb.Setup(Art.Hex(0xD8DCE0),16,new Vector2(34,-3),40,110,.10f,8);break;     // drifting mist
                default:amb.Setup(Art.Hex(0xB070FF),26,new Vector2(0,-30),7,18,.42f,24);break;     // dark wisps
            }
        }

        // ---------------------------------------------------------------- hit feedback
        void HitTint(RectTransform wrap,Color c,float dur=.28f)
        {
            if(wrap==null)return;
            var mem=wrap.GetComponent<TintMem>()??wrap.gameObject.AddComponent<TintMem>();
            mem.Kick(c,dur);
        }
        void Burst(Vector2 at,Color c,int n,float speed,float size,float dur=.55f,float gravity=260)
        {
            for(int i=0;i<n;i++)
            {
                float sz=size*UnityEngine.Random.Range(.6f,1.3f);
                var img=K.Img(fxLayer,Dot(),at.x-sz/2,at.y-sz/2,sz,sz,c);
                var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
                float ang=UnityEngine.Random.Range(0f,Mathf.PI*2),sp=speed*UnityEngine.Random.Range(.5f,1.1f);
                Vector2 dir=new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*sp;
                float d=dur*UnityEngine.Random.Range(.8f,1.2f);
                Tw.Run(d,k=>{if(!rt)return;float e=Tw.OutCubic(k);rt.anchoredPosition=p0+dir*e+new Vector2(0,-gravity*k*k);var col=c;col.a=c.a*(1-k);img.color=col;float s=1-k*.5f;rt.localScale=new Vector3(s,s,1);},()=>{if(rt)Destroy(rt.gameObject);});
            }
        }
        void RingFx(Vector2 at,Color c,float size,float dur=.45f)
        {
            var img=K.Img(fxLayer,Ring(),at.x-size/2,at.y-size/2,size,size,c);var rt=img.rectTransform;
            Tw.Run(dur,k=>{if(!rt)return;float s=Mathf.Lerp(.25f,1.25f,Tw.OutCubic(k));rt.localScale=new Vector3(s,s,1);var col=c;col.a=c.a*(1-k);img.color=col;},()=>{if(rt)Destroy(rt.gameObject);});
        }
        void Afterimage(RectTransform spr,Vector2 drift,Color c)
        {
            if(spr==null)return;
            var go=Instantiate(spr.gameObject,spr.parent);var rt=(RectTransform)go.transform;
            foreach(var b in go.GetComponents<MonoBehaviour>())Destroy(b);
            rt.SetSiblingIndex(spr.GetSiblingIndex());
            foreach(var im in go.GetComponentsInChildren<Image>()){im.color=c;im.raycastTarget=false;}
            var cg=go.AddComponent<CanvasGroup>();cg.blocksRaycasts=false;Vector2 p0=rt.anchoredPosition;
            Tw.Run(.45f,k=>{if(!rt)return;rt.anchoredPosition=p0+drift*Tw.OutCubic(k);cg.alpha=.7f*(1-k);},()=>{if(rt)Destroy(go);});
        }
        Vector2 SpriteCenter(RectTransform spr)
        {
            if(spr==null)return new Vector2(960,400);
            var p=spr.anchoredPosition;var pp=spr.GetComponent<Puppet>();return new Vector2(p.x,-p.y+(pp!=null?pp.centerShift:0));
        }

        // ---------------------------------------------------------------- death
        void DeathFx(RectTransform spr)
        {
            if(spr==null)return;
            var dy=spr.gameObject.AddComponent<Dying>();var hp0=spr.GetComponent<Puppet>();dy.home=hp0!=null?hp0.home:spr.anchoredPosition;if(hp0!=null)hp0.dashId++;
            var cg=spr.GetComponent<CanvasGroup>()??spr.gameObject.AddComponent<CanvasGroup>();
            var c=SpriteCenter(spr);
            Burst(c,new Color(.12f,.08f,.08f,.9f),22,220,22,.8f,120);
            PixAt("poof",new Vector2(c.x,FeetY),false,.1f);
            Burst(c,Art.Hex(0xFF6A4A,.9f),10,180,10,.6f,200);
            HitTint(spr,new Color(1f,.35f,.3f),.5f);
            Sfx.Play("heavy",.6f,.6f);
            Tw.Run(.85f,k=>{
                if(!spr||dy.cancel)return;
                spr.anchoredPosition=dy.home+new Vector2(0,-50*Tw.InOut(k));
                cg.alpha=1-Tw.InOut(Mathf.Clamp01((k-.15f)/.85f));
            },()=>{if(spr&&!dy.cancel)spr.gameObject.SetActive(false);},.12f);
        }
        void Revive(RectTransform spr)
        {
            if(spr==null)return;
            var dy=spr.GetComponent<Dying>();
            if(dy!=null){dy.cancel=true;spr.anchoredPosition=dy.home;Destroy(dy);}
            spr.localRotation=Quaternion.identity;
            var cg=spr.GetComponent<CanvasGroup>();if(cg!=null)cg.alpha=1;
            spr.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- big moments
        void MoveBurst()
        {
            var c=SpriteCenter(heroSprite);
            RingFx(c,new Color(1f,.45f,.65f,.9f),520,.55f);
            RingFx(c,new Color(1f,.84f,.89f,.8f),300,.4f);
            Burst(c,new Color(1f,.6f,.75f),20,380,12,.7f,80);
            HitTint(heroSprite,new Color(1f,.8f,.88f),.45f);
        }
        void ShatterFx(int j)
        {
            if(j<0||j>=enemySprites.Count||!enemySprites[j])return;
            var c=SpriteCenter(enemySprites[j]);
            RingFx(c,Art.Hex(0xFFC040,.85f),420,.4f);
            for(int i=0;i<14;i++)
            {
                var img=K.Rect(fxLayer,c.x-4,c.y-14,8,28,Art.Hex(0xFFD36A));var rt=img.rectTransform;
                Vector2 p0=rt.anchoredPosition;float ang=UnityEngine.Random.Range(0f,Mathf.PI*2),sp=UnityEngine.Random.Range(160f,320f);
                Vector2 dir=new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*sp;float spin=UnityEngine.Random.Range(-540f,540f);
                Tw.Run(.6f,k=>{if(!rt)return;rt.anchoredPosition=p0+dir*Tw.OutCubic(k)+new Vector2(0,-220*k*k);rt.localRotation=Quaternion.Euler(0,0,spin*k);img.color=new Color(1f,.83f,.42f,1-k);},()=>{if(rt)Destroy(rt.gameObject);});
            }
        }
        void BossIntro()
        {
            if(qaStill)return;
            var s=game.battle.s;int j=s.enemies.FindIndex(e=>e.boss);if(j<0)return;
            string name=data.Enemy(s.enemies[j].id).name;
            Tw.After(.15f,()=>{
                Flash(new Color(0,0,0,.6f),.9f);Sfx.Play("heavy",1f,.55f);Tw.Shake(screenLayer,14,.45f);
                if(j<enemySprites.Count&&enemySprites[j]){Tw.Scale(enemySprites[j],1.35f,1f,.7f);HitTint(enemySprites[j],new Color(.25f,.2f,.25f),.9f);RingFx(SpriteCenter(enemySprites[j]),Art.Hex(0xFF5A3A,.8f),560,.7f);}
                Banner(name,Art.Hex(0xFF7060),.9f);
                FloatText(new Vector2(960,610),"THỦ LĨNH",Art.Gold,34,30);
            });
        }
        void CoinShower()
        {
            for(int i=0;i<36;i++)
            {
                float x=UnityEngine.Random.Range(1080f,1760f),sz=UnityEngine.Random.Range(14f,24f);
                var img=K.Img(fxLayer,Dot(),x,-30,sz,sz,Art.Hex(0xFFD36A));var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
                float dx=UnityEngine.Random.Range(-120f,120f),fall=UnityEngine.Random.Range(700f,1000f),d=UnityEngine.Random.Range(.9f,1.4f);
                Tw.Run(d,k=>{if(!rt)return;rt.anchoredPosition=p0+new Vector2(dx*k,-fall*k*k);float w=Mathf.Abs(Mathf.Cos(k*18));rt.localScale=new Vector3(.3f+.7f*w,1,1);img.color=new Color(1f,.83f,.42f,k<.8f?1:(1-k)*5);},()=>{if(rt)Destroy(rt.gameObject);},i*.025f);
            }
        }

        // ---------------------------------------------------------------- cards
        BeatEngine dealBeat;int dealTurn=-1;bool dealing,qaStill;
        readonly HashSet<Card> placedSeen=new HashSet<Card>();
        void UpdateDealFlag()
        {
            var b=game.beat;
            dealing=b!=null&&(b!=dealBeat||b.turn!=dealTurn);
            if(qaStill&&dealing){dealBeat=b;dealTurn=b.turn;dealing=false;return;}
            if(dealing){dealBeat=b;dealTurn=b.turn;placedSeen.Clear();}
        }
        void DealIn(RectTransform holder,int i,float rot)
        {
            Vector2 home=holder.anchoredPosition;
            holder.anchoredPosition=new Vector2(57,-(SafeB-41));
            holder.localScale=new Vector3(.3f,.3f,1);
            var cg=holder.gameObject.GetComponent<CanvasGroup>()??holder.gameObject.AddComponent<CanvasGroup>();cg.alpha=0;
            float delay=.05f+i*.07f;
            Tw.After(delay,()=>{if(holder)Sfx.Play("card",.35f,1f+i*.04f);});
            Tw.Run(.38f,k=>{if(!holder)return;float e=Tw.OutCubic(k);holder.anchoredPosition=Vector2.LerpUnclamped(new Vector2(57,-(SafeB-41)),home,e)+new Vector2(0,Mathf.Sin(k*Mathf.PI)*60);
                float s=Mathf.LerpUnclamped(.3f,1f,Tw.OutBack(k));holder.localScale=new Vector3(s,s,1);holder.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(40,rot,e));cg.alpha=Mathf.Clamp01(k*4);},null,delay);
        }
        void PopPlaced(RectTransform node,float w,float h)
        {
            Tw.Scale(node,1.3f,1f,.28f);
            var g=K.Img(node,Art.UI("card_glow"),-18,-18,w+36,h+36,new Color(1f,.85f,.4f,.9f));g.transform.SetAsFirstSibling();
            var cg=g.gameObject.AddComponent<CanvasGroup>();Tw.Fade(cg,1,0,.45f,.05f,()=>{if(g)Destroy(g.gameObject);});
        }
    }

    // ---------------------------------------------------------------- components
    public class Ambient:MonoBehaviour
    {
        RectTransform[] p;Image[] img;Vector2[] pos,vel;float[] ph,size;Color col;float alpha,sway;Sprite spr;bool petals;
        public void UsePetals(Sprite s){spr=s;petals=true;}
        public void Setup(Color c,int n,Vector2 v,float sMin,float sMax,float a,float swayAmp)
        {
            col=c;alpha=a;sway=swayAmp;
            p=new RectTransform[n];img=new Image[n];pos=new Vector2[n];vel=new Vector2[n];ph=new float[n];size=new float[n];
            for(int i=0;i<n;i++)
            {
                size[i]=UnityEngine.Random.Range(sMin,sMax);
                img[i]=K.Img(transform,spr??GameUI.Dot(),0,0,petals?size[i]*.75f:size[i],size[i],c);p[i]=img[i].rectTransform;
                pos[i]=new Vector2(UnityEngine.Random.Range(0f,1920f),UnityEngine.Random.Range(120f,1080f));
                vel[i]=v*UnityEngine.Random.Range(.6f,1.4f);ph[i]=UnityEngine.Random.value*10;
            }
        }
        void Update()
        {
            if(p==null)return;float dt=Mathf.Min(Time.unscaledDeltaTime,.05f),t=Time.unscaledTime;
            for(int i=0;i<p.Length;i++)
            {
                if(!p[i])continue;
                pos[i]+=new Vector2(vel[i].x,vel[i].y)*dt;
                if(pos[i].y<60&&vel[i].y<0){pos[i].y=1100;pos[i].x=UnityEngine.Random.Range(0f,1920f);}
                if(pos[i].y>1110&&vel[i].y>0){pos[i].y=40;pos[i].x=UnityEngine.Random.Range(-200f,1700f);}
                if(petals){p[i].localRotation=Quaternion.Euler(0,0,t*40+ph[i]*60);p[i].localScale=new Vector3(Mathf.Cos(t*2.5f+ph[i]),1,1);}
                if(pos[i].x>1980)pos[i].x=-60;else if(pos[i].x<-60)pos[i].x=1980;
                float sx=Mathf.Sin(t*.9f+ph[i])*sway;
                p[i].anchoredPosition=new Vector2(pos[i].x+sx,-pos[i].y);
                float tw=.55f+.45f*Mathf.Sin(t*2.2f+ph[i]*3);
                float edge=petals?Mathf.Clamp01((pos[i].y-40)/120f)*Mathf.Clamp01((1110-pos[i].y)/120f):Mathf.Clamp01((pos[i].y-60)/180f);
                if(petals)tw=1;
                img[i].color=new Color(col.r,col.g,col.b,alpha*tw*edge);
            }
        }
    }
    public class BgDrift:MonoBehaviour
    {
        void Update(){float t=Time.unscaledTime;float s=1.035f+.012f*Mathf.Sin(t*.15f);transform.localScale=new Vector3(s,s,1);((RectTransform)transform).anchoredPosition=new Vector2(Mathf.Sin(t*.07f)*10,Mathf.Sin(t*.05f)*5);}
    }
    public class Dying:MonoBehaviour{public Vector2 home;public bool cancel;}
    // Remembers the sprite's own tint so overlapping hit flashes always return to it.
    public class TintMem:MonoBehaviour
    {
        Image[] imgs;Color[] baseC;Color flash;float t0=-10,dur=.3f;
        void Init(){if(imgs!=null)return;imgs=GetComponentsInChildren<Image>(true);baseC=imgs.Select(i=>i.color).ToArray();}
        public void Kick(Color c,float d){Init();flash=c;dur=d;t0=Time.unscaledTime;enabled=true;Apply(0);}
        void Apply(float k)
        {
            if(imgs.Length==0)return;
            int last=imgs.Length-1; // the figure itself; the rim behind keeps its colour
            if(imgs[last])imgs[last].color=Color.Lerp(new Color(baseC[last].r*flash.r,baseC[last].g*flash.g,baseC[last].b*flash.b,baseC[last].a),baseC[last],k);
        }
        void Update(){if(imgs==null){enabled=false;return;}float k=Mathf.Clamp01((Time.unscaledTime-t0)/dur);Apply(k*k);if(k>=1)enabled=false;}
    }
}

// ===== Hoa Sơn technique animations: pink sword-light (ánh hồng) and falling plum blossoms (mai hoa) =====
namespace HoaSon.UI
{
    public partial class GameUI
    {
        static readonly Color Pink=new Color(1f,.56f,.70f),PinkDeep=new Color(.91f,.31f,.48f),PinkLight=new Color(1f,.84f,.89f),PinkGlow=new Color(1f,.45f,.65f,.85f);
        static Sprite petalSpr,blossomSpr,streakSpr;
        static Sprite Petal()
        {
            FxSync();if(petalSpr!=null)return petalSpr;
            int W=48,H=64;var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;var px=new Color32[W*H];
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)
            {
                float v=y/(H-1f),u=(x-(W-1)/2f)/((W-1)/2f);
                float half=Mathf.Sin(Mathf.PI*Mathf.Pow(Mathf.Clamp01(v),.75f))*.92f;       // teardrop: pointed base, round top
                float notch=v>.82f?Mathf.Max(0,.22f-Mathf.Abs(u))*((v-.82f)/.18f)*4.5f:0;   // the plum petal's little notch
                float d=Mathf.Abs(u)-half;bool inside=d<0&&v<1-notch*.18f;
                float a=inside?Mathf.Clamp01(-d*14):0;
                var c=Color.Lerp(new Color(1f,.66f,.76f),new Color(1f,.95f,.97f),Mathf.Pow(v,.7f));
                c=Color.Lerp(c,new Color(.93f,.42f,.58f),Mathf.Clamp01(.18f-v)*3f);
                px[y*W+x]=new Color(c.r,c.g,c.b,a);
            }
            tex.SetPixels32(px);tex.Apply();
            return petalSpr=PixSprite(tex,5,7,1);
        }
        static Sprite Blossom()
        {
            FxSync();if(blossomSpr!=null)return blossomSpr;
            int N=128;var tex=new Texture2D(N,N,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;var px=new Color32[N*N];float c0=(N-1)/2f;
            for(int y=0;y<N;y++)for(int x=0;x<N;x++)
            {
                float dx=(x-c0)/c0,dy=(y-c0)/c0,r=Mathf.Sqrt(dx*dx+dy*dy),th=Mathf.Atan2(dy,dx)+Mathf.PI/2;
                float edge=.52f+.44f*Mathf.Pow(Mathf.Abs(Mathf.Cos(th*2.5f)),.55f);              // five round petals
                float a=Mathf.Clamp01((edge-r)*30);
                var col=Color.Lerp(new Color(.86f,.27f,.45f),new Color(1f,.80f,.86f),Mathf.Clamp01((r-.12f)/.6f));
                col=Color.Lerp(col,Color.white,Mathf.Clamp01((r-.55f)*1.4f)*.5f);
                for(int k=0;k<9;k++){float ang=k*Mathf.PI*2/9,sx=Mathf.Cos(ang)*.27f,sy=Mathf.Sin(ang)*.27f;float ds=Mathf.Sqrt((dx-sx)*(dx-sx)+(dy-sy)*(dy-sy));if(ds<.05f){col=new Color(1f,.85f,.35f);a=1;}}
                if(r<.1f)col=new Color(.7f,.18f,.32f);
                px[y*N+x]=new Color(col.r,col.g,col.b,a);
            }
            tex.SetPixels32(px);tex.Apply();
            return blossomSpr=PixSprite(tex,17,17,1);
        }
        static Sprite Streak()
        {
            FxSync();if(streakSpr!=null)return streakSpr;
            int W=256,H=32;var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;var px=new Color32[W*H];
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)
            {
                float v=(y-(H-1)/2f)/((H-1)/2f),u=x/(W-1f);
                float a=Mathf.Exp(-v*v*7)*Mathf.Pow(Mathf.Sin(Mathf.PI*u),.6f)*Mathf.Lerp(.35f,1f,u);
                float core=Mathf.Exp(-v*v*60);
                px[y*W+x]=new Color(1,1-.25f*(1-core),1-.15f*(1-core),Mathf.Clamp01(a));
            }
            tex.SetPixels32(px);tex.Apply();
            return streakSpr=PixSprite(tex,40,5,3);
        }
        Image Spawn(Sprite spr,Vector2 at,float w,float h,Color c,Transform layer=null)
        {
            return K.Img(layer??fxLayer,spr,at.x-w/2,at.y-h/2,w,h,c);
        }
        Vector2 HeroTip(){var c=SpriteCenter(heroSprite);return c+new Vector2(110,10);}
        Vector2 FoeCenter(int j){return j>=0&&j<enemySprites.Count&&enemySprites[j]?SpriteCenter(enemySprites[j]):new Vector2(1500,380);}
        List<int> Targets(int enemy)
        {
            var s=game.beat.s;
            if(enemy==-2)return Enumerable.Range(0,s.enemies.Count).Where(i=>i<enemySprites.Count&&enemySprites[i]&&enemySprites[i].gameObject.activeSelf).ToList();
            return enemy>=0?new List<int>{enemy}:new List<int>();
        }

        // ---- building blocks
        // one petal: flies out on a velocity, then flutters down (rotation + flip + sway)
        void PetalFly(Vector2 at,Vector2 vel,float life,float size,float delay=0,Color? tint=null)
        {
            var img=Spawn(Petal(),at,size*.75f,size,tint??Color.white);var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
            var cg=img.gameObject.AddComponent<CanvasGroup>();cg.alpha=0;
            float spin=UnityEngine.Random.Range(-360f,360f),ph=UnityEngine.Random.value*6,flip=UnityEngine.Random.Range(5f,9f),sway=UnityEngine.Random.Range(14f,30f);
            float r0=UnityEngine.Random.Range(0f,360f);
            Tw.Run(life,k=>{if(!rt)return;
                float t=k*life;Vector2 drift=vel*(1-Mathf.Exp(-t*2.2f))/2.2f;               // velocity bleeds off (air drag)
                float fall=40*t*t;                                                           // then gravity takes the petal
                rt.anchoredPosition=p0+new Vector2(drift.x+Mathf.Sin(t*3+ph)*sway,-drift.y*-1-fall);
                rt.localRotation=Quaternion.Euler(0,0,r0+spin*t);
                rt.localScale=new Vector3(Mathf.Cos(t*flip+ph)*.8f+.2f*Mathf.Sign(Mathf.Cos(t*flip+ph)),1,1);
                cg.alpha=k<.08f?k/.08f:k>.7f?(1-k)/.3f:1;},()=>{if(rt)Destroy(rt.gameObject);},delay);
        }
        void PetalBurst(Vector2 at,int n,float speed,float delay=0,float life=1.6f,float size=26)
        {
            for(int i=0;i<n;i++)
            {
                float ang=UnityEngine.Random.Range(0f,Mathf.PI*2),sp=speed*UnityEngine.Random.Range(.35f,1f);
                PetalFly(at,new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*sp,life*UnityEngine.Random.Range(.8f,1.2f),size*UnityEngine.Random.Range(.7f,1.2f),delay+UnityEngine.Random.Range(0f,.08f));
            }
        }
        // petals raining down from the top of the screen (the signature of every Hoa Sơn kiếm pháp)
        void PetalRain(int n,float spread,float x0=0,float x1=1920,float size=28)
        {
            if(!Settings.Particles)n=Mathf.Min(n,6);
            for(int i=0;i<n;i++)
            {
                var at=new Vector2(UnityEngine.Random.Range(x0,x1),UnityEngine.Random.Range(-40f,120f));
                var img=Spawn(Petal(),at,size*.75f,size,Color.white);var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
                float s=UnityEngine.Random.Range(.6f,1.25f);float life=UnityEngine.Random.Range(2.2f,3.4f),vx=UnityEngine.Random.Range(30f,110f),vy=UnityEngine.Random.Range(160f,260f);
                float spin=UnityEngine.Random.Range(-220f,220f),ph=UnityEngine.Random.value*6,flip=UnityEngine.Random.Range(3f,6f);
                var cg=img.gameObject.AddComponent<CanvasGroup>();cg.alpha=0;
                Tw.Run(life,k=>{if(!rt)return;float t=k*life;
                    rt.anchoredPosition=p0+new Vector2(vx*t+Mathf.Sin(t*2.4f+ph)*36,-vy*t);
                    rt.localRotation=Quaternion.Euler(0,0,spin*t+ph*50);
                    rt.localScale=new Vector3(s*Mathf.Cos(t*flip+ph),s,1);
                    cg.alpha=k<.1f?k/.1f:k>.75f?(1-k)/.25f:1;},()=>{if(rt)Destroy(rt.gameObject);},UnityEngine.Random.Range(0f,spread));
            }
        }
        // a plum blossom opens (spins + overshoots), glows pink, then scatters into petals
        void Bloom(Vector2 at,float size,float delay=0,int petals=6)
        {
            Tw.After(delay,()=>{
                var glow=Spawn(Dot(),at,size*2.2f,size*2.2f,PinkGlow);var grt=glow.rectTransform;
                var img=Spawn(Blossom(),at,size,size,Color.white);var rt=img.rectTransform;
                float r0=UnityEngine.Random.Range(0f,72f);
                Tw.Run(.75f,k=>{if(!rt)return;
                    float sc=k<.3f?Tw.OutBack(k/.3f):1+.08f*(k-.3f);rt.localScale=new Vector3(sc,sc,1);rt.localRotation=Quaternion.Euler(0,0,r0+90*Tw.OutCubic(k));
                    img.color=new Color(1,1,1,k<.6f?1:(1-k)/.4f);
                    if(grt){float g=Mathf.Sin(Mathf.Clamp01(k*1.3f)*Mathf.PI);grt.localScale=new Vector3(.5f+g*.6f,.5f+g*.6f,1);glow.color=new Color(PinkGlow.r,PinkGlow.g,PinkGlow.b,PinkGlow.a*g);}
                },()=>{if(rt)Destroy(rt.gameObject);if(grt)Destroy(grt.gameObject);});
                if(petals>0)PetalBurst(at,petals,size*2.4f,.35f,1.3f,size*.32f);
            });
        }
        // straight pink sword-light (thrusts, sword qi)
        void Beam(Vector2 from,Vector2 to,float width,float dur=.32f,float delay=0,Color? col=null)
        {
            Tw.After(delay,()=>{
                Vector2 d=to-from;float len=d.magnitude;float ang=Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg; // screen y goes down
                var img=Spawn(Streak(),(from+to)/2,len,width,col??Pink);var rt=img.rectTransform;rt.localRotation=Quaternion.Euler(0,0,ang);
                var core=Spawn(Streak(),(from+to)/2,len,width*.35f,Color.white);var crt=core.rectTransform;crt.localRotation=rt.localRotation;
                Tw.Run(dur,k=>{if(!rt)return;float sx=Mathf.Lerp(.15f,1f,Tw.OutCubic(Mathf.Clamp01(k*2.5f)));rt.localScale=new Vector3(sx,1-.6f*k,1);crt.localScale=new Vector3(sx,1-.8f*k,1);
                    var c=img.color;c.a=1-k*k;img.color=c;core.color=new Color(1,1,1,1-k);},()=>{if(rt)Destroy(rt.gameObject);if(crt)Destroy(crt.gameObject);});
            });
        }
        // curved slash tinted pink, with petals shed along the arc
        void PinkArc(Vector2 at,float size,float rot,float delay=0,bool petals=true)
        {
            Tw.After(delay,()=>{
                var glow=Spawn(Art.UI("fx_slash"),at,size*1.15f,size*.6f,PinkGlow);glow.rectTransform.localRotation=Quaternion.Euler(0,0,rot);
                var img=Spawn(Art.UI("fx_slash"),at,size,size*.5f,PinkLight);var rt=img.rectTransform;rt.localRotation=Quaternion.Euler(0,0,rot);
                var grt=glow.rectTransform;
                Tw.Run(.4f,k=>{if(!rt)return;float sc=Mathf.Lerp(.55f,1.15f,Tw.OutCubic(k));rt.localScale=grt.localScale=new Vector3(sc,sc,1);img.color=new Color(PinkLight.r,PinkLight.g,PinkLight.b,1-k);glow.color=new Color(PinkGlow.r,PinkGlow.g,PinkGlow.b,PinkGlow.a*(1-k));},
                    ()=>{if(rt)Destroy(rt.gameObject);if(grt)Destroy(grt.gameObject);});
                if(petals)for(int i=0;i<9;i++)
                {
                    float a=(rot-60+i*15)*Mathf.Deg2Rad;var p=at+new Vector2(Mathf.Cos(a),-Mathf.Sin(a))*size*.38f;
                    PetalFly(p,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*UnityEngine.Random.Range(60f,160f),1.3f,UnityEngine.Random.Range(18f,28f),i*.02f);
                }
            });
        }
        void PinkFlash(float a=.22f,float dur=.45f){Flash(new Color(1f,.42f,.62f,a),dur);}
        // the hero's rim light turns pink for a moment (ánh hồng)
        void RimGlow(RectTransform spr,Color c,float dur=.7f)
        {
            if(spr==null)return;var imgs=spr.GetComponentsInChildren<Image>();if(imgs.Length<2)return;
            var rim=imgs[0];var baseC=HeroRim;
            Tw.Run(dur,k=>{if(rim){float g=Mathf.Sin(Mathf.Clamp01(k)*Mathf.PI);rim.color=Color.Lerp(baseC,c,g);rim.transform.localScale=new Vector3(1+.08f*g,1+.08f*g,1);}},()=>{if(rim){rim.color=baseC;rim.transform.localScale=Vector3.one;}});
        }
        // petals circling a point, then flying inward (Liên Hoa) or outward
        void PetalOrbit(Vector2 at,float radius,int n,float dur,bool converge,float delay=0)
        {
            for(int i=0;i<n;i++)
            {
                float a0=i*Mathf.PI*2/n;
                var img=Spawn(Petal(),at,20,28,Color.white);var rt=img.rectTransform;Vector2 c0=rt.anchoredPosition;var cg=img.gameObject.AddComponent<CanvasGroup>();cg.alpha=0;
                Tw.Run(dur,k=>{if(!rt)return;float a=a0+k*Mathf.PI*2.4f;float r=converge?radius*(1-Tw.InOut(Mathf.Clamp01((k-.55f)/.45f))):radius*(.6f+.6f*k);
                    rt.anchoredPosition=c0+new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.55f);rt.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);
                    cg.alpha=k<.12f?k/.12f:k>.85f?(1-k)/.15f:1;},()=>{if(rt)Destroy(rt.gameObject);},delay);
            }
        }
        void SunRays(Vector2 at,float delay=0)
        {
            Tw.After(delay,()=>{
                RingFx(at,new Color(1f,.75f,.55f,.9f),620,.7f);RingFx(at,PinkGlow,380,.55f);
                for(int i=0;i<12;i++)
                {
                    float ang=i*30f;var img=Spawn(Streak(),at,520,26,new Color(1f,.78f,.62f,.9f));var rt=img.rectTransform;rt.localRotation=Quaternion.Euler(0,0,ang);
                    Tw.Run(.6f,k=>{if(!rt)return;rt.localScale=new Vector3(Mathf.Lerp(.2f,1.2f,Tw.OutCubic(k)),1-.7f*k,1);rt.localRotation=Quaternion.Euler(0,0,ang+20*k);img.color=new Color(1f,.78f,.62f,.9f*(1-k));},()=>{if(rt)Destroy(rt.gameObject);});
                }
            });
        }

        // ---- small building blocks for technique animations
        static readonly Color QiBlue=new Color(.55f,.82f,1f,.9f),Jade=new Color(.5f,.95f,.7f,.85f),Cloud=new Color(1f,1f,1f,.55f);
        // a translucent copy of the hero standing at a screen point (sword shadows, clones)
        void GhostAt(Vector2 center,Color c,float life,float delay=0,float drift=0)
        {
            Tw.After(delay,()=>{
                if(!heroSprite)return;
                var go=Instantiate(heroSprite.gameObject,heroSprite.parent);var rt=(RectTransform)go.transform;
                foreach(var b in go.GetComponents<MonoBehaviour>())Destroy(b);
                var pp=heroSprite.GetComponent<Puppet>();float cs=pp!=null?pp.centerShift:0;
                rt.anchoredPosition=new Vector2(center.x,-(center.y-cs));
                foreach(var im in go.GetComponentsInChildren<Image>()){im.color=c;im.raycastTarget=false;}
                var cg=go.AddComponent<CanvasGroup>();cg.blocksRaycasts=false;Vector2 p0=rt.anchoredPosition;
                Tw.Run(life,k=>{if(!rt)return;rt.anchoredPosition=p0+new Vector2(drift*k,0);cg.alpha=k<.15f?k/.15f:(1-k)/.85f;},()=>{if(rt)Destroy(go);});
            });
        }
        // a sword-clash star: crossing streaks + small ring
        void Spark(Vector2 at,Color c,float size,float delay=0)
        {
            Tw.After(delay,()=>{
                for(int i=0;i<4;i++){float a=i*45+UnityEngine.Random.Range(-8,8);var img=Spawn(Streak(),at,size,size*.12f,c);var rt=img.rectTransform;rt.localRotation=Quaternion.Euler(0,0,a);
                    Tw.Run(.3f,k=>{if(!rt)return;float sc=Mathf.Lerp(.3f,1.1f,Tw.OutCubic(k));rt.localScale=new Vector3(sc,1-k*.6f,1);img.color=new Color(c.r,c.g,c.b,c.a*(1-k));},()=>{if(rt)Destroy(rt.gameObject);});}
                RingFx(at,c,size*.8f,.3f);
            });
        }
        // wind lines streaming past a point (dir +1 = to the right)
        void WindLines(Vector2 at,int dir,int n,Color c,float len=260,float delay=0)
        {
            for(int i=0;i<n;i++)
            {
                var p=at+new Vector2(UnityEngine.Random.Range(-60,60),UnityEngine.Random.Range(-150,110));float d=delay+i*.025f;
                Tw.After(d,()=>{var img=Spawn(Streak(),p,len,10,c);var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
                    Tw.Run(.32f,k=>{if(!rt)return;rt.anchoredPosition=p0+new Vector2(dir*200*k,0);img.color=new Color(c.r,c.g,c.b,c.a*(1-k));},()=>{if(rt)Destroy(rt.gameObject);});});
            }
        }
        // soft dots rising (qi) or converging (gathering)
        void Wisps(Vector2 at,Color c,int n,bool converge,float delay=0)
        {
            for(int i=0;i<n;i++)
            {
                float a=UnityEngine.Random.Range(0f,Mathf.PI*2),r=UnityEngine.Random.Range(90f,200f),sz=UnityEngine.Random.Range(10f,22f);
                Vector2 off=new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.8f);float d=delay+UnityEngine.Random.Range(0f,.25f);
                Tw.After(d,()=>{var img=Spawn(Dot(),converge?at+off:at+new Vector2(off.x*.4f,60),sz,sz,c);var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
                    Vector2 delta=converge?new Vector2(-off.x,off.y):new Vector2(0,UnityEngine.Random.Range(120f,220f));
                    Tw.Run(.7f,k=>{if(!rt)return;rt.anchoredPosition=p0+delta*Tw.InOut(k);img.color=new Color(c.r,c.g,c.b,c.a*Mathf.Sin(k*Mathf.PI));},()=>{if(rt)Destroy(rt.gameObject);});});
            }
        }
        // taiji: a ring with two orbs chasing each other (Tứ Lạng Bạt Thiên Cân)
        void Taiji(Vector2 at,float size,float dur)
        {
            var ring=Spawn(Ring(),at,size,size,QiBlue);var rrt=ring.rectTransform;
            var a=Spawn(Dot(),at,size*.32f,size*.32f,Color.white);var b=Spawn(Dot(),at,size*.32f,size*.32f,new Color(.15f,.2f,.35f,.9f));
            var art=a.rectTransform;var brt=b.rectTransform;Vector2 c0=art.anchoredPosition;
            Tw.Run(dur,k=>{if(!rrt)return;float ang=k*Mathf.PI*4;float r=size*.22f;float al=Mathf.Sin(k*Mathf.PI);
                art.anchoredPosition=c0+new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*r;brt.anchoredPosition=c0-new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*r;
                ring.color=new Color(QiBlue.r,QiBlue.g,QiBlue.b,al);a.color=new Color(1,1,1,al);b.color=new Color(.15f,.2f,.35f,.9f*al);rrt.localScale=Vector3.one*(.8f+.2f*k);},
                ()=>{if(rrt)Destroy(rrt.gameObject);if(art)Destroy(art.gameObject);if(brt)Destroy(brt.gameObject);});
        }
        // a boomerang crescent: flies out to the target and comes back (Hồi Kiếm)
        void Boomerang(Vector2 from,Vector2 to,float dur)
        {
            var img=Spawn(Art.UI("fx_slash"),from,180,100,PinkLight);var rt=img.rectTransform;Vector2 a0=rt.anchoredPosition;Vector2 d=new Vector2(to.x-from.x,-(to.y-from.y));
            Tw.Run(dur,k=>{if(!rt)return;float f=Mathf.Sin(k*Mathf.PI);rt.anchoredPosition=a0+d*f+new Vector2(0,60*Mathf.Sin(k*Mathf.PI*2));rt.localRotation=Quaternion.Euler(0,0,k*900);img.color=new Color(1,.84f,.89f,k<.85f?1:(1-k)/.15f);},()=>{if(rt)Destroy(rt.gameObject);});
        }
        void Feathers(Vector2 at,int n,float delay=0)
        {
            for(int i=0;i<n;i++)PetalFly(at+new Vector2(UnityEngine.Random.Range(-120,120),UnityEngine.Random.Range(-120,40)),new Vector2(UnityEngine.Random.Range(-80f,80f),UnityEngine.Random.Range(20f,120f)),1.8f,UnityEngine.Random.Range(24f,34f),delay+i*.03f,new Color(.92f,.95f,1f));
        }
        void CloudPuffs(Vector2 at,float radius,int n,float life,float delay=0)
        {
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n,sz=UnityEngine.Random.Range(90f,150f);var p=at+new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius*.55f);float d=delay+i*.02f;
                Tw.After(d,()=>{var img=Spawn(Dot(),p,sz,sz*.75f,Cloud);var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
                    Tw.Run(life,k=>{if(!rt)return;float aa=a+k*1.8f;rt.anchoredPosition=p0+new Vector2(Mathf.Cos(aa)-Mathf.Cos(a),Mathf.Sin(aa)-Mathf.Sin(a))*radius*.3f;img.color=new Color(1,1,1,.55f*Mathf.Sin(k*Mathf.PI));},()=>{if(rt)Destroy(rt.gameObject);});});
            }
        }

        // ---- per-card animation (attack cards: when the blow lands; others: when the card is played)
        void CardFx(BeatEvent ev)
        {
            var tg=Targets(ev.enemy);
            var tip=HeroTip();var hero=SpriteCenter(heroSprite);
            if(Pix.On&&PixCardFx(ev,tg,tip,hero)){if(tg.Count>0)RimGlow(heroSprite,Pink,.5f);return;}
            switch(ev.id)
            {
                // ===== Kiếm =====
                case "truc":       // Trực Thứ: one straight pink thrust, a blossom at the point
                    foreach(var j in tg){var c=FoeCenter(j);Beam(tip,c+new Vector2(40,0),44,.3f);Bloom(c,110,.08f,5);}
                    break;
                case "diem":       // Điểm Kiếm: pinpoint strike on a vital point — three needles of light converge, a sharp star
                    foreach(var j in tg){var c=FoeCenter(j)+new Vector2(0,-30);for(int k=0;k<3;k++){float a=(k-1)*28*Mathf.Deg2Rad;var from=c+new Vector2(-Mathf.Cos(a)*260,Mathf.Sin(a)*260);Beam(from,c,14,.22f,k*.03f,PinkLight);}Spark(c,Color.white,150,.08f);Bloom(c,70,.12f,3);}
                    break;
                case "kiemkhi":    // Kiếm Khí: the crescent already flew; it bursts on arrival
                    foreach(var j in tg){var c=FoeCenter(j);RingFx(c,PinkGlow,320,.4f);Bloom(c,130,0,10);}
                    break;
                case "maidiem":    // Mai Hoa Điểm: five plum blossoms pop across the target
                    foreach(var j in tg){var c=FoeCenter(j);for(int k=0;k<5;k++)Bloom(c+new Vector2(UnityEngine.Random.Range(-70,70),UnityEngine.Random.Range(-110,70)),UnityEngine.Random.Range(60f,90f),k*.07f,4);}
                    break;
                case "hoanh":      // Hoành Trảm: one wide horizontal arc through every target
                    foreach(var j in tg){var c=FoeCenter(j);PinkArc(c,440,UnityEngine.Random.Range(-8,6));}
                    break;
                case "lientram":   // Liên Hoàn Trảm: three quick crossing cuts (an X then a flat one)
                    foreach(var j in tg){var c=FoeCenter(j);PinkArc(c,360,30,0,false);PinkArc(c,360,-30,.1f,false);PinkArc(c,400,0,.2f);}
                    break;
                case "hoangtao3":  // Hoành Tảo Thiên Quân: a sweeping gale crosses the whole field
                    for(int i=0;i<8;i++)Beam(new Vector2(hero.x+100,hero.y-150+i*38),new Vector2(1900,hero.y-150+i*38),26,.45f,i*.03f,i%2==0?PinkLight:PinkGlow);
                    foreach(var j in tg){PinkArc(FoeCenter(j),520,0,.1f);FoeAct(j,"launch");}
                    break;
                case "thuong":     // Thượng Khiêu: rising cut that lifts the enemy off its feet
                    foreach(var j in tg){var c=FoeCenter(j);PinkArc(c,420,60);PetalBurst(c+new Vector2(0,60),8,260,.05f);FoeAct(j,"launch");}
                    break;
                case "hoi":        // Hồi Kiếm: a crescent flies out and comes back to the hand
                    foreach(var j in tg){var c=FoeCenter(j);Boomerang(tip,c,.5f);PinkArc(c,320,-35,.12f,false);}
                    break;
                case "ha":         // Hạ Trảm: a pillar of pink light falls on the target
                    foreach(var j in tg){var c=FoeCenter(j);Beam(c+new Vector2(-30,-420),c+new Vector2(20,200),60,.4f,0,PinkDeep);Beam(c+new Vector2(-30,-420),c+new Vector2(20,200),24,.35f,.03f,Color.white);Bloom(c,140,.1f,10);}
                    break;
                case "phavan3":    // Phá Vân Trảm: a screen-tall cut splits the clouds, shockwave along the ground
                    foreach(var j in tg){var c=FoeCenter(j);Beam(new Vector2(c.x-20,-40),new Vector2(c.x+20,FeetY+40),120,.5f,0,PinkDeep);Beam(new Vector2(c.x-20,-40),new Vector2(c.x+20,FeetY+40),40,.45f,.03f,Color.white);
                        for(int k=0;k<6;k++){float dx=(k+1)*70;DustPuff(new Vector2(c.x-dx,FeetY),1);DustPuff(new Vector2(c.x+dx,FeetY),-1);}Bloom(c,200,.15f,16);RingFx(c,PinkGlow,560,.5f);}
                    PinkFlash(.3f);Tw.Shake(screenLayer,20,.45f);
                    break;
                case "kiemtam4":   // Kiếm Tâm Nhất Kích: the world dims, one white line, a beat of silence, then the bloom
                    Flash(new Color(0,0,0,.55f),.9f);
                    foreach(var j in tg){var c=FoeCenter(j);Beam(new Vector2(c.x-500,c.y+60),new Vector2(c.x+500,c.y-60),18,.6f,0,Color.white);Tw.After(.3f,()=>{Bloom(c,240,0,20);RingFx(c,PinkGlow,640,.6f);PinkFlash(.35f,.6f);Tw.Shake(screenLayer,22,.5f);});}
                    break;
                // ===== Bộ (footwork) =====
                case "tan":        // Tấn Bộ: wind streams behind a step forward
                    WindLines(hero+new Vector2(-60,0),-1,7,Jade);break;
                case "thoai":      // Thoái Bộ: hop back leaving a jade afterimage
                    GhostAt(hero+new Vector2(40,0),new Color(.5f,1f,.75f,.55f),.45f);WindLines(hero+new Vector2(60,0),1,5,Jade,200);break;
                case "bo":         // Hoành Bộ: side step — shadows to both sides
                    GhostAt(hero+new Vector2(-70,0),new Color(.5f,1f,.75f,.45f),.5f);GhostAt(hero+new Vector2(70,0),new Color(.5f,1f,.75f,.45f),.5f,.05f);break;
                case "phi":        // Phi Bộ: a light leap, leaves drifting
                    HeroAct("rise");Feathers(hero+new Vector2(0,40),8);break;
                case "tru":        // Trụ Bộ: rooted stance — a ring of dust at the feet
                    for(int k=0;k<5;k++)DustPuff(new Vector2(hero.x+(k-2)*50,FeetY),k<2?1:-1);RingFx(new Vector2(hero.x,FeetY-10),new Color(.8f,.7f,.55f,.8f),300,.4f);break;
                case "thietban":   // Thiết Bản Kiều: bend back under the blow
                    GhostAt(hero,new Color(.5f,1f,.75f,.5f),.4f,0,-60);foreach(var j in tg)PinkArc(FoeCenter(j),260,20,0,false);break;
                // ===== Thủ (guard) =====
                case "gat":        // Gạt Kiếm: a blue clash star where the blade meets
                    Spark(tip+new Vector2(30,-30),QiBlue,200);break;
                case "ta":         // Tá Lực: a swirl that turns the force aside
                    PetalOrbit(hero,150,8,.7f,false);RingFx(hero,QiBlue,320,.5f);break;
                case "pha":        // Phá Thế: a burst that cracks the enemy's stance
                    foreach(var j in tg.Count>0?tg:Targets(target)){ShatterFx(j);}break;
                case "tulang":     // Tứ Lạng Bạt Thiên Cân: a taiji circle before the hero
                    Taiji(tip+new Vector2(40,-20),220,.8f);break;
                // ===== Khí (qi) =====
                case "dieu":       // Điều Tức: blue qi rises around the hero
                    Wisps(hero,QiBlue,14,false);RingFx(new Vector2(hero.x,FeetY-20),QiBlue,280,.5f);break;
                case "tu":         // Tụ Khí: qi gathers into the hero
                    Wisps(hero,QiBlue,18,true);Tw.After(.55f,()=>RingFx(hero,QiBlue,260,.35f));break;
                case "tinh":       // Tĩnh Tâm: calm ripples
                    for(int k=0;k<3;k++){int kk=k;Tw.After(k*.18f,()=>RingFx(hero,new Color(1,1,1,.6f),300+kk*120,.7f));}break;
                case "tamnhan":    // Tâm Nhãn: a seeing ring locks onto the target
                    foreach(var j in tg.Count>0?tg:Targets(target)){var c=FoeCenter(j);RingFx(c,new Color(1f,.85f,.4f,.9f),300,.5f);Spark(c+new Vector2(0,-40),new Color(1f,.85f,.4f,.9f),120,.2f);}break;
                default:
                    foreach(var j in tg)PinkArc(FoeCenter(j),360,UnityEngine.Random.Range(-35,15),0,true);
                    break;
            }
            if(tg.Count>0)RimGlow(heroSprite,Pink,.5f);
        }

        // ---- Chế độ Pixel: mỗi lá một hiệu ứng sprite sheet, phát đúng lúc đòn chạm (CardFx được gọi ở khoảnh khắc đó).
        // Đòn cận chiến đặt gốc ở bàn chân người đánh: lúc này nhân vật đã lao tới sát mục tiêu, cách tâm địch ~300 px.
        PixAnim PixAt(string name,Vector2 at,bool flip=false,float delay=0,float life=0){return Pix.Play(fxLayer,name,at,flip,delay,life);}
        Vector2 StrikeFeet(int j){return new Vector2(FoeCenter(j).x-300,FeetY);}
        Vector2 FoeFloor(int j,float dx=0){return new Vector2(FoeCenter(j).x+dx,FeetY);}
        bool PixCardFx(BeatEvent ev,List<int> tg,Vector2 tip,Vector2 hero)
        {
            var feet=new Vector2(hero.x,FeetY);
            switch(ev.id)
            {
                // ===== Kiếm =====
                case "truc":foreach(var j in tg){PixAt("thrust_gold",StrikeFeet(j));}return true;
                case "diem":foreach(var j in tg){PixAt("thrust_plum",StrikeFeet(j));Bloom(FoeCenter(j)+new Vector2(0,-30),70,.12f,3);}return true;
                case "kiemkhi":foreach(var j in tg){PixAt("crit_gold",FoeFloor(j,-20));RingFx(FoeCenter(j),PinkGlow,320,.4f);}return true;
                case "maidiem":foreach(var j in tg){PixAt("flurry_plum",StrikeFeet(j));var c=FoeCenter(j);for(int k=0;k<3;k++)Bloom(c+new Vector2(UnityEngine.Random.Range(-70,70),UnityEngine.Random.Range(-110,70)),UnityEngine.Random.Range(60f,90f),.1f+k*.12f,4);}return true;
                case "hoanh":foreach(var j in tg)PixAt("slash_red",StrikeFeet(j));return true;
                case "lientram":foreach(var j in tg)PixAt("double_red",StrikeFeet(j));return true;
                case "hoangtao3":
                    foreach(var j in tg){PixAt("spin_red",new Vector2(FoeCenter(j).x-220,FeetY));PixAt("sweep_red",StrikeFeet(j),false,.1f);FoeAct(j,"launch");}
                    return true;
                case "thuong":foreach(var j in tg){PixAt("uppercut_red",StrikeFeet(j));FoeAct(j,"launch");}return true;
                case "hoi":foreach(var j in tg){Boomerang(tip,FoeCenter(j),.5f);PixAt("slash_red",StrikeFeet(j),false,.1f);}return true;
                case "ha":foreach(var j in tg){PixAt("cleave_red",new Vector2(FoeCenter(j).x-330,FeetY));}return true;
                case "phavan3":
                    foreach(var j in tg){PixAt("cleave_red",new Vector2(FoeCenter(j).x-330,FeetY));PixAt("slam",FoeFloor(j),false,.3f);}
                    PinkFlash(.3f);Tw.Shake(screenLayer,20,.45f);return true;
                case "kiemtam4":
                    PixAt("impact",new Vector2(960,540));
                    foreach(var j in tg){int jj=j;PixAt("slash_gold",StrikeFeet(j),false,.3f);PixAt("crit_gold",FoeFloor(j,-20),false,.36f);Tw.After(.36f,()=>{RingFx(FoeCenter(jj),PinkGlow,640,.6f);PinkFlash(.35f,.6f);Tw.Shake(screenLayer,22,.5f);});}
                    return true;
                // ===== Bộ =====
                case "tru":PixAt("landing",feet);return true;
                // ===== Thủ =====
                case "gat":PixAt("parry",new Vector2(tip.x+40,FeetY));return true;
                case "ta":PixAt("block_jade",feet);return true;
                case "tulang":PixAt("shield_jade",feet,false,0,1.2f);return true;
                case "pha":foreach(var j in tg.Count>0?tg:Targets(target)){ShatterFx(j);PixAt("crit_gold",FoeFloor(j,-20));}return true;
                // ===== Khí =====
                case "dieu":case "tu":PixAt("charge_gold",new Vector2(feet.x+12,FeetY),false,0,.8f);PixAt("burst_gold",new Vector2(feet.x,FeetY-60),false,.75f);return true;
                case "tinh":PixAt("bless_gold",feet,false,0,1.5f);return true;
            }
            // các lá còn lại (bước chân, Tâm Nhãn…): dùng hiệu ứng vẽ bằng code, đã được làm thô theo ô
            var d=data.cards.FirstOrDefault(c=>c.id==ev.id);
            if(d!=null&&d.group=="Kiếm"){foreach(var j in tg)PixAt("slash_red",StrikeFeet(j));return true;}
            return false;
        }

        // ---- per-kiếm pháp animation: every one is its own scene, every one ends in falling plum blossoms
        void MoveFx(BeatEvent ev)
        {
            var hero=SpriteCenter(heroSprite);var tg=Targets(ev.enemy);if(tg.Count==0)tg=Targets(target);
            RimGlow(heroSprite,PinkDeep,1.1f);
            Vector2 c0=tg.Count>0?FoeCenter(tg[0]):new Vector2(1500,380);
            foreach(var pj in tg)PixAt("crit_gold",FoeFloor(pj,-20),false,.05f); // chế độ Pixel: kiếm pháp nổ = tia chí mạng vàng trên từng mục tiêu
            switch(ev.id)
            {
                case "thanh":   // Thanh Phong Nhập Cốc — "gió trong vào cốc": a gust carries petals across the field
                    for(int i=0;i<6;i++)Beam(new Vector2(200,hero.y-120+i*45),new Vector2(1800,hero.y-140+i*45),22,.5f,i*.04f,PinkLight);
                    for(int i=0;i<24;i++)PetalFly(new Vector2(UnityEngine.Random.Range(150f,500f),hero.y+UnityEngine.Random.Range(-160f,120f)),new Vector2(UnityEngine.Random.Range(900f,1500f),UnityEngine.Random.Range(-60f,60f)),1.6f,UnityEngine.Random.Range(20f,30f),i*.02f);
                    foreach(var j in tg)Bloom(FoeCenter(j),130,.25f,8);
                    PetalRain(18,.8f,1000,1920);
                    break;
                case "bach":    // Bạch Vân Hộ Thể — white clouds wrap the hero into a dome
                    CloudPuffs(hero,170,12,1.2f);RingFx(hero,new Color(1,1,1,.8f),460,.7f);Tw.After(.3f,()=>RingFx(hero,new Color(.8f,.9f,1f,.7f),380,.6f));
                    PetalRain(12,.8f,0,900);
                    break;
                case "mai":     // Mai Ảnh Tam Trùng — three plum shadows: three ghosts slash from three sides
                    for(int k=0;k<3;k++){var pos=c0+new Vector2(-170+k*40,(k-1)*-50);GhostAt(pos,new Color(1f,.7f,.8f,.7f),.5f,k*.12f,40);float a=k==0?30:k==1?-30:0;float d=k*.12f;PinkArc(c0,380,a,d+.08f,false);Bloom(c0+new Vector2((k-1)*60,(k-1)*-40),110,d+.15f,6);}
                    PetalRain(40,1.1f);
                    break;
                case "nhan":    // Lạc Nhạn Chuyển Phong — like a wild goose: a high arc in the air, white feathers fall
                    HeroAct("rise");GhostAt(hero+new Vector2(0,-120),new Color(.9f,.95f,1f,.6f),.5f,0,80);Feathers(hero+new Vector2(60,-100),14);
                    foreach(var j in tg)PinkArc(FoeCenter(j),380,-50,.2f);
                    PetalRain(16,.8f);
                    break;
                case "tung":    // Tùng Gian Phản Kiếm — among pines: a jade needle burst, then the counter
                    for(int k=0;k<16;k++){float a=k*22.5f*Mathf.Deg2Rad;Beam(hero,hero+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*180,10,.35f,k*.01f,Jade);}
                    RingFx(hero,Jade,380,.5f);foreach(var j in tg)PinkArc(FoeCenter(j),380,-20,.35f);
                    PetalRain(14,.8f,0,900);
                    break;
                case "lac":     // Lạc Mai Truy Ảnh — falling plum chases the shadow: a trail of ghosts toward the target, blossoms fall on it
                    for(int k=0;k<4;k++)GhostAt(Vector2.Lerp(hero,c0+new Vector2(-180,0),k/3f),new Color(1f,.7f,.8f,.5f),.45f,k*.06f);
                    for(int k=0;k<6;k++)Bloom(c0+new Vector2(UnityEngine.Random.Range(-80,80),UnityEngine.Random.Range(-220,-60)),UnityEngine.Random.Range(80f,120f),.25f+k*.06f,6);
                    PetalRain(40,1.1f,1000,1920);
                    break;
                case "van":     // Vân Khích Xuyên Phong — one line pierces cloud and guard
                    CloudPuffs(c0,150,8,.8f);
                    foreach(var j in tg){var c=FoeCenter(j);Beam(new Vector2(hero.x,c.y),new Vector2(1900,c.y),60,.45f,.15f,PinkDeep);Beam(new Vector2(hero.x,c.y),new Vector2(1900,c.y),20,.4f,.19f,Color.white);Bloom(c,140,.25f,10);}
                    PetalRain(20,.8f,900,1920);
                    break;
                case "phong":   // Phong Hồi Lộ Chuyển — a wind vortex turns around the hero and pours qi back in
                    PetalOrbit(hero,220,14,1f,true);Wisps(hero,QiBlue,16,true,.3f);WindLines(hero,-1,6,Jade,220,.1f);
                    PetalRain(14,.8f,0,900);
                    break;
                case "vu":      // Mai Vũ Tán Hoa — a rain of plum blossoms falls on every enemy and bursts
                    PinkFlash(.22f,.55f);
                    foreach(var j in tg){var c=FoeCenter(j);for(int k=0;k<5;k++){var land=c+new Vector2(UnityEngine.Random.Range(-90,90),UnityEngine.Random.Range(-120,60));float d=k*.09f;Projectile(land+new Vector2(-60,-520),land,.28f,d,Blossom(),Color.white,new Vector2(70,70),0,360,PinkGlow,24,()=>Bloom(land,110,0,6));}}
                    PetalRain(70,1.3f);
                    break;
                case "hai":     // Vân Hải Tàng Phong — a sea of clouds rolls in and hides the hero
                    for(int k=0;k<14;k++){float y=FeetY-UnityEngine.Random.Range(0f,260f);Projectile(new Vector2(-100,y),new Vector2(hero.x+UnityEngine.Random.Range(-80,200),y),.5f,k*.03f,Dot(),Cloud,new Vector2(UnityEngine.Random.Range(160f,260f),110),0,0,Color.clear,0);}
                    CloudPuffs(hero,150,10,1.4f,.4f);GhostAt(hero,new Color(1,1,1,.4f),.8f,.3f);
                    PetalRain(12,.8f,0,900);
                    break;
                case "trieu":   // Triều Dương Quán Kiếm — the morning sun: rays rise, the sword drives through
                    SunRays(hero);foreach(var j in tg){Beam(HeroTip(),FoeCenter(j),80,.5f,.2f,new Color(1f,.7f,.55f));Bloom(FoeCenter(j),170,.35f,12);}
                    PinkFlash(.25f,.6f);PetalRain(30,1.2f);
                    break;
                case "lien":    // Liên Hoa Phong Đoạn — lotus: a ring of petals closes on the target into one big flower
                    foreach(var j in tg){var c=FoeCenter(j);PetalOrbit(c,240,16,.9f,true);Bloom(c,190,.75f,16);}
                    PetalRain(30,1f);
                    break;
                case "ngu":     // Ngũ Phong Quy Nhất (Tuyệt Học) — five peaks: five coloured lights converge on one point
                    {
                        Flash(new Color(.1f,.02f,.08f,.55f),1.1f);
                        Color[] five={new Color(1f,.55f,.7f),new Color(.55f,.82f,1f),new Color(.5f,.95f,.7f),new Color(1f,.85f,.4f),Color.white};
                        for(int k=0;k<5;k++){float a=(90+k*72)*Mathf.Deg2Rad;var from=c0+new Vector2(Mathf.Cos(a),-Mathf.Sin(a))*520;Beam(from,c0,46,.5f,k*.1f,five[k]);Spark(from,five[k],140,k*.1f);}
                        Tw.After(.6f,()=>{Bloom(c0,260,0,24);RingFx(c0,Color.white,700,.6f);Tw.Shake(screenLayer,20,.5f);});
                        PetalRain(90,1.5f,0,1920,32);
                    }
                    break;
                case "vanmai":  // Vạn Mai Quy Kiếm (Tuyệt Học) — ten thousand blossoms flow into the sword, released as one beam
                    {
                        Flash(new Color(.25f,.02f,.1f,.5f),1.2f);
                        for(int k=0;k<22;k++){var from=new Vector2(UnityEngine.Random.Range(0f,1920f),UnityEngine.Random.Range(-40f,300f));Projectile(from,HeroTip(),.45f,k*.015f,Blossom(),Color.white,new Vector2(46,46),0,540,Color.clear,0);}
                        Tw.After(.55f,()=>{foreach(var j in tg){Beam(HeroTip(),FoeCenter(j)+new Vector2(200,0),110,.55f,0,PinkDeep);Beam(HeroTip(),FoeCenter(j)+new Vector2(200,0),40,.5f,.03f,Color.white);for(int k=0;k<6;k++)Bloom(FoeCenter(j)+new Vector2(UnityEngine.Random.Range(-100,100),UnityEngine.Random.Range(-130,80)),UnityEngine.Random.Range(100f,160f),.1f+k*.06f,8);}PinkFlash(.35f,.7f);Tw.Shake(screenLayer,22,.55f);});
                        PetalRain(120,1.6f,0,1920,32);
                    }
                    break;
                case "phavan":  // Triều Dương Phá Vân (Tuyệt Học) — the rising sun splits the clouds: a giant gold-pink pillar
                    SunRays(hero);CloudPuffs(c0,220,12,.9f);
                    Tw.After(.35f,()=>{Beam(new Vector2(c0.x,-60),new Vector2(c0.x,FeetY+60),220,.7f,0,new Color(1f,.75f,.55f,.95f));Beam(new Vector2(c0.x,-60),new Vector2(c0.x,FeetY+60),80,.65f,.03f,Color.white);Bloom(c0,280,.15f,24);PinkFlash(.4f,.8f);Tw.Shake(screenLayer,24,.6f);});
                    PetalRain(80,1.5f,0,1920,32);
                    break;
                case "phan":    // Phản Phong Vô Ngân (Tuyệt Học) — a mirror of wind: a wall of light that throws every blow back
                    {
                        var wallAt=HeroTip()+new Vector2(60,-40);
                        for(int k=0;k<3;k++){int kk=k;Tw.After(k*.12f,()=>RingFx(wallAt,new Color(.8f,.9f,1f,.85f),260+kk*90,.6f));}
                        var wall=Spawn(Streak(),wallAt,420,70,new Color(.85f,.92f,1f,.85f));var wrt=wall.rectTransform;wrt.localRotation=Quaternion.Euler(0,0,90);
                        Tw.Run(1.1f,k=>{if(!wrt)return;wall.color=new Color(.85f,.92f,1f,.85f*Mathf.Sin(k*Mathf.PI));},()=>{if(wrt)Destroy(wrt.gameObject);});
                        foreach(var j in tg)Tw.After(.5f,()=>{Spark(wallAt,Color.white,180);PinkArc(FoeCenter(j),420,-15,0);});
                        PetalRain(40,1.2f);
                    }
                    break;
                default:
                    PinkFlash(.18f);foreach(var j in tg){PinkArc(FoeCenter(j),440,-10);Bloom(FoeCenter(j),130,.15f,8);}
                    PetalRain(26,1f);
                    break;
            }
        }
    }
}

// ===== character puppet animation: every fighter leans, squashes, hops and recoils around its feet =====
namespace HoaSon.UI
{
    public partial class GameUI
    {
        static Puppet Pup(RectTransform spr){return spr!=null?spr.GetComponent<Puppet>():null;}
        void HeroAct(string a)
        {
            var p=Pup(heroSprite);if(p!=null){p.Act(a);if(a=="hurt")p.Impact(18,.12f);else if(a=="block")p.Impact(8,.08f);}
            // Short pixel afterimages make fast techniques read as movement, not a sprite swap.
            if(heroSprite!=null&&(a=="thrust"||a=="slash"||a=="heavy"||a=="dodge"))Afterimage(heroSprite,new Vector2(-28,0),a=="dodge"?new Color(.5f,1f,.85f,.55f):new Color(1f,.72f,.82f,.38f));
        }
        void FoeAct(int j,string a)
        {
            if(j<0||j>=enemySprites.Count)return;
            var p=Pup(enemySprites[j]);if(p!=null){p.Act(a);if(a=="hurt"||a=="launch")p.Impact(a=="launch"?14:12,.1f);}
            if(enemySprites[j]!=null&&(a=="attack"||a=="dodge"||a=="launch"))Afterimage(enemySprites[j],new Vector2(24,0),a=="dodge"?new Color(.5f,1f,.85f,.45f):new Color(1f,.45f,.35f,.3f));
        }
        static string CardAction(string id,string group)
        {
            switch(id)
            {
                case "truc":case "diem":case "kiemkhi":case "maidiem":return "thrust";
                case "hoanh":case "lientram":case "hoangtao3":case "hoi":return "slash";
                case "thuong":return "rise";
                case "ha":case "phavan3":case "kiemtam4":return "heavy";
            }
            return group=="Bộ"?"step":group=="Thủ"?"block":group=="Khí"?"cast":"thrust";
        }
    }
    // Frame-based pose animation. A fighter is a flat 2D drawing, so it is NEVER rotated or squashed:
    // each action swaps between pose drawings (Chars/<name>_<pose>.png) while the whole figure only
    // translates (runs, hops, recoils). Missing poses fall back along a chain, ending at the base drawing.
    public class Puppet:MonoBehaviour
    {
        public RectTransform pose;public Image body;public Sprite baseSprite;public string artPath;
        public int dir=1;public float phase;public Vector2 home;public int dashId;public float centerShift,topPad;
        string act="";float t0,dur=1,el;string shown="";bool running;
        float shakeEnd,shakeAmp,shakeDur=1;
        float impactStart,impactEnd,impactAmp,impactDur;
        public void Shake(float amp,float d){shakeAmp=amp;shakeDur=d;shakeEnd=Time.unscaledTime+d;}
        // Deterministic, very short contact recoil. Unlike Shake(), this is stable on the pixel grid.
        public void Impact(float amp=14,float d=.1f){impactStart=Time.unscaledTime;impactDur=d;impactEnd=impactStart+d;impactAmp=amp;}
        // action → frames (start time 0..1, pose); plus translation keys (time, forward, up)
        static readonly Dictionary<string,object[]> Frames=new Dictionary<string,object[]>{
            {"thrust",new object[]{0f,"ready",.22f,"thrust",.72f,""}},
            {"slash",new object[]{0f,"ready",.18f,"slash",.7f,""}},
            {"rise",new object[]{0f,"ready",.2f,"rise",.72f,""}},
            {"heavy",new object[]{0f,"ready",.12f,"jump",.36f,"slam",.78f,""}},
            {"step",new object[]{0f,"run",.68f,""}},
            {"block",new object[]{0f,"ready",.16f,"guard",.82f,""}},
            {"cast",new object[]{0f,"ready",.2f,"cast",.84f,""}},
            {"hurt",new object[]{0f,"hurt",.72f,""}},
            {"dodge",new object[]{0f,"ready",.16f,"dodge",.72f,""}},
            {"attack",new object[]{0f,"ready",.22f,"attack",.72f,""}},
            {"throw",new object[]{0f,"ready",.22f,"throw",.72f,""}},
            {"stagger",new object[]{0f,"hurt",.78f,""}},
            {"launch",new object[]{0f,"hurt",.78f,""}},
            {"spin",new object[]{0f,"ready",.15f,"slash",.35f,"thrust",.58f,"rise",.78f,"cast",.92f,""}},
            {"victory",new object[]{0f,"win",1f,""}},
        };
        static readonly Dictionary<string,float[][]> Move=new Dictionary<string,float[][]>{
            {"thrust",new[]{new float[]{0,0,0},new float[]{.28f,-10,0},new float[]{.42f,26,0},new float[]{.85f,14,0},new float[]{1,0,0}}},
            {"slash",new[]{new float[]{0,0,0},new float[]{.28f,-12,0},new float[]{.45f,24,0},new float[]{.85f,10,0},new float[]{1,0,0}}},
            {"rise",new[]{new float[]{0,0,0},new float[]{.25f,0,-6},new float[]{.5f,10,70},new float[]{.8f,4,24},new float[]{1,0,0}}},
            {"heavy",new[]{new float[]{0,0,0},new float[]{.18f,0,-8},new float[]{.45f,6,120},new float[]{.55f,24,0},new float[]{.85f,12,0},new float[]{1,0,0}}},
            {"step",new[]{new float[]{0,0,0},new float[]{.4f,12,20},new float[]{.75f,6,0},new float[]{1,0,0}}},
            {"block",new[]{new float[]{0,0,0},new float[]{.25f,-14,0},new float[]{.7f,-12,0},new float[]{1,0,0}}},
            {"cast",new[]{new float[]{0,0,0},new float[]{.3f,0,12},new float[]{.7f,0,8},new float[]{1,0,0}}},
            {"hurt",new[]{new float[]{0,0,0},new float[]{.15f,-28,0},new float[]{.5f,-12,0},new float[]{1,0,0}}},
            {"dodge",new[]{new float[]{0,0,0},new float[]{.3f,-44,6},new float[]{.6f,-22,20},new float[]{1,0,0}}},
            {"attack",new[]{new float[]{0,0,0},new float[]{.3f,-14,0},new float[]{.5f,24,0},new float[]{.85f,10,0},new float[]{1,0,0}}},
            {"throw",new[]{new float[]{0,0,0},new float[]{.3f,-10,0},new float[]{.5f,12,0},new float[]{1,0,0}}},
            {"launch",new[]{new float[]{0,0,0},new float[]{.3f,-12,80},new float[]{.65f,-6,30},new float[]{1,0,0}}},
            {"stagger",new[]{new float[]{0,0,0},new float[]{.1f,-16,0},new float[]{.3f,-6,0},new float[]{.5f,-14,0},new float[]{.7f,-4,0},new float[]{1,0,0}}},
            {"spin",new[]{new float[]{0,0,0},new float[]{.25f,16,20},new float[]{.5f,24,10},new float[]{.75f,8,50},new float[]{1,0,0}}},
            {"victory",new[]{new float[]{0,0,0},new float[]{.25f,0,80},new float[]{.5f,0,0},new float[]{.75f,0,60},new float[]{1,0,0}}},
        };
        static readonly Dictionary<string,float> Dur=new Dictionary<string,float>{{"thrust",.42f},{"slash",.5f},{"rise",.55f},{"heavy",.7f},{"step",.35f},{"block",.45f},{"cast",.6f},{"hurt",.42f},{"dodge",.4f},{"attack",.42f},{"throw",.42f},{"stagger",1.1f},{"launch",.6f},{"spin",.7f},{"victory",1f}};
        // a missing pose falls back to the next one in its chain
        static readonly Dictionary<string,string[]> Fallback=new Dictionary<string,string[]>{
            {"ready",new[]{"ready"}},{"thrust",new[]{"thrust","attack","atk"}},{"slash",new[]{"slash","attack","atk"}},{"rise",new[]{"rise","slash","attack","atk"}},
            {"jump",new[]{"jump","ready"}},{"slam",new[]{"slam","slash","attack","atk"}},{"run",new[]{"run"}},{"guard",new[]{"guard","def"}},
            {"dodge",new[]{"dodge","guard","def"}},{"cast",new[]{"cast"}},{"hurt",new[]{"hurt"}},{"attack",new[]{"attack","slash","atk"}},
            {"throw",new[]{"throw","attack","atk"}},{"win",new[]{"win","cast"}}};
        readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        Sprite PoseSprite(string p)
        {
            if(string.IsNullOrEmpty(p)||string.IsNullOrEmpty(artPath))return null;
            Sprite s;if(cache.TryGetValue(p,out s))return s;
            string[] chain;if(!Fallback.TryGetValue(p,out chain))chain=new[]{p};
            foreach(var c in chain){s=Art.Has("Chars/"+artPath+"_"+c)?Art.Get("Chars/"+artPath+"_"+c):null;if(s!=null)break;}
            cache[p]=s;return s;
        }
        public bool HasPoses{get{return PoseSprite("ready")!=null||PoseSprite("attack")!=null||PoseSprite("hurt")!=null;}}
        public void Act(string a)
        {
            if(!Dur.ContainsKey(a))return;
            if(a=="hurt"&&(act=="stagger"||act=="heavy")&&el<dur*.8f)return; // a stagger or a big swing is not cut short by a small hit
            act=a;dur=Dur[a];t0=Time.unscaledTime;el=0;
        }
        public void SetRunning(bool on){running=on;}
        void Show(string p)
        {
            if(p==shown||body==null)return;shown=p;
            var spr=p==""?null:PoseSprite(p);var target=spr??baseSprite;
            if(body.sprite==target)return;
            body.sprite=target;
            float h=pose.sizeDelta.y,w=h*target.rect.width/target.rect.height;
            var brt=body.rectTransform;brt.sizeDelta=new Vector2(w,h);brt.anchoredPosition=new Vector2(pose.sizeDelta.x/2,-h/2);
            // rim light: use the pose's own rim if it exists, otherwise hide it while a pose is shown
            var imgs=pose.GetComponentsInChildren<Image>(true);
            if(imgs.Length>1&&imgs[0]!=body&&imgs[0].GetComponent<PixAnim>()==null)
            {
                var rim=imgs[0];string rimName=spr!=null&&spr.name.StartsWith("Chars/")?"Rim/"+spr.name.Substring(6):"Rim/"+artPath+"_"+p; // the pose actually shown (after fallback)
                Sprite rs=spr!=null?(Art.Has(rimName)?Art.Get(rimName):null)
                    :Art.Has("Rim/"+artPath+"_base")?Art.Get("Rim/"+artPath+"_base"):Art.Get("Rim/"+artPath); // base pose: the padded rim that matches the padded canvas
                rim.enabled=rs!=null;
                if(rs!=null){rim.sprite=rs;float rw=w*rs.rect.width/target.rect.width,rh=h*rs.rect.height/target.rect.height;rim.rectTransform.sizeDelta=new Vector2(rw,rh);rim.rectTransform.anchoredPosition=new Vector2(pose.sizeDelta.x/2,-h/2);}
            }
        }
        void Update()
        {
            if(pose==null)return;
            float t=Time.unscaledTime;
            float ox=0,oy=Pix.On?0:1.5f*Mathf.Sin(t*1.8f+phase); // idle: a breath-sized bob, no rotation, no squash (pixel: đứng yên, không trượt lệch ô)
            string want=running?"run":"";
            if(act!="")
            {
                el+=Time.unscaledDeltaTime*Tw.Speed;float k=Mathf.Clamp01(el/dur);
                var fr=Frames[act];for(int i=0;i+1<fr.Length;i+=2)if(k>=(float)fr[i])want=(string)fr[i+1];
                float[] f;if(Sample(Move[act],k,out f)){ox+=f[1];oy+=f[2];}
                if(k>=1){act="";want=running?"run":"";}
            }
            Show(want);
            if(t<shakeEnd){float amp=shakeAmp*(shakeEnd-t)/shakeDur;ox+=UnityEngine.Random.Range(-amp,amp);oy+=UnityEngine.Random.Range(-amp*.3f,amp*.3f);}
            if(t<impactEnd)
            {
                float k=Mathf.Clamp01((t-impactStart)/Mathf.Max(.001f,impactDur));
                float envelope=1-Mathf.SmoothStep(0,1,k);
                ox+=Mathf.Sin((t-impactStart)*86f)*impactAmp*envelope;
                oy+=Mathf.Abs(Mathf.Cos((t-impactStart)*43f))*impactAmp*.22f*envelope;
            }
            pose.localRotation=Quaternion.identity;pose.localScale=Vector3.one;
            if(Pix.On){ox=Pix.Snap(ox);oy=Pix.Snap(oy);} // nhân vật pixel chỉ dịch theo từng ô
            pose.anchoredPosition=new Vector2(pose.sizeDelta.x/2+ox*dir,-pose.sizeDelta.y+oy);
        }
        static bool Sample(float[][] keys,float k,out float[] r)
        {
            r=keys[keys.Length-1];
            for(int i=1;i<keys.Length;i++)if(k<=keys[i][0])
            {
                var a=keys[i-1];var b=keys[i];float u=(k-a[0])/Mathf.Max(.0001f,b[0]-a[0]);u=u*u*(3-2*u);
                r=new float[3];for(int j=0;j<3;j++)r[j]=Mathf.Lerp(a[j],b[j],u);return true;
            }
            return true;
        }
    }
}

// ===== melee dashes and ranged projectiles: every blow visibly travels to its target =====
namespace HoaSon.UI
{
    public partial class GameUI
    {
        const float Arrive=.16f; // time from "card fires" to the blow landing (dash or projectile flight)
        static bool IsRangedCard(string id){return id=="kiemkhi";}
        // melee: run to the target (dx px along the floor), hold for the strike, run back home
        void DashStrike(RectTransform w,float dx,float delay,float go=.15f,float hold=.22f,float back=.24f)
        {
            var p=Pup(w);if(p==null||w==null)return;
            Tw.After(delay,()=>{
                if(!w)return;int id=++p.dashId;float total=go+hold+back;
                Afterimage(w,Vector2.zero,new Color(1,1,1,.45f));
                DustPuff(new Vector2(SpriteCenter(w).x,FeetY),dx>0?-1:1);
                Tw.Run(total,k=>{if(!w||p.dashId!=id)return;float t=k*total;
                    float f=t<go?Tw.OutCubic(t/go):t<go+hold?1:1-Tw.InOut((t-go-hold)/back);
                    float hop=t<go?Mathf.Sin(t/go*Mathf.PI)*22:t>go+hold?Mathf.Sin((t-go-hold)/back*Mathf.PI)*16:0;
                    w.anchoredPosition=p.home+new Vector2(dx*f,hop);
                    if(t<go&&UnityEngine.Random.value<.5f)SpeedLine(SpriteCenter(w),dx>0?-1:1);
                },()=>{if(w&&p.dashId==id)w.anchoredPosition=p.home;});
            });
        }
        // ---- choreography: plan who runs where for the whole frame first, so fighters that strike on
        // consecutive beats (hero chaining blows, an enemy combo, or a back-and-forth exchange) stay at the
        // target and only walk back after the last blow.
        void Choreograph(List<BeatEvent> evs,float step,int lastBeat)
        {
            var s=game.beat.s;int n=s.enemies.Count;
            float heroOff=0;var foeOff=new float[n];var dead=new bool[n];
            Func<BeatEvent,bool> heroMelee=e=>e.kind=="fire"&&(e.amount>0||e.enemy!=-1)&&!(e.id!=null&&IsRangedCard(e.id));
            Func<BeatEvent,bool> foeMelee=e=>(e.kind=="hit"||e.kind=="trade"||e.kind=="block"||e.kind=="dodge")&&e.enemy>=0&&e.enemy<n&&RangedStyle(e.id,e.text)==null;
            Func<int,List<int>> targetsOf=null;
            Func<BeatEvent,List<int>> tg=e=>e.enemy==-2?Enumerable.Range(0,n).Where(z=>!dead[z]).ToList():e.enemy>=0&&e.enemy<n?new List<int>{e.enemy}:new List<int>();
            Func<int,float> foeX=j=>EnemyFeet(j,n).x+foeOff[j];
            for(int b=1;b<=lastBeat;b++)
            {
                float t0=(b-1)*step;
                var now=evs.Where(e=>e.beat==b).ToList();var next=evs.Where(e=>e.beat==b+1).ToList();
                // hero blow
                var hf=now.FirstOrDefault(heroMelee);
                List<int> hTargets=hf!=null?tg(hf):new List<int>();
                if(hf!=null&&hTargets.Count>0)
                {
                    float tx=hTargets.Average(j=>foeX(j));float want=tx-200-HeroFeet.x;
                    if(Mathf.Abs(want-heroOff)>40){GoTo(heroSprite,want,t0,.15f);heroOff=want;}
                }
                // enemy blows: run to wherever the hero is standing, or strike in place if already face to face
                foreach(var e in now.Where(foeMelee))
                {
                    int j=e.enemy;if(dead[j])continue;
                    float heroX=HeroFeet.x+heroOff;
                    if(Mathf.Abs(foeX(j)-heroX)>270){float want=heroX+210-EnemyFeet(j,n).x;GoTo(enemySprites[j],want,t0+.22f,.15f);foeOff[j]=want;}
                }
                foreach(var e in now.Where(z=>z.kind=="kill"&&z.enemy>=0&&z.enemy<n))dead[e.enemy]=true;
                // who stays for the next beat?
                bool heroNext=next.Any(heroMelee);
                var adj=Enumerable.Range(0,n).Where(j=>!dead[j]&&Mathf.Abs(foeX(j)-(HeroFeet.x+heroOff))<=270).ToList();
                bool exchange=next.Any(e=>foeMelee(e)&&adj.Contains(e.enemy));
                if(heroOff!=0&&!(heroNext||exchange)){GoTo(heroSprite,0,t0+.42f,.24f);heroOff=0;}
                for(int j=0;j<n;j++)
                {
                    if(foeOff[j]==0||dead[j])continue;
                    bool again=next.Any(e=>foeMelee(e)&&e.enemy==j);
                    bool hit=next.Any(e=>heroMelee(e)&&tg(e).Contains(j));
                    if(!(again||hit)){GoTo(enemySprites[j],0,t0+.6f,.24f);foeOff[j]=0;}
                }
            }
            float end=lastBeat*step;
            if(heroOff!=0)GoTo(heroSprite,0,end,.24f);
            for(int j=0;j<n;j++)if(foeOff[j]!=0&&!dead[j])GoTo(enemySprites[j],0,end+.05f,.24f);
        }
        // run (or walk back) to an offset from home; cancels any earlier move of the same fighter
        void GoTo(RectTransform w,float off,float delay,float dur)
        {
            var p=Pup(w);if(p==null||w==null)return;
            Tw.After(delay,()=>{
                if(!w||w.GetComponent<Dying>()!=null)return;int id=++p.dashId;
                float from=w.anchoredPosition.x-p.home.x;float dist=off-from;
                if(Mathf.Abs(dist)>100){Afterimage(w,Vector2.zero,new Color(1,1,1,.4f));DustPuff(new Vector2(SpriteCenter(w).x,FeetY),dist>0?-1:1);}
                bool back=Mathf.Abs(off)<1;
                p.SetRunning(true);
                Tw.Run(dur,k=>{if(!w||p.dashId!=id)return;
                    float f=back?Tw.InOut(k):Tw.OutCubic(k);
                    w.anchoredPosition=p.home+new Vector2(from+dist*f,Mathf.Sin(k*Mathf.PI)*(back?14:22));
                    if(!back&&Mathf.Abs(dist)>100&&UnityEngine.Random.value<.5f)SpeedLine(SpriteCenter(w),dist>0?-1:1);
                },()=>{if(w&&p.dashId==id){w.anchoredPosition=p.home+new Vector2(off,0);p.SetRunning(false);}});
            });
        }
        void ResetFighters()
        {
            var all=new List<RectTransform>{heroSprite};all.AddRange(enemySprites);
            foreach(var w in all){var p=Pup(w);if(w&&p!=null&&w.GetComponent<Dying>()==null){p.dashId++;w.anchoredPosition=p.home;p.SetRunning(false);}}
        }
        void DustPuff(Vector2 at,int back)
        {
            for(int i=0;i<7;i++)
            {
                float sz=UnityEngine.Random.Range(26f,48f);var img=Spawn(Dot(),at+new Vector2(UnityEngine.Random.Range(-30,30),-10),sz,sz*.7f,new Color(.8f,.72f,.6f,.55f));
                var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;float vx=back*UnityEngine.Random.Range(40f,120f),vy=UnityEngine.Random.Range(10f,40f);
                Tw.Run(.5f,k=>{if(!rt)return;rt.anchoredPosition=p0+new Vector2(vx*k,vy*k);float sc=1+k;rt.localScale=new Vector3(sc,sc,1);img.color=new Color(.8f,.72f,.6f,.55f*(1-k));},()=>{if(rt)Destroy(rt.gameObject);});
            }
        }
        void SpeedLine(Vector2 at,int back)
        {
            var img=Spawn(Streak(),at+new Vector2(back*80,UnityEngine.Random.Range(-140f,120f)),UnityEngine.Random.Range(140f,240f),10,new Color(1,1,1,.6f));var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;
            Tw.Run(.18f,k=>{if(!rt)return;rt.anchoredPosition=p0+new Vector2(back*120*k,0);img.color=new Color(1,1,1,.6f*(1-k));},()=>{if(rt)Destroy(rt.gameObject);});
        }
        // generic projectile with an arc, optional spin and a fading trail
        void Projectile(Vector2 from,Vector2 to,float dur,float delay,Sprite spr,Color c,Vector2 size,float arc,float spin,Color trail,float trailSize,Action onHit=null,bool face=false)
        {
            Tw.After(delay,()=>{
                var img=Spawn(spr,from,size.x,size.y,c);var rt=img.rectTransform;Vector2 a0=rt.anchoredPosition;Vector2 d=new Vector2(to.x-from.x,-(to.y-from.y));
                float last=-1;Vector2 prev=a0;
                Tw.Run(dur,k=>{if(!rt)return;Vector2 pos=a0+d*k+new Vector2(0,arc*4*k*(1-k));
                    if(face){Vector2 v=pos-prev;if(v.sqrMagnitude>.01f)rt.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);}
                    else rt.localRotation=Quaternion.Euler(0,0,spin*k);
                    prev=pos;rt.anchoredPosition=pos;
                    if(trailSize>0&&k-last>.06f){last=k;var tr=K.Img(fxLayer,Dot(),0,0,trailSize,trailSize,trail);var trt=tr.rectTransform;trt.anchoredPosition=pos;Tw.Run(.3f,q=>{if(!trt)return;tr.color=new Color(trail.r,trail.g,trail.b,trail.a*(1-q));float sc=1-q*.6f;trt.localScale=new Vector3(sc,sc,1);},()=>{if(trt)Destroy(trt.gameObject);});}
                },()=>{if(rt)Destroy(rt.gameObject);if(onHit!=null)onHit();});
            });
        }
        // hero's ranged sword-light: a pink crescent flies blade-first, shedding petals
        void PinkCrescent(Vector2 from,Vector2 to,float dur)
        {
            Projectile(from,to,dur,0,Art.UI("fx_slash"),PinkLight,new Vector2(220,120),20,0,PinkGlow,40,null,true);
            for(int i=0;i<6;i++){float k=i/6f;PetalFly(Vector2.Lerp(from,to,k),new Vector2(UnityEngine.Random.Range(-40f,40f),UnityEngine.Random.Range(20f,80f)),1.2f,22,k*dur);}
        }

        // ---- how each enemy blow reaches the hero
        static string RangedStyle(string kind,string name)
        {
            name=name??"";kind=kind??"";
            if(name.Contains("châm"))return "needle";
            if(name.Contains("Sương")||name.Contains("sương"))return "fog";
            if(kind=="poison")return "flask";
            if(name.Contains("Chấn"))return "shock";
            if(name.Contains("Chưởng phong"))return "palm";
            if(kind=="overload")return "blood";
            if(kind=="area")return "palm";
            return null;
        }
        void EnemyAttackFx(BeatEvent ev,float t0)
        {
            int j=ev.enemy;if(j<0||j>=enemySprites.Count||!enemySprites[j])return;
            var s=game.beat.s;
            string style=RangedStyle(ev.id,ev.text);
            Vector2 heroC=SpriteCenter(heroSprite)+new Vector2(0,0);
            var foeFeet=EnemyFeet(j,s.enemies.Count);
            if(style==null)
            {
                // melee: Choreograph() already moves the enemy (runs over, or strikes in place if already adjacent / chaining)
                Tw.After(t0+.22f,()=>{FoeAct(j,"attack");Sfx.Play("hover",.6f,.7f);});
                Tw.After(t0+.37f,()=>{heroC=SpriteCenter(heroSprite);Sfx.Play("slash",.8f,.8f);if(Pix.On&&PixAt(j%2==0?"slash_dark":"claw_dark",new Vector2(heroC.x+300,FeetY),true)!=null)return;var fx=Spawn(Art.UI("fx_slash"),heroC,360,180,new Color(1f,.75f,.7f,.9f));var rt=fx.rectTransform;rt.localRotation=Quaternion.Euler(0,0,180+UnityEngine.Random.Range(-20,20));var g=fx.gameObject.AddComponent<CanvasGroup>();Tw.Scale(rt,.6f,1.1f,.2f);Tw.Fade(g,1,0,.3f,.05f,()=>{if(fx)Destroy(fx.gameObject);});});
                return;
            }
            Tw.After(t0,()=>RangedAttack(j,style)); // positions are read when the beat starts (the hero may be standing elsewhere)
        }
        void RangedAttack(int j,string style)
        {
            if(j<0||j>=enemySprites.Count||!enemySprites[j])return;
            var s=game.beat.s;float t0=0;
            Vector2 heroC=SpriteCenter(heroSprite);Vector2 heroFeet=new Vector2(heroC.x,FeetY);
            var foeFeet=new Vector2(SpriteCenter(enemySprites[j]).x,FeetY);
            Vector2 from=FoeCenter(j)+new Vector2(-90,-20);
            Tw.After(t0+.12f,()=>FoeAct(j,style=="shock"?"heavy":"throw"));
            switch(style)
            {
                case "needle":   // Ám châm / Độc châm: three needles fly straight and fast
                    for(int k=0;k<3;k++){var off=new Vector2(0,(k-1)*26);Projectile(from+off,heroC+off*1.5f,.14f,t0+.22f+k*.025f,null,new Color(.85f,1f,.8f),new Vector2(56,5),0,0,new Color(.5f,.95f,.4f,.7f),12,null,true);}
                    Tw.After(t0+.37f,()=>Burst(heroC,new Color(.6f,1f,.5f),8,160,8,.35f,200));
                    break;
                case "flask":    // Pha độc: a vial is lobbed and shatters into a poison cloud
                    Projectile(from+new Vector2(0,-40),heroC,.24f,t0+.14f,Dot(),new Color(.45f,.85f,.35f),new Vector2(34,34),170,720,new Color(.4f,.8f,.3f,.5f),18,
                        ()=>{Burst(heroC,new Color(.45f,.9f,.35f,.8f),16,220,20,.6f,60);RingFx(heroC,new Color(.5f,.95f,.4f,.8f),300,.45f);PoisonCloud(heroC);});
                    break;
                case "fog":      // Sương độc: a green fog rolls across the floor onto the hero
                    for(int k=0;k<16;k++){float y=UnityEngine.Random.Range(-160f,120f),sz=UnityEngine.Random.Range(90f,170f);Projectile(from+new Vector2(0,y*.5f),heroC+new Vector2(UnityEngine.Random.Range(-80,80),y),.3f,t0+.06f+k*.012f,Dot(),new Color(.45f,.8f,.35f,.32f),new Vector2(sz,sz*.7f),0,0,Color.clear,0);}
                    Tw.After(t0+.38f,()=>PoisonCloud(heroC));
                    break;
                case "shock":    // Chấn địa: the ground cracks in a wave from the enemy to the hero
                    Tw.After(t0+.2f,()=>Tw.Shake(screenLayer,8,.25f));
                    for(int k=0;k<9;k++){float f=k/8f;var at=new Vector2(Mathf.Lerp(foeFeet.x-60,heroFeet.x+40,f),FeetY-6);float dl=t0+.2f+f*.18f;Tw.After(dl,()=>{DustPuff(at,0);var cr=Spawn(Streak(),at,120,14,new Color(.25f,.18f,.12f,.8f));var crt=cr.rectTransform;crt.localRotation=Quaternion.Euler(0,0,UnityEngine.Random.Range(-15,15));Tw.Run(.5f,q=>{if(crt)cr.color=new Color(.25f,.18f,.12f,.8f*(1-q));},()=>{if(crt)Destroy(crt.gameObject);});});}
                    Tw.After(t0+.38f,()=>{Tw.Shake(screenLayer,14,.3f);Burst(new Vector2(heroFeet.x,FeetY-20),new Color(.6f,.5f,.4f),14,260,16,.5f,400);});
                    break;
                case "palm":     // Chưởng phong: a crescent of palm-wind flies at the hero
                    Projectile(from,heroC,.2f,t0+.18f,Art.UI("fx_slash"),new Color(.85f,.75f,1f,.95f),new Vector2(260,150),0,0,new Color(.7f,.5f,1f,.5f),50,()=>RingFx(heroC,new Color(.75f,.55f,1f,.8f),340,.4f),true);
                    break;
                case "blood":    // huyết khí: a blood-red orb with a dark trail
                    Projectile(from,heroC,.2f,t0+.18f,Dot(),new Color(1f,.25f,.2f),new Vector2(54,54),40,0,new Color(.55f,.05f,.05f,.6f),30,()=>{Burst(heroC,new Color(.9f,.15f,.12f),14,240,12,.5f,250);RingFx(heroC,new Color(1f,.3f,.25f,.8f),300,.4f);});
                    break;
            }
        }
        void PoisonCloud(Vector2 at)
        {
            for(int i=0;i<10;i++)
            {
                float sz=UnityEngine.Random.Range(60f,120f);var img=Spawn(Dot(),at+new Vector2(UnityEngine.Random.Range(-80,80),UnityEngine.Random.Range(-90,60)),sz,sz,new Color(.45f,.85f,.35f,.0f));var rt=img.rectTransform;Vector2 p0=rt.anchoredPosition;float vy=UnityEngine.Random.Range(10f,40f);
                Tw.Run(1.1f,k=>{if(!rt)return;rt.anchoredPosition=p0+new Vector2(0,vy*k);img.color=new Color(.45f,.85f,.35f,.35f*Mathf.Sin(k*Mathf.PI));float sc=1+k*.5f;rt.localScale=new Vector3(sc,sc,1);},()=>{if(rt)Destroy(rt.gameObject);},i*.03f);
            }
            HitTint(heroSprite,new Color(.6f,1f,.55f),.6f);
        }
    }
}
