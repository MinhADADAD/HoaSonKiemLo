using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace HoaSon
{
    [Serializable] public sealed class BalanceProfile
    {
        public string id="normal",name="Thường";
        public int version;
        public float enemyHp=1,enemyDamage=1;
        public int adaptationCooldown,adaptationNewMoves;
        public BalanceProfile Copy() { return (BalanceProfile)MemberwiseClone(); }
        public int Health(int basis) { return Math.Max(1,Mathf.RoundToInt(basis*enemyHp)); }
        public int Damage(int basis) { return basis<=0?0:Math.Max(1,Mathf.RoundToInt(basis*enemyDamage)); }
        public static BalanceProfile Legacy() { return new BalanceProfile{name="Thường · bản cũ"}; }
    }
    [Serializable] public sealed class BalanceRules
    {
        public BalanceProfile[] profiles;
        public static BalanceRules Load()
        {
            var asset=Resources.Load<TextAsset>("balance");
            string path=Path.Combine(Application.streamingAssetsPath,"balance.json");
            string json=asset!=null?asset.text:File.Exists(path)?File.ReadAllText(path):null;
            if(json==null)throw new InvalidOperationException("Thiếu cấu hình balance.json.");
            var rules=JsonUtility.FromJson<BalanceRules>(json);
            if(rules==null||rules.profiles==null||rules.profiles.Length!=3||
                !new[]{"normal","easy","hard"}.All(id=>rules.profiles.Count(p=>p.id==id)==1)||
                rules.profiles.Any(p=>p.version<1||p.enemyHp<.5f||p.enemyHp>2||p.enemyDamage<.5f||p.enemyDamage>2||
                    float.IsNaN(p.enemyHp)||float.IsNaN(p.enemyDamage)||p.adaptationCooldown<0||p.adaptationNewMoves<0))
                throw new InvalidOperationException("Cấu hình cân bằng không hợp lệ.");
            return rules;
        }
    }
    // Kiếm Cảnh 0-10: cumulative modifiers on top of the run's balance profile. Level 0 changes nothing.
    public static class Ascension
    {
        public const int Max=10;
        public static readonly string[] Rules=
        {
            "Không thay đổi.",
            "Tinh anh xuất hiện nhiều hơn.",
            "Địch thường +10% Sinh lực.",
            "Trạm nghỉ hồi 25% thay vì 30%.",
            "Tinh anh +15% sát thương.",
            "Khởi hành thiếu Hồi Khí Đan.",
            "Không dưỡng thương khi qua chương.",
            "Thủ lĩnh +15% Sinh lực.",
            "Giá thương nhân +25%.",
            "Địch thường +10% sát thương.",
            "Thủ lĩnh +10% sát thương."
        };
        static int A(Run r){return r==null?0:r.ascension;}
        public static float HpScale(Run r,EnemyDef e)
        {
            // Deeper chapters field tougher rank-and-file: +9% health and +7% damage per chapter for non-boss foes.
            float f=1+(e.boss||r==null?0:.09f*r.chapter);
            if(!e.boss&&!e.elite&&A(r)>=2)f*=1.1f;
            if(e.boss&&A(r)>=7)f*=1.15f;
            return f;
        }
        public static float DamageScale(Run r,Enemy e)
        {
            float f=1+(e.boss||r==null?0:.07f*r.chapter);
            if(e.elite&&A(r)>=4)f*=1.15f;
            if(!e.boss&&!e.elite&&A(r)>=9)f*=1.1f;
            if(e.boss&&A(r)>=10)f*=1.1f;
            return f;
        }
        public static int EliteWeight(Run r){return A(r)>=1?16:12;}
        public static float RestShare(Run r){return A(r)>=3?.25f:.30f;}
        public static int ChapterHeal(Run r){return A(r)>=6?0:12;}
        public static int Price(Run r,int basis){return A(r)>=8?Mathf.RoundToInt(basis*1.25f):basis;}
    }
}
