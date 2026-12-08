using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using HoaSon;
public static class BuildGame
{
    static int passed;
    [MenuItem("Hoa Son/Run regression tests")] public static void TestMenu()
    {
        Tests();
        bool beat=Journey.BeatMode;Journey.BeatMode=false;
        try{CombatUpgradeTests.Run();BalanceTests.Run();CardTests.Run();}finally{Journey.BeatMode=beat;}
        BeatTests.Run(); // the 5-beat frame (the system the game runs) — a failure stops the build
    }
    [MenuItem("Hoa Son/Build Windows player")] public static void BuildMenu()
    {
        Build();
    }
    static void Assert(bool condition,string name)
    {
        if(!condition)throw new Exception("TEST FAILED: "+name);
        passed++;
        Debug.Log("PASS: "+name);
    }
    public static void Build()
    {
        try
        {
            AssetDatabase.Refresh();
            Tests();
            bool beat=Journey.BeatMode;Journey.BeatMode=false;
            try{CombatUpgradeTests.Run();BalanceTests.Run();CardTests.Run();}finally{Journey.BeatMode=beat;}
        BeatTests.Run(); // the 5-beat frame (the system the game runs) — a failure stops the build
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Game").AddComponent<HoaSon.UI.GameUI>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Main.unity");
            PlayerSettings.companyName="HoaSonStudio";
            PlayerSettings.productName="Hoa Son Kiem Lo";
            PlayerSettings.defaultScreenWidth=1600;
            PlayerSettings.defaultScreenHeight=900;
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Main.unity",true)};
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
            string path=Path.GetFullPath("../HoaSon-StS-Windows/HoaSonKiemLo.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]
                {
                    "Assets/Scenes/Main.unity"
                }
                ,locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            }
            );
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+result.summary.result);
            Debug.Log("BUILD SUCCESS "+path);
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception ex)
        {
            Debug.LogException(ex);
            if(Application.isBatchMode)EditorApplication.Exit(1);
        }
    }
    static Run Base()
    {
        var r=new Run
        {
            seed=7781,rng=7781
        }
        ;
        string[] ids=
        {
            "hoanh","hoanh","truc","truc","thuong","diem","tan","tan","thoai","thoai","bo","gat","gat","hoi","dieu","dieu"
        }
        ;
        r.deck=ids.Select(x=>new Card(x)).ToList();
        r.gear.Add(new Gear("sword",1,1));
        r.gear.Add(new Gear("tassel",1,0));
        return r;
    }
    static CombatEngine Fresh(GameData d,Run r,string enemy="boss1")
    {
        return new CombatEngine(d,r,CombatEngine.Start(d,r,new[]
        {
            enemy
        }
        ));
    }
    static void Chain(CombatEngine b,params string[] cards)
    {
        b.s.chain=cards.Select(id=>new Card(id)).ToList();
    }
    // The regression suite covers the classic combat/inventory rules; run it with the 5-beat frame switched off.
    public static void Tests()
    {
        bool beat=Journey.BeatMode;Journey.BeatMode=false;
        try{LegacyTests();}finally{Journey.BeatMode=beat;}
    }
    static void LegacyTests()
    {
        var d=GameData.Load();
        var r=Base();
        var b=Fresh(d,r);
        Assert(d.moves.Length==16,"16 data-driven move grammars");
        Assert(r.deck.Count==16,"starter 16 cards");
        Assert(b.s.hand.Count==7&&b.s.draw.Count==9,"opening hand 7 / draw 9");
        Assert(Inventory.Linked(d,r,"tassel"),"hilt connector active");
        r.gear[1].x=2;
        Assert(!Inventory.Linked(d,r,"tassel"),"adjacency alone does not link");
        r.gear[1].x=1;
        Assert(!Inventory.Fits(d,r,new Gear("jade"),0,0,false),"locked corner rejects placement");
        Assert(!Inventory.Fits(d,r,new Gear("jade"),1,1,false),"overlap rejects placement");
        int n=b.s.hand.Count;
        b.Select(0);
        b.Cancel();
        Assert(b.s.hand.Count==n&&b.s.chain.Count==0,"cancel returns cards");
        b.Select(0);
        b.Select(0);
        int beat=b.s.enemies[0].countdown;
        Assert(b.Swap()&&b.s.swap==0&&b.s.enemies[0].countdown==beat,"swap free once per intent");
        Assert(!b.Swap(),"swap cannot repeat");
        b=Fresh(d,r);
        b.s.enemies[0].countdown=9;
        Chain(b,"tan","truc");
        int before=b.s.enemies[0].hp;
        b.Execute(0);
        Assert(before-b.s.enemies[0].hp==18,"combo replaces standalone, adds weapon once and opening Tấn Bộ imprint +2");
        Assert(b.s.stance=="Áp","V3 stance");
        b=Fresh(d,r);
        Chain(b,"tan","diem");
        Assert(b.Matched().id=="thanh","flexible grammar slot");
        b=Fresh(d,r);
        b.Yi(6);
        Assert(b.s.heart==1&&b.s.yi==0,"6 Yi converts to one heart");
        b.Empower("Vô Ngã");
        Chain(b,"tan","bo","dieu","gat","truc");
        Assert(b.Error(0)!="","empower excludes ultimate");
        b.s.buff="";
        b.s.heart=1;
        b.s.enemies[0].countdown=8;
        Assert(b.Execute(0)&&b.s.heart==0,"ultimate consumes heart");
        r.ultimate="phavan";
        b=Fresh(d,r);
        b.s.heart=1;
        b.s.qi=2;
        Chain(b,"dieu","tu","bo","tan","truc");
        Assert(b.Error(0).Contains("Nội Lực"),"ultimate cannot bypass Qi");
        b.s.qi=5;
        b.s.reverse=2;
        Assert(b.Error(0).Contains("Khí Nghịch"),"overload gate");
        r.ultimate="ngu";
        b=Fresh(d,r);
        var e=b.s.enemies[0];
        int timer=e.countdown;
        b.Break(e,999);
        b.Break(e,999);
        Assert(e.countdown==timer+1,"delay at most once per intent");
        Assert(e.maxPosture>30,"boss posture threshold rises");
        b=Fresh(d,r);
        b.s.reverse=2;
        b.s.enemies[0].countdown=9;
        Chain(b,"tu");
        b.Execute(0);
        Assert(b.s.hp==72&&b.s.maxQi==4&&b.s.reverse==1,"Qi overload injury");
        b=new CombatEngine(d,r,CombatEngine.Start(d,r,new[]
        {
            "bandit","guard"
        }
        ));
        b.s.enemies[0].countdown=1;
        b.s.enemies[1].countdown=3;
        b.Advance(1);
        Assert(b.s.cycle==0,"cycle waits for all living enemies");
        b.Advance(2);
        Assert(b.s.cycle==1,"cycle completes after all intents");
        b=Fresh(d,r);
        b.s.enemies[0].countdown=9;
        Chain(b,"tan","truc");
        var clone=b.Clone();
        Assert(clone.Execute(0)&&b.Execute(0)&&JsonUtility.ToJson(clone.s)==JsonUtility.ToJson(b.s),"preview and execution deterministic equivalence");
        b=Fresh(d,r);
        b.s.hand.Clear();
        b.s.chain.Clear();
        b.s.draw.Clear();
        b.s.discard=r.deck.Select(c=>new Card(c.id)).ToList();
        b.Draw(7);
        Assert(b.s.hand.Count==7&&b.s.draw.Count==9,"discard reshuffle conserves cards");
        b=Fresh(d,r);
        b.s.poison=3;
        b.s.enemies[0].countdown=1;
        b.s.enemies[0].damage=0;
        b.Advance(1);
        Assert(b.s.hp==77,"poison triggers at cycle boundary");
        b=Fresh(d,r);
        b.s.history.AddRange(new[]
        {
            "Công","Thủ","Công"
        }
        );
        b.s.enemies[0].countdown=1;
        b.Advance(1);
        Assert(b.s.enemies[0].adaptation!="","boss telegraphs group adaptation");
        r=Base();
        b=Fresh(d,r,"bandit");
        b.s.history.AddRange(new[]
        {
            "Công","Công","Công"
        }
        );
        b.s.enemies[0].countdown=1;
        b.Advance(1);
        Assert(b.s.enemies[0].adaptation=="","normal enemies have no global repetition penalty");
        b=Fresh(d,r,"boss5");
        b.s.enemies[0].hp=30;
        b.s.enemies[0].countdown=1;
        b.Advance(1);
        Assert(b.s.enemies[0].kind=="final"&&b.s.enemies[0].countdown==3,"final boss telegraphs three-beat finisher");
        b.s.enemies[0].countdown=1;
        b.s.block=100;
        b.Advance(1);
        Assert(b.s.enemies[0].kind!="final"&&b.s.enemies[0].phase==3,"finisher phase cannot reset indefinitely");
        b=Fresh(d,r,"boss5");
        b.s.enemies[0].kind="final";
        b.s.enemies[0].countdown=3;
        Chain(b,"gat","diem");
        b.Execute(0);
        Chain(b,"gat","diem");
        b.Execute(0);
        Assert(b.s.enemies[0].kind=="recover","two-stage counter can interrupt finisher");
        var journey=new Journey(d,Path.GetFullPath("../QA/test-profile"));
        journey.New(56182);
        var original=JsonUtility.ToJson(journey.run);
        var restored=new Journey(d,Path.GetFullPath("../QA/test-profile"));
        Assert(restored.Load()&&JsonUtility.ToJson(restored.run)==original,"run save/load round trip");
        Assert(!journey.CanEnter(2,1),"cannot skip route layers");
        int resetHp=journey.run.hp;
        journey.meta.runs=99;
        journey.New(56182);
        Assert(journey.run.hp==resetHp&&journey.run.expansion==0,"meta grants no permanent health or grid");
        // Luật bản đồ: hai nút đặc biệt (sự kiện, thầy kiếm, cửa hàng, nghỉ, tinh anh) giống nhau KHÔNG được nối liền nhau trên đường đi.
        var mapCheck=new Journey(d,Path.GetFullPath("../QA/test-profile-map"));
        int mapRepeats=0;
        for(int mapSeed=1;mapSeed<=150;mapSeed++)
        {
            mapCheck.New(mapSeed*7919);
            for(int row=0;row+1<mapCheck.Rows;row++)
                for(int la=0;la<Journey.Lanes;la++)
                    for(int lb=0;lb<Journey.Lanes;lb++)
                        if(mapCheck.Edge(row,la,lb)&&mapCheck.Node(row+1,lb)!="combat"&&mapCheck.Node(row+1,lb)!="boss"&&mapCheck.Node(row,la)==mapCheck.Node(row+1,lb))mapRepeats++;
        }
        Assert(mapRepeats==0,"150 maps: no two identical special nodes linked in a row");
        // Transition fixture injects outcomes; separate tactical smoke runs below resolve actual combat.
        for(int chapter=0;chapter<5;chapter++)
        {
            int last=journey.Rows-1;
            Assert(journey.Rows==d.chapters[chapter].floors&&journey.run.route.Count==journey.Rows*Journey.Lanes,"chapter "+(chapter+1)+" has "+journey.Rows+" floors x 4 lanes");
            Assert(journey.MergedRow(0)&&journey.MergedRow(last)&&journey.MergedRow(last-1)&&journey.Node(last-1,0)=="rest","fixed opening, rest and boss floors");
            for(int row=0;row<journey.Rows;row++)
                Assert(Enumerable.Range(0,Journey.Lanes).Count(l=>journey.Node(row,l)=="elite")<=1||journey.MergedRow(row),"every elite is avoidable (row "+row+")");
            Assert(journey.run.route.Contains("shop")&&journey.run.route.Contains("treasure"),"chapter has a shop and a treasure");
            for(int row=0;row+1<journey.Rows;row++)
                for(int l=0;l<Journey.Lanes;l++)
                    if(!journey.MergedRow(row+1))
                    {
                        var outs=Enumerable.Range(0,Journey.Lanes).Where(q=>journey.Edge(row,l,q)).ToList();
                        Assert(outs.Count>=1&&outs.Count<=3&&outs.Any(q=>journey.Node(row+1,q)!="elite"),"every node has a non-elite way forward (row "+row+")");
                        for(int q=0;q+1<Journey.Lanes;q++)Assert(!(journey.Edge(row,q,q+1)&&journey.Edge(row,q+1,q)),"map links never cross");
                    }
            Assert(Enumerable.Range(0,3).All(row=>journey.MergedRow(row)||Enumerable.Range(0,Journey.Lanes).All(l=>journey.Node(row,l)!="elite")),"no optional elite before floor 4");
            journey.run.row=last;
            journey.run.lane=1;
            journey.Enter(last,1);
            Assert(journey.screen=="combat"&&journey.bossFight,"chapter "+(chapter+1)+" boss reachable");
            int maxHp=journey.run.maxHp;
            journey.battle.s.enemies[0].hp=0;
            journey.CheckCombat();
            if(chapter<4)
            {
                Assert(journey.screen=="reward"&&journey.run.maxHp==maxHp+5,"boss enters reward and raises max health");
                Assert(journey.rewards.All(x=>x.StartsWith("item:")&&d.Item(x.Substring(5)).rarity=="legendary"),"boss offers legendary items first");
                journey.SkipRewards();
            }
        }
        Assert(journey.screen=="end"&&!journey.run.active&&journey.meta.victories>0,"five chapters reach victory and meta");
        Assert(journey.meta.ascension>=1,"victory unlocks next Kiếm Cảnh");
        // Hành Trang rules
        var inv=Base();
        inv.gear.Add(new Gear("bichjade",0,1));
        Assert(Inventory.Boosted(d,inv,"sword")&&Inventory.Weapon(d,inv)==6,"jade empowers the item to its right (+2 sword power)");
        inv.gear[2].y=2;
        Assert(Inventory.Boosted(d,inv,"sword"),"jade beside any row of the sword still empowers it");
        inv.gear[2].x=2;inv.gear[2].y=1;
        Assert(!Inventory.Boosted(d,inv,"sword"),"jade on the left side only");
        inv=Base();inv.gear[0].id="plum";inv.gear[1].id="maitassel";
        Assert(Inventory.SetActive(d,inv,"mai"),"touching same-sect items form a set");
        var setFight=Fresh(d,inv,"bandit");
        Assert(setFight.s.enemies[0].flowers==1,"Mai Hoa set seeds one flower");
        var pj=new Journey(d,Path.GetFullPath("../QA/test-profile"));pj.New(99);
        Assert(Inventory.PotionCount(pj.run)==4&&!Inventory.AddPotion(d,pj.run,0),"potion pouch capped at 4 without Dược Nang");
        for(int k=0;k<30;k++)
        {
            var offer=pj.Items(3,true);
            Assert(offer.Distinct().Count()==offer.Length&&offer.All(x=>!pj.Owns(x.Substring(5))),"item offers never repeat or duplicate owned gear");
        }
        var cursed=new Gear("bloodpill");pj.run.gear.Add(cursed);
        Assert(d.Item("bloodpill").SellPrice==0,"cursed items cannot be sold for silver");
        journey.New(22);
        journey.Enter(0,1);
        journey.battle.s.hp=0;
        journey.CheckCombat();
        Assert(journey.screen=="end"&&!journey.run.active,"defeat ends run");
        journey.New(23);
        Assert(journey.screen=="map"&&journey.run.hp==80,"new run after defeat");
        var report=new List<string>
        {
            "Core regression checks passed: "+passed,"Automated tactical smoke runs (normal resolution; +8 rest HP between encounters):"
        }
        ;
        for(int seed=1;seed<=6;seed++)
        {
            var rr=Base();
            rr.rng=seed*7187;
            rr.learned.AddRange(new[]
            {
                "mai","nhan","phong","hai"
            }
            );
            int fights=0;
            foreach(var id in new[]
            {
                "bandit","guard","assassin","boss1"
            }
            )
            {
                var bb=Fresh(d,rr,id);
                for(int step=0;step<160&&bb.s.hp>0&&bb.s.enemies.Any(z=>z.hp>0);step++)Bot(bb);
                rr.hp=bb.s.hp;
                if(rr.hp<=0)break;
                fights++;
                if(id!="boss1")rr.hp=Math.Min(80,rr.hp+8);
            }
            report.Add("Seed "+seed+": "+fights+"/4 fights, "+rr.hp+" HP");
        }
        Directory.CreateDirectory("../QA");
        File.WriteAllLines("../QA/test-results.txt",report);
    }
    static List<int> Find(CombatEngine b,MoveDef m)
    {
        var used=new HashSet<int>();
        var found=new List<int>();
        foreach(var slot in m.slots)
        {
            int i=b.s.hand.FindIndex(c=>false);
            for(int j=0;j<b.s.hand.Count;j++)if(!used.Contains(j)&&slot.Split('|').Contains(b.s.hand[j].id))
            {
                i=j;
                break;
            }
            if(i<0)return null;
            used.Add(i);
            found.Add(i);
        }
        return found;
    }
    static void Choose(CombatEngine b,List<int> ids)
    {
        var cards=ids.Select(i=>b.s.hand[i]).ToList();
        foreach(int i in ids.OrderByDescending(x=>x))b.s.hand.RemoveAt(i);
        b.s.chain.AddRange(cards);
    }
    static void Bot(CombatEngine b)
    {
        var options=new List<List<int>>();
        for(int i=0;i<b.s.hand.Count;i++)options.Add(new List<int>
        {
            i
        }
        );
        foreach(var m in b.Available())
        {
            var seq=Find(b,m);
            if(seq!=null)options.Add(seq);
        }
        double best=-1e9;
        List<int> chosen=null;
        foreach(var option in options)
        {
            var c=b.Clone();
            Choose(c,option);
            if(c.Error(0)!="")continue;
            c.Execute(0);
            double score=(b.s.enemies[0].hp-c.s.enemies[0].hp)*1.15+(c.s.hp-b.s.hp)*2.5+(c.s.block-b.s.block)*.6+(c.s.qi-b.s.qi)*1.2+(c.s.yi-b.s.yi)*.5+(c.s.heart-b.s.heart)*3+(c.s.dodge-b.s.dodge)*3-(option.Count-1)*.5;
            if(c.s.hp<=0)score-=999;
            if(c.s.enemies[0].hp<=0)score+=100;
            if(score>best)
            {
                best=score;
                chosen=option;
            }
        }
        if(chosen==null)
        {
            b.Wait();
            return;
        }
        Choose(b,chosen);
        b.Execute(0);
    }
}
