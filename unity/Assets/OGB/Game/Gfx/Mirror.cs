using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OGB
{
    /// <summary>What the water and the wet floor see: a second camera under the surface, turned over. Its picture comes out left to right, and the shaders read it backwards.</summary>
    public sealed class Mirror
    {
        readonly Camera c; RenderTexture rt; static readonly int Tex = Shader.PropertyToID("_OgbMirrorTex"), At = Shader.PropertyToID("_OgbMirror"), N = Shader.PropertyToID("_OgbLampN");
        public Vector4 LampN;
        public Mirror()
        {
            var g = new GameObject("Mirror"); Object.DontDestroyOnLoad(g); c = g.AddComponent<Camera>(); c.enabled = false; c.depth = -20; c.allowHDR = true; c.allowMSAA = false; c.clearFlags = CameraClearFlags.Skybox; c.cullingMask = ~((1 << 4) | (1 << 5)); var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = false; u.renderShadows = false; u.antialiasing = AntialiasingMode.None; u.requiresDepthOption = CameraOverrideOption.Off; u.requiresColorOption = CameraOverrideOption.Off; u.SetRenderer(1);
            Shader.SetGlobalTexture(Tex, Texture2D.blackTexture); RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End;
        }
        // While the mirror draws, its own picture must not be bound as a texture: WebGL refuses every such draw.
        void Begin(ScriptableRenderContext _, Camera q) { if (q != c) return; var v = LampN; v.y = 0; v.z = 1; Shader.SetGlobalVector(N, v); Shader.SetGlobalTexture(Tex, Texture2D.blackTexture); } void End(ScriptableRenderContext _, Camera q) { if (q != c) return; Shader.SetGlobalVector(N, LampN); if (rt) Shader.SetGlobalTexture(Tex, rt); }
        /// <summary>Follows the eye. y is the height of the surface, div how much smaller than the screen the picture is.</summary>
        public void Frame(Camera eye, bool on, float y, int div)
        {
            var p = eye ? eye.transform.position : default; on &= eye && p.y > y + .02f; c.enabled = on; if (!on) { Shader.SetGlobalVector(At, new Vector4(y, 0, 0, 0)); return; }
            int w = Mathf.Max(64, eye.pixelWidth / div), h = Mathf.Max(64, eye.pixelHeight / div);
            if (!rt || rt.width != w || rt.height != h)
            {
                if (rt) rt.Release(); var f = SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf;
                rt = new RenderTexture(w, h, 24, f) { name = "Mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; c.targetTexture = rt; Shader.SetGlobalTexture(Tex, rt);
            }
            Shader.SetGlobalVector(At, new Vector4(y, 1, Mathf.Log(Mathf.Max(w, h), 2) - 2, 0)); Vector3 M(Vector3 v) => new(v.x, -v.y, v.z); var t = c.transform; t.SetPositionAndRotation(new Vector3(p.x, 2 * y - p.y, p.z), Quaternion.LookRotation(M(eye.transform.forward), M(eye.transform.up)));
            c.fieldOfView = eye.fieldOfView; c.aspect = eye.aspect; c.nearClipPlane = eye.nearClipPlane; c.farClipPlane = eye.farClipPlane; c.ResetProjectionMatrix();
            var m = c.worldToCameraMatrix; Vector3 n = m.MultiplyVector(Vector3.up).normalized, o = m.MultiplyPoint(new Vector3(p.x, y + .004f, p.z)); c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n)));
        }
    }
}
