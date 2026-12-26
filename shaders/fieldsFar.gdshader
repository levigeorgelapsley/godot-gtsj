shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, skip_vertex_transform, cull_back;
#include "light.gdshaderinc"
uniform sampler2D uFLab : filter_nearest, repeat_disable; uniform sampler2D uFNear : filter_linear, repeat_disable; uniform sampler2D uFBook : filter_nearest, repeat_disable; uniform sampler2D uFNz : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D uFPh : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D uFLo : source_color, filter_linear_mipmap, repeat_enable; uniform sampler2D uFTar : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D uFTarLo : source_color, filter_linear_mipmap, repeat_enable; uniform vec4 uFBox; uniform vec2 uFSize; uniform float lift = 0.0; varying vec2 wp;
uniform sampler2D uOver : source_color, filter_linear_mipmap, repeat_disable; uniform sampler2D uMask : filter_nearest, repeat_disable; uniform vec4 uBox; uniform vec4 uMine;   // (uBox: all of the map, that uMask is a picture of. uMine: the part of it that these fields and uOver are)
vec2 fLab(ivec2 i) { return texelFetch(uFLab, clamp(i, ivec2(0), ivec2(uFSize) - 1), 0).rg; }
    float fRow(float s, float per, float px) { return cos(s * 6.2832 / per) * (1.0 - smoothstep(per * 0.1, per * 0.3, px)); }
    // near 1 and right in what it averages: a photo without its own colour
    vec3 fGrain(sampler2D t, sampler2D lo, vec2 u, float b) { return texture(t, u, b).rgb / textureLod(lo, vec2(0.5), 7.0).rgb; }
    vec3 fields(vec2 p, float px, out vec2 push) {
      push = vec2(0.0); vec4 n1 = texture(uFNz, p / 5200.0), n2 = texture(uFNz, p.yx / 760.0 + 0.37); vec2 wv = (n2.rg - 0.5) * 30.0 * (1.0 - smoothstep(20.0, 60.0, px));
      vec2 g = (p + wv - uFBox.xy) * uFBox.z - 0.5, f = fract(g); ivec2 i = ivec2(floor(g)); vec2 a = fLab(i), b = fLab(i + ivec2(1, 0)), c = fLab(i + ivec2(0, 1)), d = fLab(i + ivec2(1, 1));
      float wa = (1.0 - f.x) * (1.0 - f.y), wb = f.x * (1.0 - f.y), wc = (1.0 - f.x) * f.y, wd = f.x * f.y, A = wa + (b == a ? wb : 0.0) + (c == a ? wc : 0.0) + (d == a ? wd : 0.0), B = wb + (c == b ? wc : 0.0) + (d == b ? wd : 0.0), D = wc + (d == c ? wd : 0.0);
      vec2 id = a; float w = A; if (B > w) { id = b; w = B; } if (D > w) { id = c; w = D; } if (wd > w) id = d;
      ivec2 q = ivec2(id * 255.0 + 0.5); vec4 k = texelFetch(uFBook, q, 0); vec3 col = texelFetch(uFBook, q + ivec2(0, 256), 0).rgb; col = pow(col, vec3(2.2)) * vec3(0.53, 0.6, 0.5); col = moss(col); int ty = int(k.r * 15.94);
      vec2 nr = texture(uFNear, (p - uFBox.xy) * uFBox.z / uFSize).rg; float e = nr.r * 110.0, fine = 1.0 - smoothstep(3.0, 14.0, px);
      vec3 gr = fGrain(uFPh, uFLo, p / 58.0, 0.0), g2 = fGrain(uFPh, uFLo, p.yx / 47.0 + 0.3, 1.0); gr = mix(gr, g2, smoothstep(0.35, 0.65, n2.r)); float an = k.b * 3.1416; vec2 dr = vec2(-sin(an), cos(an)); float s = dot(p, dr) + (n1.g - 0.5) * 60.0, hd = 1.0 - smoothstep(34.0, 44.0, e); s = mix(s, e, step(0.5, hd)); vec2 rd = dr;
      float big = n1.r * 0.6 + n2.r * 0.4;
      if (ty == 3 || ty == 5 || ty == 15) {          // ploughed, potatoes, young corn: earth, in ridges
        float per = ty == 3 ? 8.5 : ty == 5 ? 17.0 : 7.0, r = fRow(s, per, px), r2 = sin(s * 6.2832 / per) * (1.0 - smoothstep(per * 0.1, per * 0.28, px)); vec3 dirt = vec3(0.118, 0.074, 0.043) * (0.75 + 0.5 * big) * (0.8 + 0.4 * n2.a * fine + 0.2 * (1.0 - fine)), gn = dirt;
        dirt *= mix(vec3(1.0), fGrain(uFTar, uFTarLo, p / 40.0, 0.0), 0.7);
        if (ty == 3) col = dirt * (1.0 + 0.3 * r); else { float lf = ty == 5 ? smoothstep(-0.35, 0.25, r + (n2.b - 0.5) * 1.6 * fine + 0.05) : smoothstep(0.1, 0.6, r + (n2.a - 0.5) * fine); float fl = smoothstep(per * 0.1, per * 0.28, px); lf = mix(lf, 0.72, fl); col = mix(dirt, col * mix(vec3(1.0), gr, 0.9) * (0.85 + 0.35 * big), lf); if (ty == 5) col += vec3(0.5, 0.45, 0.5) * step(0.965, n2.a * lf) * 0.7 * fine * (1.0 - smoothstep(1.0, 3.0, px)); }
        push = rd * r2 * (ty == 15 ? 0.25 : 0.62) * (1.0 - hd);
      } else if (ty == 2 || ty == 4) {              // stubble and barley: straw, in lines, with the wheel marks of the sprayer through it
        float r = fRow(s, ty == 2 ? 6.0 : 4.6, px), tr = abs(mod(s, 220.0) - 110.0), tl = 1.0 - smoothstep(2.0, 5.0 + px, abs(tr - 9.0)); col *= mix(vec3(1.0), gr * vec3(1.02, 0.95, 0.95), 0.55) * (0.84 + 0.34 * big); col *= 1.0 + 0.2 * r; if (ty == 2) { col = mix(col, vec3(0.13, 0.19, 0.055), 0.35 * smoothstep(0.45, 0.7, n2.r)); col *= 1.0 + 0.1 * fRow(s, 130.0, px); } else { col *= 1.0 - 0.45 * tl * (1.0 - hd) * (1.0 - smoothstep(6.0, 22.0, px)); col *= 0.93 + 0.14 * n2.g; }
        push = rd * r * 0.12;
      } else if (ty == 13 || ty == 14) {            // yards and mud
        col *= mix(vec3(1.0), fGrain(uFTar, uFTarLo, p / 90.0, 0.0), 0.85) * (0.8 + 0.4 * big);
      } else {                                    // grass, of one sort or another
        vec3 G = mix(vec3(1.0), gr, ty == 10 ? 0.7 : 0.88) * (0.8 + 0.4 * big); col *= G; { vec4 n3 = texture(uFNz, p / 233.0), n4 = texture(uFNz, p.yx / 1710.0 + 0.61); col *= 0.9 + 0.55 * (n3.g - 0.5) * (1.0 - smoothstep(24.0, 90.0, px)) + 0.5 * (n4.b - 0.5); col = mix(col, col * vec3(1.16, 0.98, 0.82), smoothstep(0.5, 0.72, n4.r) * 0.7); }
        if (ty == 0) { float cl = smoothstep(0.56, 0.7, n2.g * 0.6 + n1.b * 0.4); col = mix(col, col * vec3(0.72, 0.86, 0.62), cl * 0.6); col = mix(col, col * vec3(1.35, 1.12, 0.95), smoothstep(0.58, 0.8, n1.g) * 0.55); }
        else if (ty == 1) col *= 1.0 + 0.075 * fRow(s, 118.0, px);
        else if (ty == 9) col *= 1.0 + 0.03 * fRow(s, 64.0, px);
        else if (ty == 6) { float cl = smoothstep(0.5, 0.6, texture(uFNz, p / 410.0).b * 0.55 + n2.b * 0.25 + n1.r * 0.25); col = mix(col, vec3(0.075, 0.088, 0.03) * (0.7 + 0.6 * n2.a), cl * 0.75 * (0.4 + 0.6 * fine)); }
        else if (ty == 8) { col = mix(col, vec3(0.36, 0.30, 0.13), 0.35 * smoothstep(0.4, 0.7, n2.r)); col += vec3(0.22, 0.17, 0.02) * step(0.86, n2.a) * fine; }
        else if (ty == 7 || ty == 11 || ty == 12) { vec3 he = ty == 12 ? vec3(0.09, 0.062, 0.035) : vec3(0.125, 0.066, 0.075), ta = vec3(0.26, 0.205, 0.095); col = mix(col, he * (0.7 + 0.7 * n2.g), 0.85 * smoothstep(0.42, 0.6, n1.g * 0.5 + n2.r * 0.5)); col = mix(col, ta, 0.55 * smoothstep(0.5, 0.72, n1.b * 0.55 + n2.g * 0.45)); if (ty != 12) col = mix(col, vec3(0.42, 0.29, 0.02), 0.7 * smoothstep(0.66, 0.78, n2.b * 0.4 + n1.g * 0.6) * (0.5 + 0.5 * step(0.5, n2.a))); col = mix(col, vec3(0.18), 0.6 * smoothstep(0.74, 0.8, n2.g * 0.7 + n1.a * 0.3) * fine); }
        else if (ty == 10) col = mix(col, vec3(0.105, 0.062, 0.028) * (0.6 + 0.8 * n2.a), 0.65 * smoothstep(0.35, 0.6, n2.g));
      }
      // rank grass along the hedge, and the dark under it. (Far off, that's all of the hedge there is)
      float hw = 11.0 + px * 0.55; vec3 rank = vec3(0.075, 0.098, 0.028) * mix(vec3(1.0), gr, 0.8) * (0.8 + 0.5 * n2.g); col = mix(col, rank, 0.72 * (1.0 - smoothstep(16.0, 32.0 + 14.0 * n2.r, e)) * (ty == 13 ? 0.2 : 1.0));
      col = mix(col, vec3(0.022, 0.032, 0.011), (1.0 - smoothstep(hw * 0.55, hw * 1.15, e)) * 0.9 * min(1.0, 26.0 / hw));
      return col;
    }void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz * U;
	VERTEX = lifted((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, lift); NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
	vec2 bu = (wp - uBox.xy) * uBox.zw, wq = wp; bool in_ = bu.x > 0.0 && bu.y > 0.0 && bu.x < 1.0 && bu.y < 1.0; if (in_ && texture(uMask, bu).r > dither(FRAGCOORD.xy) + 0.002) discard; bu = (wp - uMine.xy) * uMine.zw; if (bu.x < 0.0 || bu.y < 0.0 || bu.x > 1.0 || bu.y > 1.0) { bu = abs(mod(bu + 1.0, 2.0) - 1.0); wq = uMine.xy + bu / uMine.zw; }   // (past the edge of the map: the same again, backwards)
	vec2 push; float px = max(length(dFdx(wp)), length(dFdy(wp))); ALBEDO = fields(wq, px, push); NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(push.x, 0.0, push.y, 0.0)).xyz);
	{ vec4 o = texture(uOver, bu); ALBEDO = mix(ALBEDO, vec3(0.17, 0.17, 0.175), texture(uFNear, (wq - uFBox.xy) * uFBox.z / uFSize).g); ALBEDO = mix(ALBEDO, o.rgb, smoothstep(45.0, 130.0, px)); }
	EMISSION = vec3(0.0); LIT
}
