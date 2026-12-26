using UnityEditor;
using UnityEngine;

// Only applies to the new Kongling sound bank. World point sources and foley
// are already mono in the masters. Never fold the stereo score down to mono.
sealed class SoundImport : AssetPostprocessor {
    void OnPreprocessAudio(){
        if(!assetPath.StartsWith("Assets/Resources/Sound/",System.StringComparison.Ordinal))return;
        var importer=(AudioImporter)assetImporter;
        bool score=assetPath.Contains("/Score/"),shortClip=assetPath.Contains("/Foley/");
        var s=importer.defaultSampleSettings;
        s.loadType=score?AudioClipLoadType.Streaming:shortClip?
            AudioClipLoadType.DecompressOnLoad:AudioClipLoadType.CompressedInMemory;
        s.preloadAudioData=!score;
        s.compressionFormat=shortClip?AudioCompressionFormat.PCM:AudioCompressionFormat.Vorbis;
        s.quality=score?.82f:.68f;
        s.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
        importer.defaultSampleSettings=s;
        importer.loadInBackground=!shortClip;
    }
}
