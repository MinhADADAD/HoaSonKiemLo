using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HoaSon
{
    public class CombatEngine
    {
        public readonly GameData data;
        public readonly Run run;
        public Combat s;
        public int Revision { get; private set; }
        readonly List<int> selectedPositions=new List<int>();
        readonly BalanceProfile rules;
        public CombatEngine(GameData d,Run r,Combat c)
        {
            data=d;
            run=r;
            s=c;
            rules=r.balance??BalanceProfile.Legacy();
        }
        public static Combat Start(GameData d,Run r,IEnumerable<string> ids)
        {
            var c=new Combat
            {
                hp=r.hp,rng=r.rng
            }
            ;
            c.draw=r.deck.Select(x=>new Card(x.id)
            {
                upgraded=x.upgraded,sealed1=x.sealed1
            }
            ).ToList();
            for(int i=c.draw.Count-1;i>0;i--)
            {
                int j=Dice.Next(ref c.rng,i+1);
                var t=c.draw[i];
                c.draw[i]=c.draw[j];
                c.draw[j]=t;
            }
            foreach(var id in ids)
            {
                var e=d.Enemy(id);
                int hp=(r.balance??BalanceProfile.Legacy()).Health(e.hp);
                hp=Mathf.RoundToInt(hp*Ascension.HpScale(r,e));
                c.enemies.Add(new Enemy
                {
                    id=id,hp=hp,maxHp=hp,posture=e.posture,maxPosture=e.posture,block=e.block,dodge=e.dodge,boss=e.boss,elite=e.elite
                }
                );
            }
            var engine=new CombatEngine(d,r,c);
            foreach(var e in c.enemies)engine.NewIntent(e);
            engine.Draw(7);
            if(Inventory.Equipped(r,"mirror"))c.block+=Inventory.Boosted(d,r,"mirror")?9:6;
            if(Inventory.Equipped(r,"bracer"))c.block+=Inventory.Boosted(d,r,"bracer")?7:4;
            if(Inventory.Equipped(r,"eye")){engine.Yi(2);c.hp=Math.Max(1,c.hp-3);}
            if(Inventory.SetActive(d,r,"trieu"))engine.Yi(2);
            if(Inventory.SetActive(d,r,"mai"))foreach(var e in c.enemies)e.flowers=Math.Max(e.flowers,1);
            engine.Log("Đọc Ý Đồ. Chọn Thẻ Thức theo thứ tự, rồi Thực Thi.");
            return c;
        }
        public CombatEngine Clone()
        {
            return new CombatEngine(data,run,s.Copy());
        }
        public void Log(string t)
        {
            s.log.Add(t);
            if(s.log.Count>70)s.log.RemoveAt(0);
        }
        public void Draw(int n)
        {
            Revision++;
            for(int i=0;i<n&&s.hand.Count+s.chain.Count<9;i++)
            {
                if(s.draw.Count==0)
                {
                    s.draw.AddRange(s.discard);
                    s.discard.Clear();
                    for(int k=s.draw.Count-1;k>0;k--)
                    {
                        int j=Dice.Next(ref s.rng,k+1);
                        var x=s.draw[k];
                        s.draw[k]=s.draw[j];
                        s.draw[j]=x;
                    }
                }
                if(s.draw.Count==0)break;
                s.hand.Add(s.draw[0]);
                s.draw.RemoveAt(0);
            }
        }
        public void Select(int i)
        {
            if(i<0||i>=s.hand.Count||s.chain.Count>=5)return;
            Revision++;
            selectedPositions.Add(i);
            s.chain.Add(s.hand[i]);
            s.hand.RemoveAt(i);
        }
        public void Cancel()
        {
            while(s.chain.Count>0)Undo();
        }
        public bool Undo()
        {
            if(s.chain.Count==0)return false;
            Revision++;
            int last=s.chain.Count-1;
            int position=selectedPositions.Count==s.chain.Count?selectedPositions[last]:s.hand.Count;
            s.hand.Insert(Math.Min(position,s.hand.Count),s.chain[last]);
            s.chain.RemoveAt(last);
            if(selectedPositions.Count>0)selectedPositions.RemoveAt(selectedPositions.Count-1);
            return true;
        }
        // Take one card out of the chain (any slot). Later cards keep their order and slide down one slot.
        public bool RemoveAt(int idx)
        {
            if(idx<0||idx>=s.chain.Count)return false;
            var later=new List<Card>();
            while(s.chain.Count>idx+1){later.Insert(0,s.chain[s.chain.Count-1]);Undo();}
            Undo();
            foreach(var c in later){int h=s.hand.IndexOf(c);if(h>=0)Select(h);}
            return true;
        }
        public IEnumerable<MoveDef> Available()
        {
            return data.moves.Where(m=>m.ultimate?m.id==run.ultimate:run.learned.Contains(m.id));
        }
        public bool Matches(MoveDef m,bool prefix=false)
        {
            if(prefix?s.chain.Count>m.slots.Length:s.chain.Count!=m.slots.Length)return false;
            for(int i=0;i<s.chain.Count;i++)if(!m.slots[i].Split('|').Contains(s.chain[i].id))return false;
            return true;
        }
        public MoveDef Matched()
        {
            return Available().FirstOrDefault(m=>Matches(m));
        }
        public bool CanContinue(Card c)
        {
            return Available().Any(m=>Matches(m,true)&&m.slots.Length>s.chain.Count&&m.slots[s.chain.Count].Split('|').Contains(c.id));
        }
        public int Beats(MoveDef m)
        {
            if(m==null&&s.chain.Count==1&&s.chain[0].id=="tamnhan")return 0;
            int n=m==null?1:m.beats;
            if(m!=null&&!m.ultimate&&s.buff=="Nhất Niệm")n=Math.Max(1,n-1);
            if(s.chain.Count>=4&&Inventory.Equipped(run,"heavy"))n++;
            return n;
        }
        public string Error(int target)
        {
            if(s.hp<=0||s.enemies.All(e=>e.hp<=0))return "Trận chiến đã kết thúc.";
            if(s.chain.Count==0)return "Chọn ít nhất một Thẻ Thức.";
            if(target<0||target>=s.enemies.Count||s.enemies[target].hp<=0)return "Chọn mục tiêu còn sống.";
            var m=Matched();
            if(s.chain.Count>1&&m==null)return "Chuỗi chưa khớp kiếm pháp đã học. Tab: tra cứu; Esc: trả thẻ.";
            if(m==null)
            {
                string id=s.chain[0].id;
                if(id=="kiemkhi"&&s.qi<1)return "Kiếm Khí cần 1 Nội Lực.";
                if(id=="tamnhan"&&s.eyeUsed)return "Tâm Nhãn chỉ dùng 1 lần mỗi trận.";
                return "";
            }
            if(m.ultimate&&s.buff!="")return "Kiếm Ngộ và Tuyệt Học loại trừ nhau. Dùng cường hóa cho chiêu thường trước.";
            if(m.ultimate&&s.heart==0)return "Tuyệt Học cần 1 Kiếm Tâm.";
            int cost=Cost(m);
            if(s.qi<cost)return "Thiếu Nội Lực: cần "+cost+".";
            if(m.id=="phavan"&&s.reverse>=2)return "Khí Nghịch quá cao (cần dưới 2).";
            if(m.effect=="greatcounter"&&!Direct(s.enemies[target]))return "Phản Phong cần Ý Đồ tấn công trực diện.";
            return "";
        }
        // Balance tooling only: switches off named card effects ("card:id" / "imp:id").
        public static readonly HashSet<string> Disabled=new HashSet<string>();
        // Combo hint: after adding this card, how many more cards complete a learned move (0 = completes now).
        // Only counts moves whose remaining slots can still be filled from the rest of the hand; -1 = no route.
        public int StepsAfter(Card c)
        {
            if(s.chain.Count==0||s.chain.Count>=5)return -1;
            int best=-1;
            foreach(var m in Available())
            {
                if(m.slots.Length<=s.chain.Count||!Matches(m,true))continue;
                if(!m.slots[s.chain.Count].Split('|').Contains(c.id))continue;
                var pool=s.hand.Where(x=>x!=c).Select(x=>x.id).ToList();
                bool ok=true;
                for(int k=s.chain.Count+1;k<m.slots.Length&&ok;k++)
                {
                    var opts=m.slots[k].Split('|');
                    var hit=pool.FirstOrDefault(id=>opts.Contains(id));
                    if(hit==null)ok=false;else pool.Remove(hit);
                }
                if(!ok)continue;
                int rem=m.slots.Length-s.chain.Count-1;
                if(best<0||rem<best)best=rem;
            }
            return best;
        }
        public int Cost(MoveDef m)
        {
            int cost=m.cost;
            if(!m.ultimate&&s.buff=="Vô Ngã")cost-=2;
            if(s.chain.Any(c=>c.id=="tu"))cost-=1;
            return Math.Max(0,cost);
        }
        public static int IntentDamage(Enemy e)
        {
            return e.kind=="attack"||e.kind=="bleed"||e.kind=="overload"||e.kind=="counter"||e.kind=="final"||e.kind=="area"?e.damage:0;
        }
        Enemy Nearest()
        {
            return s.enemies.Where(z=>z.hp>0&&IntentDamage(z)>0).OrderBy(z=>z.countdown).FirstOrDefault();
        }
        public bool Empower(string name)
        {
            if(s.heart!=1||s.buff!="")return false;
            if(name!="Nhất Niệm"&&name!="Vô Ngã"&&name!="Minh Kiếm")return false;
            Revision++;
            s.heart=0;
            s.buff=name;
            Log("Kiếm Tâm → "+name+". Chỉ cường hóa chiêu thường.");
            return true;
        }
        public void Yi(int n)
        {
            Revision++;
            if(s.seal>0)n=Math.Max(0,n-1);
            if(s.heart>0)return;
            s.yi=Math.Min(6,s.yi+n);
            if(s.yi>=6)
            {
                s.yi=0;
                s.heart=1;
                Log("Kiếm Ý viên mãn → KIẾM TÂM.");
            }
        }
        public bool Swap()
        {
            if(s.swap<1||s.chain.Count<1||s.chain.Count>2)return false;
            Revision++;
            selectedPositions.Clear();
            s.swap=0;
            int n=s.chain.Count;
            s.discard.AddRange(s.chain);
            s.chain.Clear();
            Draw(n);
            Log("Biến Thế: đổi "+n+" lá, 0 Nhịp.");
            return true;
        }
        public static bool Direct(Enemy e)
        {
            return e.kind=="attack"||e.kind=="bleed"||e.kind=="overload"||e.kind=="counter"||e.kind=="final";
        }
        void Reverse(int n)
        {
            s.reverse=Math.Max(0,s.reverse+n);
            if(s.reverse>=3&&!s.qibookUsed&&Inventory.Equipped(run,"qibook"))
            {
                s.qibookUsed=true;
                s.reverse=1;
                Yi(2);
                Log("Nghịch Khí Quyết: hóa Nội Thương thành +2 Kiếm Ý.");
                return;
            }
            if(s.reverse>=3)
            {
                s.hp-=8;
                s.injury++;
                s.maxQi=Math.Max(1,5-s.injury);
                s.qi=Math.Min(s.qi,s.maxQi);
                s.reverse=1;
                Log("Nội Thương: -8 Sinh lực, Nội Lực tối đa -1.");
            }
        }
        public void Break(Enemy e,int n)
        {
            if(e.hp<=0||n<=0)return;
            Revision++;
            e.posture-=n;
            if(e.posture>0)return;
            e.block=0;
            e.dodge=0;
            e.opening=true;
            e.breaks++;
            Yi(1);
            if(s.extendOpening)e.extraOpening=true;
            if(s.shatter&&e.kind!="final")
            {
                e.kind="recover";
                e.damage=0;
                e.amount=0;
                e.intentName="Thế bị phá";
                Log("Phá Thế: Ý Đồ bị hủy.");
            }
            if(s.heals<2&&Inventory.Linked(data,run,"bloodtassel"))
            {
                s.heals++;
                s.hp=Math.Min(run.maxHp,s.hp+3);
                Log("Huyết Ngọc Kiếm Tuệ: +3 Sinh lực.");
            }
            if(!e.delayed)
            {
                e.countdown++;
                e.delayed=true;
                Log(e.id+": Thất Thế, +1 Nhịp (Định Nhịp). ");
            }
            else Log("Thất Thế: Ý Đồ đã Định Nhịp, không trì hoãn thêm.");
            if(e.kind=="poison")
            {
                e.kind="recover";
                e.damage=0;
                e.amount=0;
                e.intentName="Pha độc bị ngắt";
            }
            if(e.kind=="final")
            {
                e.kind="recover";
                e.damage=0;
                e.amount=0;
                e.intentName="Tẩu Hỏa — sơ hở";
                s.playerDamage+=Math.Min(Math.Max(0,e.hp),e.maxHp/10);
                e.hp-=e.maxHp/10;
            }
            e.maxPosture=data.Enemy(e.id).posture+(e.boss?Mathf.CeilToInt(data.Enemy(e.id).posture*.25f*e.breaks):0);
            e.posture=e.maxPosture;
        }
        int Damage(Enemy e,int amount,float pierce,int hits,bool sure=false)
        {
            if(e.hp<=0||amount<=0)return 0;
            int dealt=0;
            for(int h=0;h<hits;h++)
            {
                int part=amount/hits+(h<amount%hits?1:0);
                if(e.dodge>0&&!sure)
                {
                    e.dodge=0;
                    Log(e.id+" né một đòn.");
                    continue;
                }
                int bypass=Mathf.FloorToInt(part*pierce),absorb=Math.Min(e.block,part-bypass);
                e.block-=absorb;
                int v=part-absorb;
                s.playerDamage+=Math.Min(e.hp,v);
                e.hp=Math.Max(0,e.hp-v);
                dealt+=v;
            }
            return dealt;
        }
        public bool Execute(int target)
        {
            string error=Error(target);
            if(error!="")
            {
                Log(error);
                return false;
            }
            var e=s.enemies[target];
            Revision++;
            selectedPositions.Clear();
            var m=Matched();
            int beats=Beats(m),damage=0,block=0,bp=0,hits=1;
            float pierce=0,percent=0;
            bool named=m!=null;
            string end="Tàng",name="",group="";
            int count=s.chain.Count;
            s.counter=0;
            bool area=false,sure=false,recall=false,holdMove=false,flankSet=false;
            float splash=0;
            int draw=0,seedAfter=0,setAdvance=0;
            if(!named)
            {
                var card=s.chain[0];
                var c=data.Card(card.id);
                bool up=card.upgraded;
                name=c.name;
                group=c.group;
                damage=c.damage;
                block=c.block;
                bp=c.breakPower;
                end=c.stance;
                switch(Disabled.Contains("card:"+c.id)?"":c.id)
                {
                    case "hoanh":damage=up?4:2;area=true;break;
                    case "truc":damage=up?6:4;pierce=1;break;
                    case "diem":if(e.damage>0)e.damage=Math.Max(0,e.damage-(up?4:3));break;
                    case "thuong":e.block=Math.Max(0,e.block-(up?15:10));e.dodge=0;damage=up?5:3;break;
                    case "ha":damage=up?6:4;if(e.opening||e.hp<e.maxHp*.3f)damage*=2;break;
                    case "hoi":damage=up?4:3;block=up?4:3;recall=true;break;
                    case "lientram":hits=up?4:3;damage=2*hits+(e.flowers>0?hits:0);break;
                    case "maidiem":
                        if(e.flowers>=3){damage=e.flowers*4;e.flowers=0;Log("Mai Hoa Điểm: Hoa Ấn nở.");}
                        else e.flowers=Math.Min(5,e.flowers+(up?2:1));
                        break;
                    case "tan":setAdvance=up?4:2;break;
                    case "thoai":{var near=Nearest();int d=near==null?0:near.damage;block=Math.Max(3,up?d*11/20:d*2/5);}break;
                    case "bo":e.flank=up?75:50;flankSet=true;break;
                    case "phi":s.dodge=1;draw=up?2:1;break;
                    case "tru":block=up?7:5;s.hold=9999;break;
                    case "thietban":{var near=Nearest();if(near!=null&&near.countdown==1){s.dodgeAll=1;block=0;Log("Thiết Bản Kiều: chờ né đòn sắp tới.");}else block=up?4:3;}break;
                    case "gat":block=up?6:4;s.parry=up?6:4;break;
                    case "ta":bp=Mathf.RoundToInt(IntentDamage(e)*(up?.8f:.6f));break;
                    case "pha":bp=up?15:12;s.shatter=true;break;
                    case "tulang":e.redirect=up?60:50;Log("Tứ Lạng Bạt Thiên Cân: đòn kế của địch sẽ dội ngược.");break;
                    case "dieu":
                    {
                        bool calm=s.reverse==0;
                        int q=s.reverse>=2?1:2;
                        if(!s.jadeUsed&&Inventory.Equipped(run,"jade")){q++;s.jadeUsed=true;}
                        Reverse(-1);
                        if(calm)q+=up?2:1;
                        s.qi=Math.Min(s.maxQi,s.qi+q);
                        break;
                    }
                    case "tu":s.qi=Math.Min(s.maxQi,s.qi+1);Reverse(1);s.pendingQi+=up?4:3;break;
                    case "tinh":{int n=up?3:2;if(s.poison>=s.bleed)s.poison=Math.Max(0,s.poison-n);else s.bleed=Math.Max(0,s.bleed-n);Yi(1);}break;
                    case "kiemkhi":s.qi=Math.Max(0,s.qi-1);damage=up?9:6;sure=true;pierce=.5f;break;
                    case "tamnhan":s.eyeUsed=true;e.opening=true;draw=up?2:1;Log("Tâm Nhãn: nhìn thấu sơ hở.");break;
                }
                if(c.group=="Thủ"&&Inventory.Equipped(run,"guard"))block+=Inventory.Boosted(data,run,"guard")?4:2;
            }
            else
            {
                name=m.name;
                group=m.group;
                end=m.stance;
                damage=m.damage;
                block=m.block;
                bp=m.breakPower;
                hits=m.hits;
                pierce=m.pierce;
                percent=Math.Min(.15f,s.chain.Count(c=>c.upgraded)*.03f);
                int cost=Cost(m);
                s.qi-=cost;
                if(!s.firstNamed)
                {
                    s.firstNamed=true;
                    if(Inventory.Linked(data,run,"hongtassel"))s.qi=Math.Min(s.maxQi,s.qi+1);
                }
                if(!m.ultimate&&s.heart>0&&Inventory.Equipped(run,"trieu"))percent+=.2f;
                if(m.ultimate)s.heart=0;
                if(!m.ultimate&&s.buff=="Minh Kiếm")
                {
                    percent+=.2f;
                    bp=Mathf.RoundToInt(bp*1.2f);
                }
                if(Inventory.Equipped(run,"book")&&count>=4)percent+=Inventory.Boosted(data,run,"book")?.15f:.1f;
                if(Inventory.Equipped(run,"chainbook")&&count>=3)
                {
                    int k=Inventory.Boosted(data,run,"chainbook")?2:1;
                    block+=count*k;
                    bp+=count*k;
                }
                if(Inventory.Equipped(run,"book")&&s.previousLong&&count==2)Yi(1);
                bool different=s.lastMove!=m.id;
                if(different&&s.stance==m.link)
                {
                    Yi(1);
                    bp+=3;
                    Log("Liên Thế: "+s.stance+" → "+end+". +1 Kiếm Ý, +3 Phá Thế.");
                }
                if(m.effect=="opener")
                {
                    if(e.block==0&&different)Yi(1);
                    if(s.chain[1].id=="diem")
                    {
                        damage-=2;
                        bp+=3;
                    }
                }
                else if(different)Yi(1);
                if(m.effect=="guard")s.guardReward=1;
                if(m.effect=="counter")
                {
                    s.counter=10;
                    if(e.kind=="final")
                    {
                        e.counterStages++;
                        Log("Phản kiếm chuẩn bị: "+e.counterStages+" / 2.");
                        if(e.counterStages>=2)
                        {
                            e.kind="recover";
                            e.damage=0;
                            e.amount=0;
                            e.intentName="Tẩu Hỏa — phản kiếm phá đại chiêu";
                            e.opening=true;
                            s.playerDamage+=Math.Min(Math.Max(0,e.hp),e.maxHp/10);
                            e.hp-=e.maxHp/10;
                        }
                    }
                }
                if(m.effect=="counter"&&Inventory.Equipped(run,"tung"))s.counter+=5;
                if(m.effect=="greatcounter")s.counter=30;
                if(m.effect=="dodge")s.dodge=1;
                if(m.effect=="accurate"&&e.dodge>0)
                {
                    e.dodge=0;
                    Yi(1);
                }
                if(m.effect=="bloom")
                {
                    int flowers=Math.Min(3,e.flowers);
                    damage+=flowers*(Inventory.Equipped(run,"maibook")?7:4);
                    e.flowers-=flowers;
                    if(e.hp<e.maxHp*.3f)percent+=.2f;
                }
                if(m.effect=="allflowers")
                {
                    damage+=e.flowers*(Inventory.Equipped(run,"maibook")?10:7);
                    e.flowers=0;
                }
                if(m.effect=="diverse")
                {
                    int groups=s.history.Skip(Math.Max(0,s.history.Count-3)).Distinct().Count();
                    if(groups>=1)damage+=5;
                    if(groups>=2)Yi(1);
                    if(groups>=3)
                    {
                        percent+=.2f;
                        bp+=10;
                    }
                }
                if(m.effect=="area"&&s.enemies.Count(z=>z.hp>0)==1)damage=26;
                if(Inventory.Equipped(run,"mirror")&&m.group=="Thủ"&&different)block+=Inventory.Boosted(data,run,"mirror")?5:3;
                if(Inventory.Equipped(run,"quiet")&&m.group=="Phản")block+=3;
                if(Inventory.Equipped(run,"belt")&&s.stance=="Áp"&&end=="Hồi")Reverse(-1);
                if(!s.unique.Contains(m.id))s.unique.Add(m.id);
                if(s.unique.Count>=3&&!s.tasselUsed&&Inventory.Linked(data,run,"tassel"))
                {
                    Yi(1);
                    s.tasselUsed=true;
                }
                if(s.hidden)
                {
                    bp=Mathf.RoundToInt(bp*1.15f);
                    s.hidden=false;
                }
                else
                {
                    s.history.Add(group);
                    s.namedActions++;
                    if(s.history.Count>6)s.history.RemoveAt(0);
                }
                s.lastMove=m.id;
                s.lastGroup=group;
                Reverse(m.reverse);
                if(m.effect=="hide")
                {
                    Reverse(-1);
                    s.hidden=true;
                }
                if(m.effect=="draw")
                {
                    Draw(1);
                    s.hidden=true;
                }
                if(!m.ultimate)s.buff="";
                foreach(var id in s.chain.Select(x=>x.id).Distinct().Where(x=>!Disabled.Contains("imp:"+x)))
                {
                    switch(id)
                    {
                        case "hoanh":splash=.2f;break;
                        case "truc":pierce=Math.Min(1,pierce+.25f);break;
                        case "diem":if(e.damage>0)e.damage=Math.Max(0,e.damage-1);break;
                        case "thuong":e.dodge=0;break;
                        case "ha":if(e.opening)percent+=.3f;break;
                        case "hoi":recall=true;break;
                        case "lientram":hits+=1;damage=Mathf.RoundToInt(damage*1.2f);break;
                        case "maidiem":seedAfter++;break;
                        case "tan":if(damage>0&&s.chain[0].id=="tan")damage+=2;break;
                        case "thoai":block+=3;break;
                        case "bo":bp+=3;break;
                        case "phi":s.dodge=1;break;
                        case "tru":holdMove=true;break;
                        case "thietban":if(beats==1)s.dodge=1;break;
                        case "gat":s.parryYi=true;break;
                        case "ta":bp+=Mathf.RoundToInt(IntentDamage(e)*.25f);break;
                        case "pha":s.extendOpening=true;break;
                        case "tulang":block+=4;break;
                        case "dieu":Reverse(-1);break;
                        case "tinh":Yi(1);break;
                        case "kiemkhi":sure=true;break;
                        case "tamnhan":draw++;break;
                    }
                }
            }
            if(damage>0&&s.advance>0){damage+=s.advance;s.advance=0;}
            if(setAdvance>0)s.advance=setAdvance;
            if(e.flank>0&&!flankSet&&(damage>0||bp>0)){bp=bp*(100+e.flank)/100;e.flank=0;}
            if(Inventory.Equipped(run,"light")&&beats==1)block+=2;
            if(Inventory.Equipped(run,"heavy"))bp+=3;
            if(e.opening&&damage>0)
            {
                percent+=.15f;
                if(e.extraOpening)e.extraOpening=false;else e.opening=false;
                Yi(1);
            }
            if(percent>1)percent=1+(percent-1)*.5f;
            if(damage>0)damage=Mathf.RoundToInt((damage+Inventory.Weapon(data,run))*(1+percent));
            block=Mathf.RoundToInt(block*(1+percent));
            s.block+=block;
            if(holdMove)s.hold+=block;
            s.stance=end;
            int actual=0;
            if(named&&m.effect=="area")
            {
                var alive=s.enemies.Where(z=>z.hp>0).ToArray();
                for(int i=0;i<alive.Length;i++)actual+=Damage(alive[i],damage/alive.Length+(i<damage%alive.Length?1:0),pierce,1);
            }
            else if(area)
            {
                foreach(var z in s.enemies.Where(z=>z.hp>0).ToList())actual+=Damage(z,damage,pierce,hits,sure);
            }
            else
            {
                actual=Damage(e,damage,pierce,hits,sure);
                if(splash>0&&damage>0)
                    foreach(var z in s.enemies.Where(z=>z!=e&&z.hp>0).ToList())actual+=Damage(z,Mathf.RoundToInt(damage*splash),pierce,1,sure);
            }
            if(seedAfter>0&&e.hp>0)e.flowers=Math.Min(5,e.flowers+seedAfter);
            if(named&&(m.effect=="flower"||m.effect=="area"))
            {
                int f=m.effect=="area"?2:(e.flowers>0?2:1);
                if(Inventory.Equipped(run,"plum"))f++;
                if(!e.marked&&Inventory.Linked(data,run,"maitassel"))
                {
                    f++;
                    e.marked=true;
                }
                e.flowers=Math.Min(5,e.flowers+f);
            }
            if(e.kind=="counter"&&damage>0&&e.hp>0)
            {
                int parry=Math.Min(s.block,5);
                s.block-=parry;
                s.hp-=5-parry;
                Log("Địch Phản ứng: 5 sát thương, đỡ "+parry+".");
            }
            Break(e,bp);
            s.shatter=false;
            s.extendOpening=false;
            s.discard.AddRange(s.chain);
            s.chain.Clear();
            if(recall&&!s.recallUsed)
            {
                var back=s.discard.LastOrDefault(x=>x.id=="hoi");
                if(back!=null){s.discard.Remove(back);s.hand.Add(back);s.recallUsed=true;Log("Hồi Kiếm trở lại tay (1 lần mỗi trận).");}
            }
            if(draw>0)Draw(draw);
            s.previousLong=count>=4;
            s.actions++;
            Log(name+": "+actual+" thương tổn · "+block+" Đỡ Đòn · "+bp+" Phá Thế · "+beats+" Nhịp.");
            s.hp-=s.bleed;
            if(s.bleed>0)Log("Xuất Huyết khi hành động: -"+s.bleed+" Sinh lực.");
            Advance(beats);
            return true;
        }
        void NewIntent(Enemy e)
        {
            var d=data.Enemy(e.id);
            int index=e.intentIndex%d.intents.Length;
            // Normal foes open with their signature intent, then read randomly (never the same intent three times running).
            if(!e.boss&&!e.elite&&e.intentIndex>0&&d.intents.Length>1)
            {
                index=Dice.Next(ref s.rng,d.intents.Length);
                if(index==e.lastIntent&&e.repeats>=1)index=(index+1+Dice.Next(ref s.rng,d.intents.Length-1))%d.intents.Length;
            }
            e.repeats=index==e.lastIntent?e.repeats+1:0;
            e.lastIntent=index;
            var it=d.intents[index];
            e.intentIndex++;
            e.intentName=it.name;
            e.kind=it.kind;
            e.countdown=it.beats;
            e.damage=it.damage;
            e.amount=it.amount;
            e.delayed=false;
            e.adaptation="";
            if(e.boss||e.elite)
            {
                bool ready=e.adaptationCooldown==0&&s.namedActions-e.lastAdaptNamed>=rules.adaptationNewMoves;
                if(e.adaptationCooldown>0)e.adaptationCooldown--;
                var recent=s.history.Skip(Math.Max(0,s.history.Count-3)).ToList();
                if(ready&&recent.Count>=3&&recent.GroupBy(x=>x).Max(g=>g.Count())>=2)
                {
                    e.adaptationCooldown=rules.adaptationCooldown;
                    e.lastAdaptNamed=s.namedActions;
                    string group=recent.GroupBy(x=>x).OrderByDescending(g=>g.Count()).First().Key;
                    e.adaptation="Đọc nhóm "+group+": ";
                    if(group=="Thủ"||group=="Phản")
                    {
                        e.kind="poison";
                        e.damage=0;
                        e.amount=2;
                        e.countdown=3;
                        e.intentName="Đổi lộ: độc châm";
                        e.adaptation+="chuyển sang trạng thái";
                    }
                    else
                    {
                        e.kind="counter";
                        e.damage=12;
                        e.countdown=3;
                        e.block+=7;
                        e.intentName="Chờ đòn lặp · Phản Kiếm";
                        e.adaptation+="+7 Đỡ Đòn, phản 5 khi bị đánh";
                    }
                }
            }
            if(e.id=="boss5"&&e.hp<=e.maxHp*.5f)
            {
                if(e.phase<2)e.phase=2;
                if(e.intentIndex%2==0)
                {
                    e.countdown=Math.Max(1,e.countdown-1);
                    e.reverse++;
                    e.adaptation="Cưỡng ép tăng tốc: +1 Nghịch Khí";
                }
            }
            if(e.id=="boss5"&&e.hp<=e.maxHp*.2f&&e.phase!=3)
            {
                e.phase=3;
                e.kind="final";
                e.intentName="HẮC THIÊN ĐOẠN MẠCH";
                e.countdown=3;
                e.damage=30;
                e.amount=1;
            }
            if(e.reverse>=3)
            {
                e.reverse=0;
                e.block=0;
                e.hp-=e.maxHp/10;
                e.countdown++;
                Log(e.id+" quá tải kinh mạch: mất 10% Sinh lực.");
            }
            // Scale the final declared intent once, including adaptation and boss finisher.
            e.damage=rules.Damage(e.damage);
            float asc=Ascension.DamageScale(run,e);
            if(asc!=1&&e.damage>0)e.damage=Mathf.RoundToInt(e.damage*asc);
        }
        public void Advance(int beats)
        {
            Revision++;
            if(s.hp<=0||s.enemies.All(e=>e.hp<=0))return;
            foreach(var e in s.enemies.Where(e=>e.hp>0))e.countdown-=beats;
            foreach(var e in s.enemies)
            {
                if(e.hp<=0||e.countdown>0)continue;
                bool direct=Direct(e);
                int damage=e.damage;
                if(s.pendingQi>0){s.qi=Math.Min(s.maxQi,s.qi+s.pendingQi);Log("Tụ Khí: +"+s.pendingQi+" Nội Lực.");s.pendingQi=0;}
                if(e.redirect>0&&damage>0)
                {
                    int back=damage*e.redirect/100;
                    damage-=back;
                    Damage(e,back,0,1,true);
                    Log("Chuyển lực: "+back+" sát thương dội về "+e.id+".");
                    e.redirect=0;
                }
                bool all=s.dodgeAll>0&&damage>0;
                bool dodge=all||(direct&&s.dodge>0);
                int blocked=0;
                if(dodge)
                {
                    if(all)s.dodgeAll=0;else s.dodge=0;
                    Yi(1);
                    Log("Né đúng Ý Đồ "+e.intentName+".");
                }
                else
                {
                    blocked=Math.Min(s.block,damage);
                    s.block-=blocked;
                    s.hp-=damage-blocked;
                    if(damage>0)Log(e.intentName+": "+damage+" sát thương = "+blocked+" đỡ + "+(damage-blocked)+" mất máu.");
                    if(direct&&damage>0&&(s.parry>0||s.parryYi))
                    {
                        if(blocked==damage)
                        {
                            if(s.parry>0){Damage(e,s.parry,0,1,true);Log("Gạt Kiếm: phản "+s.parry+".");}
                            Yi(1);
                        }
                        s.parry=0;
                        s.parryYi=false;
                    }
                    if(direct&&damage>0&&blocked==damage&&s.guardReward>0)
                    {
                        Yi(1);
                        s.guardReward=0;
                    }
                    if(direct&&damage>0&&blocked==damage&&Inventory.Equipped(run,"counterbook"))
                    {
                        Damage(e,4,0,1);
                        Log("Phản Kiếm Tâm Pháp: phản 4.");
                    }
                    if(e.kind=="poison")
                    {
                        int amount=Math.Max(0,e.amount-(Inventory.Equipped(run,"sachet")?1:0));
                        s.poison=Math.Min(6,s.poison+amount);
                        Log("Nhiễm Độc +"+amount+" (cuối chu kỳ).");
                    }
                    if(e.kind=="bleed")s.bleed=Math.Min(5,s.bleed+e.amount);
                    if(e.kind=="final")
                    {
                        s.injury++;
                        s.maxQi=Math.Max(1,5-s.injury);
                        s.qi=Math.Min(s.qi,s.maxQi);
                    }
                }
                if(e.kind=="guard")e.block+=e.amount;
                if(e.kind=="evade")e.dodge=1;
                if(e.kind=="overload")
                {
                    e.reverse++;
                    e.hp-=4;
                }
                if(direct&&s.counter>0)
                {
                    int counter=s.counter>=30?Math.Min(50,s.counter+blocked/2):s.counter;
                    Damage(e,counter,0,1);
                    Yi(1);
                    Log("Phản Kiếm: "+counter+" sát thương.");
                    s.counter=0;
                }
                if(direct)s.guardReward=0;
                e.acted=true;
                s.swap=1;
                Draw(Math.Max(0,7-s.hand.Count-s.chain.Count));
                if(e.hp>0)NewIntent(e);
                if(s.hp<=0)break;
            }
            var alive=s.enemies.Where(e=>e.hp>0).ToList();
            if(alive.Count>0&&alive.All(e=>e.acted))
            {
                s.cycle++;
                foreach(var e in alive)e.acted=false;
                int poison=Mathf.CeilToInt(s.poison*(s.ward>0?.8f:1));
                s.hp-=poison;
                if(poison>0)Log("Cuối chu kỳ: Độc gây "+poison+" sát thương.");
                s.ward=0;
                int kept=Math.Min(s.block,s.hold);
                s.block=Inventory.Equipped(run,"pine")?(Inventory.Boosted(data,run,"pine")?s.block*3/4:s.block/2):0;
                s.block=Math.Max(s.block,kept);
                s.hold=0;
                s.dodgeAll=0;
                if(Inventory.SetActive(data,run,"tung"))s.block+=3;
                if(Inventory.Equipped(run,"bloodpill")){s.hp-=1;Log("Huyết Khế: -1 Sinh lực.");}
                s.unique.Clear();
                s.tasselUsed=false;
                Log("Chu kỳ "+s.cycle+": Đỡ Đòn tạm hết hạn.");
            }
            if(!s.silkUsed&&s.hp>0&&s.hp<run.maxHp*.3f&&Inventory.Equipped(run,"silk"))
            {
                s.silkUsed=true;
                s.block+=Inventory.Boosted(data,run,"silk")?15:10;
                Log("Kim Ti Nội Giáp: +"+(Inventory.Boosted(data,run,"silk")?15:10)+" Đỡ Đòn.");
            }
            s.hp=Math.Max(0,s.hp);
        }
        public void Wait()
        {
            Cancel();
            s.counter=0;
            s.hp-=s.bleed;
            Log("Giữ nhịp: chờ 1 Nhịp.");
            Advance(1);
        }
        public bool Potion(int i)
        {
            if(i<0||i>=run.potions.Count||run.potions[i]<=0)return false;
            Revision++;
            s.counter=0;
            run.potions[i]--;
            if(i==0)
            {
                s.bleed=Math.Max(0,s.bleed-2);
                Log("Kim Sang Dược: xóa 2 Xuất Huyết.");
            }
            if(i==1)
            {
                s.qi=Math.Min(s.maxQi,s.qi+2);
                Reverse(1);
            }
            if(i==2)
            {
                bool zero=s.reverse==0;
                int amount=2;
                if(Inventory.Boosted(data,run,"pouch"))amount++;
                Reverse(-amount);
                if(zero)Yi(1);
            }
            if(i==3)
            {
                s.poison=Math.Max(0,s.poison-3);
                s.ward=1;
            }
            if(!s.pouchUsed&&Inventory.Equipped(run,"pouch"))
            {
                s.block+=4;
                s.pouchUsed=true;
            }
            Log("Dụng Dược: 1 Nhịp.");
            Advance(1);
            return true;
        }
    }
}
