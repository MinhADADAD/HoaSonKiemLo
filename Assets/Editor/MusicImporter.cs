using UnityEditor;
using UnityEngine;
namespace HoaSon.EditorTools
{
    /// <summary>
    /// Tự đặt cách nhập file nhạc nền: mọi file âm thanh trong <c>Assets/Resources/Music</c> được nén Vorbis và phát dạng
    /// "streaming" (đọc dần từ đĩa khi phát, không nạp cả bài vào bộ nhớ). Nhờ vậy bản build gọn và không tốn RAM cho nhạc dài.
    /// Chạy tự động mỗi khi Unity nhập (import) một file âm thanh nên không cần chỉnh tay trong Inspector.
    /// </summary>
    public class MusicImporter:AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if(!assetPath.StartsWith("Assets/Resources/Music/"))return;
            var importer=(AudioImporter)assetImporter;
            var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.Streaming;
            settings.compressionFormat=AudioCompressionFormat.Vorbis;
            settings.quality=0.6f;
            importer.defaultSampleSettings=settings;
            importer.forceToMono=false;
        }
    }
}
