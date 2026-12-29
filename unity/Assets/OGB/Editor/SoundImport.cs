using UnityEditor;
using UnityEngine;

/// <summary>How every clip in Resources/Audio is imported. Long music stays compressed in memory except on the web, where only decoded clips start together and loop without a gap.</summary>
public sealed class SoundImport : AssetPostprocessor
{
    public override uint GetVersion() => 3;
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Audio/")) return; var im = (AudioImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool music = n.StartsWith("m_"), bed = n.StartsWith("amb_") || n == "furnace", cue = n is "m_letgo" or "m_credits";
        im.forceToMono = false; im.loadInBackground = music || bed; im.ambisonic = false;
        var s = im.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .22f : bed ? .25f : .45f; s.loadType = music || bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = !music; im.defaultSampleSettings = s;
        var w = s; w.compressionFormat = AudioCompressionFormat.AAC; w.quality = music ? .2f : .3f; w.loadType = cue ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; im.SetOverrideSampleSettings("WebGL", w); im.ClearSampleSettingOverride("Standalone"); im.ClearSampleSettingOverride("Android");
    }
}
