shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_back;
#include "light.gdshaderinc"
// Every window in the parish is one flat quad with a drawing of a window on it. Where the drawing shows bare glass, this works out where a line from the eye would land in a room behind: game/glow.js of the browser game, word for word but for the names
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D dz : filter_linear_mipmap, repeat_enable; uniform samplerCube sky_day : filter_linear_mipmap; uniform samplerCube sky_night : filter_linear_mipmap;
varying vec4 vcol; varying vec3 wxP; varying vec3 wxNw;
float wxH(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float wxN(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(wxH(i), wxH(i + vec2(1.0, 0.0)), f.x), mix(wxH(i + vec2(0.0, 1.0)), wxH(i + 1.0), f.x), f.y); }

  vec3 gwCol(float s) { return s < 0.25 ? vec3(0.62, 0.5, 0.32) : s < 0.45 ? vec3(0.5, 0.34, 0.26) : s < 0.65 ? vec3(0.42, 0.47, 0.36) : s < 0.85 ? vec3(0.58, 0.54, 0.46) : vec3(0.4, 0.45, 0.52); }
  float gwMan(vec2 p, float x, float h) { p.x -= x; float d = length(p - vec2(0.0, h - 2.6)) - 2.3; vec2 b = p - vec2(0.0, clamp(p.y, 8.0, h - 9.0)); d = min(d, length(b) - (3.1 + 0.9 * smoothstep(h - 13.0, h - 8.0, p.y))); return smoothstep(0.4, -0.4, d); }   // (somebody standing there)
  // p: where on the glass, in units along and up from the floor; d: the way he's looking, z into the room; W: how wide the glass is. out: how it's lit, by its own lamps
  vec3 gwRoom(vec2 p, vec3 d, float W, float s, float kind, float T) {
    d.z = max(d.z, 0.04); float D = kind > 0.5 ? 74.0 : 46.0, side = kind > 0.5 ? 7.0 : 15.0; vec2 lo = vec2(-side, 0.0), hi = vec2(W + side, 33.0); vec3 o = vec3(p, 0.0);
    float tx = ((d.x > 0.0 ? hi.x : lo.x) - p.x) / (abs(d.x) < 1e-3 ? 1e-3 * (d.x < 0.0 ? -1.0 : 1.0) : d.x), ty = ((d.y > 0.0 ? hi.y : lo.y) - p.y) / (abs(d.y) < 1e-3 ? 1e-3 * (d.y < 0.0 ? -1.0 : 1.0) : d.y), tz = D / d.z, t = min(min(tx, ty), tz); vec3 h = o + d * t, c; float r2 = fract(s * 57.3), r3 = fract(s * 131.7);
    if (kind < 0.5) {   // a room in a house: paper on the wall, a picture, something to sit on, a lamp
      vec3 L = vec3(mix(4.0, W - 4.0, r2), r3 < 0.5 ? 27.0 : 14.0, r3 < 0.5 ? 24.0 : 38.0), w = gwCol(s); float back = step(tz, min(tx, ty)); vec2 b = h.xy;
      c = t == ty ? (d.y > 0.0 ? vec3(0.66) : vec3(0.2, 0.12, 0.07)) : w * (0.9 + 0.1 * step(0.5, fract((back > 0.5 ? b.x : h.z) * 0.33))) * (h.y < 9.0 ? 0.62 : 1.0);
      if (back > 0.5) { vec2 f = abs(b - vec2(mix(2.0, W - 2.0, r3), 20.0)) - vec2(4.6, 3.4); float e = max(f.x, f.y); if (e < 0.8) c = e > 0.0 ? vec3(0.12, 0.07, 0.03) : mix(vec3(0.2, 0.32, 0.24), vec3(0.5, 0.56, 0.6), smoothstep(-2.0, 2.0, b.y - 20.0 + sin(b.x) * 0.8)); vec2 g = abs(b - vec2(W * r2, 0.0)) - vec2(11.0, 9.5); if (max(g.x, g.y) < 0.0) c = mix(vec3(0.24, 0.07, 0.06), vec3(0.09, 0.13, 0.1), step(0.5, r3)) * (g.y > -1.6 ? 1.4 : 1.0); }
      vec3 v = L - h; c *= 0.16 + 230.0 / (190.0 + dot(v, v)); vec3 m = o + d * (30.0 / d.z); if (r2 > 0.6 && 30.0 / d.z < t) c = mix(c, vec3(0.05, 0.035, 0.03), gwMan(m.xy, mix(3.0, W - 3.0, r3) + sin(T * 0.13 + s * 40.0) * 5.0, 28.0));
      vec3 q = o + d * (L.z / d.z) - L; c += vec3(1.0, 0.72, 0.36) * exp(-dot(q.xy, q.xy) * (r3 < 0.5 ? 0.16 : 0.05)) * 1.6; return c; }
    vec2 b = h.xy; float back = step(tz, min(tx, ty)); vec3 wall = kind < 1.5 ? vec3(0.3, 0.13, 0.055) : kind < 2.5 ? vec3(0.42, 0.48, 0.5) : kind < 3.5 ? vec3(0.66, 0.68, 0.62) : mix(vec3(0.6, 0.52, 0.38), vec3(0.45, 0.52, 0.46), r2), amb;
    c = t == ty ? (d.y > 0.0 ? (kind < 1.5 ? vec3(0.22, 0.12, 0.06) : vec3(0.6)) : (kind < 1.5 ? vec3(0.13, 0.05, 0.03) : kind > 2.5 && kind < 3.5 ? mix(vec3(0.12), vec3(0.5), step(1.0, mod(floor(h.x / 6.0) + floor(h.z / 6.0), 2.0))) : vec3(0.24, 0.17, 0.11))) : wall;
    if (t != ty && kind > 2.5 && kind < 3.5) { vec2 g = fract(vec2(back > 0.5 ? h.x : h.z, h.y) / 3.4); c *= 0.75 + 0.25 * step(0.09, min(g.x, g.y)); }
    float u = back > 0.5 ? b.x : h.z + 200.0;
    if (kind < 1.5 && t != ty && h.y > 13.0 && h.y < 28.0 && (back > 0.5 || h.z > 46.0)) {   // bottles, with a light behind them
      float sh = floor((b.y - 13.0) / 5.0), x = u / 1.9 + sh * 7.0, k = wxH(vec2(floor(x), sh)); vec2 g = vec2(fract(x) - 0.5, fract((b.y - 13.0) / 5.0)); c = vec3(1.0, 0.52, 0.17) * 0.75; float bt = step(abs(g.x), g.y < 0.5 ? 0.34 : 0.13) * step(g.y, 0.62 + 0.24 * k); c = mix(c, k < 0.3 ? vec3(0.06, 0.2, 0.07) : k < 0.55 ? vec3(0.5, 0.2, 0.03) : k < 0.8 ? vec3(0.62, 0.55, 0.42) : vec3(0.3, 0.05, 0.04), bt); if (g.y < 0.09) c = vec3(0.1, 0.045, 0.02); }
    else if (kind > 3.5 && t != ty && h.y > 3.0 && h.y < 27.0) {   // shelves with whatever it is they sell
      float sh = floor(h.y / 6.0), x = u / 3.6 + sh * 3.0, k = wxH(vec2(floor(x), sh + floor(s * 60.0))), g = fract(h.y / 6.0); vec3 a = 0.5 + 0.45 * cos(6.283 * (k * 1.3 + vec3(0.0, 0.36, 0.62))); c = g < 0.1 ? vec3(0.35, 0.26, 0.17) : g < 0.38 + 0.5 * fract(k * 7.7) && abs(fract(x) - 0.5) < 0.44 ? mix(vec3(dot(a, vec3(0.33))), a, 0.62) * 0.8 : vec3(0.12, 0.09, 0.07); }
    else if (kind > 2.5 && kind < 3.5 && back > 0.5 && b.y > 20.0 && b.y < 29.0) { vec2 g = vec2(fract(b.x / 17.0), (b.y - 20.0) / 9.0); if (g.x > 0.06 && g.x < 0.94) c = vec3(1.0, 0.62, 0.16) * 1.1 * (1.0 - 0.75 * step(0.5, fract(g.y * 5.0)) * step(0.14, g.x) * step(g.x, 0.5 + 0.36 * wxH(vec2(floor(g.y * 5.0), floor(b.x / 17.0)))) * step(g.y, 0.8)); }
    else if (kind > 1.5 && kind < 2.5 && back > 0.5) { vec2 g = b - vec2(W * 0.5, 19.0); if (abs(g.x) < 15.0 && abs(g.y) < 6.0) { vec2 k = floor(g / vec2(5.0, 4.0)), f = fract(g / vec2(5.0, 4.0)); c = f.x > 0.14 && f.x < 0.82 && f.y > 0.12 && f.y < 0.86 && wxH(k + 9.0) > 0.25 ? vec3(0.75, 0.75, 0.68) * (0.75 + 0.25 * step(0.4, fract(f.y * 5.0))) : vec3(0.28, 0.17, 0.08); } }
    // lamps hung over the counter: a row of warm shades in the pub, strips in the rest
    float gap = kind < 1.5 ? 17.0 : 26.0, lx = (floor(h.x / gap) + 0.5) * gap; vec3 v = vec3(lx, 27.0, 42.0) - h; amb = kind < 1.5 ? vec3(1.0, 0.56, 0.24) : kind < 2.5 ? vec3(0.85, 0.95, 1.0) : vec3(1.0, 0.85, 0.62); c *= amb * (kind < 1.5 ? 0.22 : 0.42) + amb * 330.0 / (260.0 + dot(v, v)) * (kind < 1.5 ? 1.0 : 0.75);
    float tc = 44.0 / d.z; vec3 q = o + d * tc; if (tc < t) { for (int i = 0; i < 2; i++) { float f = float(i), k = fract(r2 * 3.1 + f * 0.47); if (k > 0.25) { float m = gwMan(q.xy, W * (0.18 + 0.62 * k) + sin(T * (0.21 + 0.1 * f) + f * 2.0) * 3.0, 27.5 + 2.0 * k); c = mix(c, (i > 0 ? vec3(0.05, 0.08, 0.06) : vec3(0.1, 0.05, 0.045)) * (q.y > 22.0 ? 2.4 : 1.6), m); } }
      if (q.y < 12.5) c = (q.y > 11.3 ? vec3(0.46, 0.27, 0.12) : kind > 2.5 && kind < 3.5 ? vec3(0.4, 0.42, 0.42) : vec3(0.17, 0.08, 0.04) * (0.75 + 0.25 * step(0.12, fract(q.x / 9.0)))) * amb;   // the counter
      vec2 g = vec2(q.x - (floor(q.x / gap) + 0.5) * gap, q.y - 26.5); c += kind < 1.5 ? vec3(1.0, 0.6, 0.24) * (exp(-dot(g, g) * 0.35) * 2.6 + exp(-dot(g, g) * 0.03) * 0.3) : vec3(1.0, 0.95, 0.85) * smoothstep(1.0, 0.5, abs(g.y - 3.0)) * step(abs(g.x), 10.0) * 1.5; }
    return c; }
void vertex() { vcol = CUSTOM0; wxP = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz * U; wxNw = NORMAL; }
void fragment() {
	vec3 col3 = texture(map, UV).rgb * vcol.rgb, emi = vec3(0.0); float vLit = vcol.a;

      float gwG = 0.0; if (vLit > 0.5) {
        float shop = step(2.0, vLit), s = vLit - 1.0 - shop, lum = dot(col3, vec3(0.333)), r = fract(s * 7.31), r2 = fract(r * 13.7), r3 = fract(r * 37.1), kind = shop * floor(s * 10.0 + 0.001); vec2 q = fract(UV * vec2(4.0, 2.0)), uq = UV * vec2(4.0, 2.0);
        vec3 rel = wxP - g_eye, Tn = normalize(vec3(wxNw.z, 0.0, -wxNw.x) + 1e-5); vec2 du = vec2(dFdx(uq.x), dFdy(uq.x)), dv = vec2(dFdx(uq.y), dFdy(uq.y)), dt = vec2(dFdx(dot(rel, Tn)), dFdy(dot(rel, Tn))), dy = vec2(dFdx(rel.y), dFdy(rel.y)); float W = dot(dt, du) / max(dot(du, du), 1e-12), H = clamp(dot(dy, dv) / max(dot(dv, dv), 1e-12), 8.0, 40.0), sg = W < 0.0 ? -1.0 : 1.0; W = clamp(abs(W), 6.0, 160.0);
        vec2 e = min(q, 1.0 - q) * vec2(W, H); float glass = shop > 0.5 ? smoothstep(0.7, 0.9, min(min(e.x, e.y), abs(q.x - 0.5) * W)) : 1.0 - smoothstep(0.58, 0.74, lum), bare = shop > 0.5 ? glass : 1.0 - smoothstep(0.09, 0.17, lum); gwG = glass;
        float on = shop > 0.5 ? clamp((g_night * 1.25) * 0.8, 0.0, 1.0) : smoothstep(s, s + 0.012, (0.5 * g_night)), tv = shop < 0.5 && r < 0.14 && r2 > 0.3 ? 1.0 : 0.0, day = 0.055 * (1.0 - g_night); vec3 d = rel / max(length(rel), 0.01); d = vec3(dot(d, Tn) * sg, d.y, -dot(d, wxNw));
        vec3 room = on + day > 0.002 && glass > 0.01 && dot(rel, rel) > 1.0 && (on > 0.01 || dot(rel, rel) < 640000.0) ? gwRoom(vec2(q.x * W, q.y * H + (shop > 0.5 ? 8.0 : 12.0)), d, W, shop > 0.5 ? fract(s * 10.0) : r, kind, g_time) : vec3(0.0), hue = shop > 0.5 ? vec3(1.0) : mix(vec3(1.0, 0.47, 0.15), vec3(1.0, 0.63, 0.3), r3), cloth = (r3 < 0.4 ? vec3(1.0, 0.47, 0.14) : r3 < 0.7 ? vec3(0.9, 0.24, 0.1) : vec3(0.85, 0.6, 0.22)) * (0.72 + 0.28 * sin(q.x * (46.0 + 20.0 * r3) + 5.0 * r2)) * (0.62 + 0.38 * smoothstep(1.0, 0.2, abs(q.y - 0.7)));
        if (tv > 0.5) { float t = g_time * 1.7 + r * 90.0; hue = mix(vec3(0.25, 0.45, 1.0), vec3(0.7, 0.8, 1.0), wxH(vec2(floor(t), 3.0))) * (0.45 + 0.75 * wxN(vec2(t * 2.3, r * 50.0)) * (0.6 + 0.4 * wxH(vec2(floor(t * 2.0), r)))) * 1.3; cloth *= hue * 0.8; }
        float drawn = shop > 0.5 || r2 > 0.3 ? 0.0 : 1.0; room *= hue * (shop > 0.5 ? 1.25 : 1.55 + 0.7 * r3); if (shop > 0.5) { col3 *= 1.0 - glass;   }
        emi += mix(room * mix(day * bare, 1.0, on) * glass, cloth * 0.62 * on * glass, max(drawn, (1.0 - bare) * 0.62 * (1.0 - shop))) * 1.35;
      }
	ALBEDO = col3; EMISSION = ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX);

      if (gwG > 0.01) { vec3 V = normalize(g_eye - wxP); vec2 pn = floor(UV * vec2(8.0, 4.0)); vec3 n = normalize(wxNw + (vec3(wxH(pn + floor(vLit * 900.0)), wxH(pn + 5.0), wxH(pn + 11.0)) - 0.5) * 0.045 + (texture(dz, wxP.xz * 0.011 + wxP.y * 0.013).rgb - 0.5) * 0.05); vec3 R = reflect(-V, n); float c5 = 1.0 - clamp(dot(n, V), 0.0, 1.0), fr = 0.085 + 0.8 * c5 * c5 * c5 * c5;
        vec3 sk = mix(textureLod(sky_day, vec3(R.x, abs(R.y), R.z), 1.0).rgb, textureLod(sky_night, vec3(R.x, abs(R.y), R.z), 1.0).rgb, g_night); sk = mix(vec3(0.2, 0.19, 0.17) * (0.12 + (1.0 - g_night)), sk, smoothstep(-0.02, 0.2, R.y + (texture(dz, R.xz * 0.35 + pn * 0.07).r - 0.5) * 0.3)); ALBEDO *= 1.0 - fr * gwG; emi = mix(emi, sk, fr * gwG); }
	EMISSION = ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX) + emi; FOG = mist(VERTEX);
}
