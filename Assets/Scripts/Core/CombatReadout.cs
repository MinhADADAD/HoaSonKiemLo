using System;
using System.Linq;
namespace HoaSon {
    // Presentation-only cache: no fields added to Combat or Run save data.
    public sealed class CombatReadout {
        CombatEngine owner;
        int revision=-1,target=-1;
        public int Simulations { get; private set; }
        public string Summary { get; private set; }="";
        public string[] Outcomes { get; private set; }=new string[0];
        public void Refresh(CombatEngine engine,int selectedTarget) {
            if(owner==engine&&revision==engine.Revision&&target==selectedTarget)return;
            owner=engine;revision=engine.Revision;target=selectedTarget;
            Summary="";Outcomes=new string[engine.s.enemies.Count];
            if(engine.s.chain.Count==0||engine.Error(target)!="")return;
            var before=engine.s;var copy=engine.Clone();
            Simulations++;copy.Execute(target);
            var after=copy.s;
            Summary=(after.hp<=0?"NGUY HIỂM · GỤC NGÃ":"Sau chiêu: "+after.hp+" SL ("+(after.hp-before.hp).ToString("+0;-0;0")+")")+
                " · "+after.qi+" Nội Lực · Đỡ "+after.block+" · Độc "+after.poison+" · Xuất Huyết "+after.bleed;
            for(int i=0;i<before.enemies.Count;i++) {
                var a=before.enemies[i];var b=after.enemies[i];
                bool acted=b.intentIndex!=a.intentIndex;
                Outcomes[i]=a.hp<=0?"Đã hạ":b.hp<=0?"Sẽ hạ mục tiêu":
                    (acted?"SẼ HÀNH ĐỘNG":"Chưa ra đòn")+" · "+b.hp+" SL · "+(acted?"ý đồ mới ":"còn ")+Math.Max(0,b.countdown)+" Nhịp";
            }
        }
        public static string Intent(Enemy e) {
            if(e.hp<=0)return "Đã bị đánh bại";
            switch(e.kind) {
                case "poison":return "Độc +"+e.amount+" · Phá Thế để ngắt pha độc";
                case "guard":return "Thêm "+e.amount+" Đỡ · dùng xuyên đỡ / Phá Thế";
                case "evade":return "Chuẩn bị Né · dùng chiêu chính xác / nhiều đòn";
                case "area":return e.damage+" thương diện rộng · dùng Đỡ, không thể Né";
                case "bleed":return e.damage+" thương + "+e.amount+" Xuất Huyết · Né tránh đòn trực diện";
                case "counter":return "Phản 5 khi bị đánh · Đỡ trước khi tấn công";
                case "final":return "Đại chiêu: Phá Thế hoặc đủ 2 lần Phản Kiếm";
                case "overload":return e.damage+" thương · địch tự hao máu, tích Nghịch Khí";
                case "recover":return "Đang hồi phục nhịp · tận dụng Sơ Hở";
                default:return e.damage+" thương · có thể Đỡ / Né đòn trực diện";
            }
        }
    }
}
