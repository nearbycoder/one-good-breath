using System.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

/// <summary>Compiles every pass of our own shaders for the graphics systems we ship and says what is wrong: tools/unity.sh ShaderCheck.Run. The import alone does not: it only looks at a shader when something draws with it.</summary>
public static class ShaderCheck
{
    static readonly string[][] sets = { new string[0], new[] { "OGB_LOW" }, new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT", "_SCREEN_SPACE_OCCLUSION" } };
    /// <summary>Everything between new assets and a player you can look at, in one start of the editor.</summary>
    public static void Dev() { Setup.Run(); if (!Run(false)) return; BuildGame.Dev(); }
    public static void Run() => Run(true);
    static bool Run(bool all)
    {
        var apis = new[] { (ShaderCompilerPlatform.Vulkan, BuildTarget.StandaloneLinux64), (ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL), (ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64), (ShaderCompilerPlatform.Metal, BuildTarget.StandaloneOSX) }; int bad = 0, n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/OGB" }))
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); var sub = ShaderUtil.GetShaderData(s).GetSubshader(0);
            for (int p = 0; p < sub.PassCount; p++) foreach (var (api, target) in all ? apis : apis.Take(2)) foreach (var keys in sets) foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment })
            {
                var r = sub.GetPass(p).CompileVariant(stage, keys, api, target); n++; if (r.Success) continue; bad++; foreach (var m in r.Messages.Where(m => m.severity == ShaderCompilerMessageSeverity.Error).Take(3)) Debug.Log($"KIT shader {s.name} {sub.GetPass(p).Name} {stage} {api} [{string.Join(" ", keys)}]: {m.message} at {System.IO.Path.GetFileName(m.file)}:{m.line}");
            }
        }
        Debug.Log($"KIT shaders: {n} versions, {bad} broken"); if (bad > 0) EditorApplication.Exit(4); return bad == 0;
    }
}
