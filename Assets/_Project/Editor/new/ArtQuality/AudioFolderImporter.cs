using UnityEditor;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Âm thanh user thả vào Audio/new/Sfx (tiếng động) hoặc Audio/new/Music (nhạc nền) tự nhận Import Settings của bảng 1.3 trong docs/guides/asset-setup-manual.md.
    public class AudioFolderImporter : AssetPostprocessor
    {
        public const string SfxFolder = "Assets/_Project/Audio/new/Sfx";
        public const string MusicFolder = "Assets/_Project/Audio/new/Music";

        public enum Kind { None, Sfx, Music }

        public static Kind KindOf(string assetPath)
        {
            if (assetPath.StartsWith(SfxFolder + "/")) return Kind.Sfx;
            return assetPath.StartsWith(MusicFolder + "/") ? Kind.Music : Kind.None;
        }

        public static void Apply(AudioImporter importer, Kind kind)
        {
            if (kind == Kind.None) return;
            var sfx = kind == Kind.Sfx;
            importer.forceToMono = sfx;
            importer.loadInBackground = false;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                // Bản web không phát luồng (Streaming) được, nên nhạc nén trong bộ nhớ.
                loadType = sfx ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = sfx ? 0.7f : 0.6f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            };
        }

        private void OnPreprocessAudio() => Apply((AudioImporter)assetImporter, KindOf(assetPath));
    }
}
