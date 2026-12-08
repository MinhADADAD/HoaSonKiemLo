using System.Collections.Generic;
using UnityEngine;
namespace HoaSon.UI
{
    /// <summary>
    /// NHẠC NỀN. Khác với <see cref="Sfx"/> (tiếng ngắn tự tạo bằng code), nhạc nền là FILE âm thanh nằm trong
    /// <c>Assets/Resources/Music</c> và được phát LẶP liên tục. Hiện có hai bài (xem <see cref="TrackFor"/>):
    /// "menu" (Lotus Pond: menu, bản đồ, nghỉ, cửa hàng...) và "fight" (Dragon Dance: mọi trận đánh).
    /// Đổi bài bằng cách nhỏ dần bài cũ và to dần bài mới (crossfade) nên không bị cắt đột ngột.
    /// Thiếu file nhạc thì im lặng, game vẫn chạy bình thường.
    /// </summary>
    public static class Music
    {
        static MusicPlayer player;

        /// <summary>Gắn bộ phát nhạc vào đối tượng chủ. Gọi một lần lúc game khởi động (không gọi ở chế độ QA để ảnh chụp chạy êm).</summary>
        public static void Init(GameObject host){player=host.AddComponent<MusicPlayer>();}

        /// <summary>Chọn bài theo tên file (không có đuôi). Gọi lại đúng bài đang phát thì không làm gì.</summary>
        public static void Play(string track){if(player!=null)player.Play(track);}

        /// <summary>Bài nhạc cho từng màn hình: trận đánh dùng "fight", mọi màn còn lại dùng "menu". Muốn nhạc riêng cho boss thì thêm file boss.ogg rồi trả "boss" ở đây.</summary>
        public static string TrackFor(string screen){return screen=="combat"?"fight":"menu";}

        /// <summary>Âm lượng mà nhạc cần đạt (0–1): thanh "Nhạc nền" trong Cài đặt, bằng 0 khi đang tắt âm thanh.</summary>
        public static float Target{get{return Settings.Mute?0f:Settings.MusicVolume;}}
    }

    /// <summary>
    /// Bộ máy phía sau <see cref="Music"/>. Dùng HAI loa (AudioSource) luân phiên: một loa đang phát bài hiện tại, loa kia
    /// nhỏ dần rồi tắt. Mỗi khung hình đẩy âm lượng của từng loa về mức cần có, nên đổi bài, chỉnh thanh trượt hay bấm tắt âm đều mượt.
    /// </summary>
    public class MusicPlayer:MonoBehaviour
    {
        const float FadeTime=1.2f;                                          // giây để chuyển hẳn từ bài này sang bài kia
        readonly AudioSource[] speakers=new AudioSource[2];                 // hai loa luân phiên
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();   // cache: tên → file nhạc (null nếu thiếu file)
        readonly Dictionary<string,float> resumeAt=new Dictionary<string,float>();        // nhớ đã nghe tới giây nào của từng bài
        int current;                                                        // loa đang giữ bài hiện tại
        string track;                                                       // tên bài hiện tại

        void Awake()
        {
            for(int i=0;i<speakers.Length;i++)
            {
                speakers[i]=gameObject.AddComponent<AudioSource>();
                speakers[i].playOnAwake=false;
                speakers[i].loop=true;       // nhạc nền lặp mãi
                speakers[i].volume=0;        // bắt đầu im, to dần lên
            }
        }

        /// <summary>Chuyển sang bài <paramref name="name"/>. Bài cũ được ghi nhớ vị trí để lần sau quay lại nghe tiếp thay vì bắt đầu lại từ đầu.</summary>
        public void Play(string name)
        {
            if(name==track)return;
            var old=speakers[current];
            if(track!=null&&old.clip!=null)resumeAt[track]=old.time;
            track=name;
            current=1-current;                         // bài mới dùng loa còn lại
            var next=speakers[current];
            var clip=Load(name);
            if(clip!=null&&next.clip==clip&&next.isPlaying)return;   // đổi bài rất nhanh: loa này vẫn đang phát đúng bài, cứ để nó to dần lại
            next.clip=clip;
            if(clip==null)return;                      // thiếu file: loa mới im, loa cũ tự nhỏ dần rồi tắt
            float t;
            next.time=resumeAt.TryGetValue(name,out t)&&t<next.clip.length?t:0;
            next.volume=0;
            next.Play();
        }

        /// <summary>Nạp file nhạc từ Resources/Music (nhớ cả kết quả "không có" để khỏi tìm lại).</summary>
        AudioClip Load(string name)
        {
            AudioClip clip;
            if(!clips.TryGetValue(name,out clip)){clip=Resources.Load<AudioClip>("Music/"+name);clips[name]=clip;}
            return clip;
        }

        /// <summary>Mỗi khung hình: loa đang giữ bài hiện tại đi về mức Music.Target, loa còn lại về 0; loa nào đã im hẳn thì tắt hẳn.</summary>
        void Update()
        {
            float step=Time.unscaledDeltaTime/FadeTime;
            for(int i=0;i<speakers.Length;i++)
            {
                var s=speakers[i];
                if(!s.isPlaying)continue;
                float want=i==current?Music.Target:0f;
                s.volume=Mathf.MoveTowards(s.volume,want,step);
                if(i!=current&&s.volume<=0.001f)s.Stop();
            }
        }
    }
}
