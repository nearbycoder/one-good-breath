using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

/// <summary>
/// The pipeline ships shaders for effects this game never switches on (lens dirt, motion blur, two other tone mappers, screens in HDR, headsets). Every one of them would be compiled for every
/// platform and downloaded by every player. This throws out what cannot be reached. At least one version of everything stays, so nothing ever goes missing.
/// </summary>
sealed class Strip : IPreprocessShaders
{
    public int callbackOrder => 100;
    static readonly HashSet<string> never = new()
    {
        "_DISTORTION", "_CHROMATIC_ABERRATION", "_BLOOM_LQ_DIRT", "_BLOOM_HQ_DIRT", "_TONEMAP_NEUTRAL", "_TONEMAP_AGX", "_HDR_GRADING", "_ENABLE_ALPHA_OUTPUT", "DEBUG_DISPLAY", "SCREEN_COORD_OVERRIDE", "HDR_INPUT", "HDR_ENCODING",
        "HDR_COLORSPACE_CONVERSION", "HDR_COLORSPACE_CONVERSION_AND_ENCODING", "_HDR_OVERLAY", "_EASU_RCAS_AND_HDR_INPUT", "_RCAS", "_POINT_SAMPLING", "_GAMMA_20", "_USE_FAST_SRGB_LINEAR_CONVERSION", "_ORTHOGRAPHIC", "_GBUFFER_NORMALS_OCT",
        "STEREO_INSTANCING_ON", "STEREO_MULTIVIEW_ON", "UNITY_SINGLE_PASS_STEREO", "STEREO_CUBEMAP_RENDER_ON", "_GTAO_MODE", "_GTAO_DEPTH_PYRAMID", "_INTERLEAVED_GRADIENT", "_SOURCE_DEPTH_LOW", "_SOURCE_DEPTH_MEDIUM", "_SOURCE_DEPTH_HIGH", "_SAMPLE_COUNT_LOW", "_SAMPLE_COUNT_HIGH",   // the occlusion settings in Setup.cs leave one version
        "_FOVEATED_RENDERING_NON_UNIFORM_RASTER", "DOTS_INSTANCING_ON", "LOD_FADE_CROSSFADE",
    };
    static readonly string[] unused =
    {
        "BokehDepthOfField", "CameraMotionBlur", "ClusterDeferred", "StencilDeferred", "SubpixelMorphologicalAntialiasing", "TemporalAA", "PaniniProjection", "LensFlareDataDriven", "LensFlareScreenSpace", "LutBuilderHdr", "Edge Adaptive Spatial Upsampling", "Lit", "Simple Lit",
        "DBuffer", "Decal", "Terrain", "2D/", "Particles", "ComputeScreenSpaceReflection", "BlitHDROverlay", "FogDeferred", "Stop NaN", "Nature", "Autodesk",
    };
    static bool Unused(string n)
    {
        if (n.StartsWith("OGB/") || !(n.StartsWith("Universal Render Pipeline/") || n.StartsWith("Hidden/Universal"))) return false; n = n[(n.IndexOf('/') + 1)..]; if (n.StartsWith("Universal Render Pipeline/")) n = n["Universal Render Pipeline/".Length..];
        foreach (var u in unused) if (u.Length < 5 ? n == u : n.StartsWith(u, System.StringComparison.OrdinalIgnoreCase)) return true; return false;
    }

    public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
    {
        int was = data.Count; if (was <= 1) return;
        if (Unused(shader.name)) { while (data.Count > 1) data.RemoveAt(data.Count - 1); }
        else for (int i = data.Count - 1; i >= 0 && data.Count > 1; i--) { bool bad = false; foreach (var k in data[i].shaderKeywordSet.GetShaderKeywords()) if (never.Contains(k.name)) { bad = true; break; } if (bad) data.RemoveAt(i); }
        if (was > 40) Debug.Log($"BUILD strip {shader.name} {snippet.passName} {snippet.shaderType}: {was} -> {data.Count}");
    }
}
