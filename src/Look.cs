using Godot;
using System;
using System.Collections.Generic;

/// The last things done to the picture, on the graphics card: shaders/look.glsl says what and in what order. Runs on the drawing thread, so what it reads is set whole from outside
[GlobalClass]
public partial class Look : CompositorEffect
{
    /// fog r g b; from, to, mist, 1 / its depth; towards the sun; the haze round the sun; the grade of the darks, and of the lights
    public class Hour { public Vector4 Fog, FogAt, Sun, Haze, Darks, Lights; public float Exposure = 1.4f, Night; } public Hour Now = new(); public bool Corners = true, Glow;
    RenderingDevice rd; Rid sh, pipe, shH, pipeH, near, soft, ubo; readonly byte[] b = new byte[12 * 16], h = new byte[48]; const string C = "gtsj"; Vector2I was;
    public Look() { EffectCallbackType = EffectCallbackTypeEnum.PostTransparent; AccessResolvedColor = true; AccessResolvedDepth = true; }
    bool Ready()
    {
        if (rd != null) return true; rd = RenderingServer.GetRenderingDevice(); if (rd == null) return false; Rid S(string f) => rd.ShaderCreateFromSpirV(GD.Load<RDShaderFile>("res://shaders/" + f + ".glsl").GetSpirV());
        sh = S("look"); shH = S("look_half"); pipe = rd.ComputePipelineCreate(sh); pipeH = rd.ComputePipelineCreate(shH); ubo = rd.UniformBufferCreate((uint)b.Length);
        near = rd.SamplerCreate(new RDSamplerState()); soft = rd.SamplerCreate(new RDSamplerState { MinFilter = RenderingDevice.SamplerFilter.Linear, MagFilter = RenderingDevice.SamplerFilter.Linear }); return true;
    }
    static RDUniform Im(int at, Rid t) { var u = new RDUniform { UniformType = RenderingDevice.UniformType.Image, Binding = at }; u.AddId(t); return u; }
    static RDUniform Tx(int at, Rid s, Rid t) { var u = new RDUniform { UniformType = RenderingDevice.UniformType.SamplerWithTexture, Binding = at }; u.AddId(s); u.AddId(t); return u; }
    void Half(Rid to, Rid from, Rid s, Vector2I z, Vector4 lens, float what, float x = 0, float y = 0)
    {
        void V(int o, Vector4 v) { for (int i = 0; i < 4; i++) BitConverter.TryWriteBytes(h.AsSpan(o * 16 + i * 4), v[i]); } V(0, new(z.X, z.Y, 1f / z.X, 1f / z.Y)); V(1, lens); V(2, new(what, x, y, 0));
        var set = UniformSetCacheRD.GetCache(shH, 0, new Godot.Collections.Array<RDUniform> { Im(0, to), Tx(1, s, from) }); long l = rd.ComputeListBegin(); rd.ComputeListBindComputePipeline(l, pipeH); rd.ComputeListBindUniformSet(l, set, 0); rd.ComputeListSetPushConstant(l, h, 48); rd.ComputeListDispatch(l, (uint)(z.X + 7) / 8, (uint)(z.Y + 7) / 8, 1); rd.ComputeListEnd();
    }
    public override void _RenderCallback(int type, RenderData data)
    {
        if (!Ready() || data.GetRenderSceneBuffers() is not RenderSceneBuffersRD B) return; var z = B.GetInternalSize(); if (z.X < 8 || z.Y < 8) return; var S = data.GetRenderSceneData(); var P = S.GetCamProjection(); var X = S.GetCamTransform(); var n = Now; const float U = World.U;
        var lens = new Vector4(1 / P.X.X, 1 / Math.Abs(P.Y.Y), P.W.Z * U, P.W.Z / P.Z.Z * U); Rid pic = B.GetTexture("render_buffers", "color"), dep = B.GetTexture("render_buffers", "depth"); var a = new Vector2I(Math.Max(1, z.X / 2), Math.Max(1, z.Y / 2));
        const uint use = (uint)(RenderingDevice.TextureUsageBits.StorageBit | RenderingDevice.TextureUsageBits.SamplingBit); if (z != was) { B.ClearContext(C); was = z; }
        Rid T(string k, Vector2I s) => B.HasTexture(C, k) ? B.GetTexture(C, k) : B.CreateTexture(C, k, RenderingDevice.DataFormat.R16G16B16A16Sfloat, use, RenderingDevice.TextureSamples.Samples1, s, 1, 1, true, false);
        Rid ao = T("ao", a), ao2 = T("ao2", a), g0 = T("glow0", a);
        if (Corners) { Half(ao, dep, near, a, lens, 0); Half(ao2, ao, near, a, lens, 1, 1f / a.X, 0); Half(ao, ao2, near, a, lens, 1, 0, 1f / a.Y); }
        if (Glow) { var l = new List<(Rid t, Vector2I s)> { (g0, a) }; for (int i = 1; i < 6; i++) { var q = new Vector2I(Math.Max(1, a.X >> i), Math.Max(1, a.Y >> i)); l.Add((T("glow" + i, q), q)); } Half(g0, pic, soft, a, lens, 2, 1.35f * (1 + 0.5f * n.Night)); for (int i = 1; i < 6; i++) Half(l[i].t, l[i - 1].t, soft, l[i].s, lens, 3); for (int i = 4; i >= 0; i--) Half(l[i].t, l[i + 1].t, soft, l[i].s, lens, 4, 0.8f); }
        void V(int o, Vector4 v) { for (int i = 0; i < 4; i++) BitConverter.TryWriteBytes(b.AsSpan(o * 16 + i * 4), v[i]); } Vector4 W(Vector3 v, float w = 0) => new(v.X, v.Y, v.Z, w);
        V(0, new(z.X, z.Y, 1f / z.X, 1f / z.Y)); V(1, lens); V(2, W(X.Basis.X.Normalized())); V(3, W(X.Basis.Y.Normalized())); V(4, W(X.Basis.Z.Normalized(), X.Origin.Y * U)); V(5, n.Fog); V(6, n.FogAt); V(7, n.Sun); V(8, n.Haze); V(9, n.Darks); V(10, n.Lights); V(11, new(n.Exposure, Corners ? 1 : 0, Glow ? (0.5f + n.Night * 0.12f) * 0.3f : 0, Glow ? 0.2f : 0));
        rd.BufferUpdate(ubo, 0, (uint)b.Length, b); var ub = new RDUniform { UniformType = RenderingDevice.UniformType.UniformBuffer, Binding = 4 }; ub.AddId(ubo);
        var set = UniformSetCacheRD.GetCache(sh, 0, new Godot.Collections.Array<RDUniform> { Im(0, pic), Tx(1, near, dep), Tx(2, near, ao), Tx(3, soft, g0), ub }); long c = rd.ComputeListBegin(); rd.ComputeListBindComputePipeline(c, pipe); rd.ComputeListBindUniformSet(c, set, 0); rd.ComputeListDispatch(c, (uint)(z.X + 7) / 8, (uint)(z.Y + 7) / 8, 1); rd.ComputeListEnd();
    }
}
