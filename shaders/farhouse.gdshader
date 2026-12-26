shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_disabled, shadows_disabled;
#include "light.gdshaderinc"
// a house in the distance: its windows and door are painted on. CUSTOM1: how far along the wall, how far up, how long the wall is, and 0 none, 1 one storey, 2 two
varying vec3 vc; varying vec4 vf;
uniform sampler2D uMask : filter_nearest, repeat_disable; uniform vec4 uBox;
// (UV: whose house. Where its square is built properly it is folded away)
void vertex() { vc = CUSTOM0.rgb; vf = CUSTOM1; if (textureLod(uMask, (UV - uBox.xy) * uBox.zw, 0.0).r > 0.5) VERTEX = vec3(0.0, -1e6, 0.0); }
void fragment() {
	vec3 c = vc; if (vf.w > 0.5) { float st = vf.w > 1.5 ? 29.0 : 38.0, n = max(1.0, floor(vf.z / st)), x = (fract(vf.x / vf.z * n) - 0.5) * vf.z / n, y = mod(vf.y, 34.0), w = vf.w > 1.5 ? 7.5 : 10.0; vec2 f = vec2(fwidth(vf.x), fwidth(vf.y)) + 0.01;
		float on = (1.0 - smoothstep(w - f.x * 0.5, w + f.x * 0.5, abs(x))) * (1.0 - smoothstep(10.5 - f.y * 0.5, 10.5 + f.y * 0.5, abs(y - 21.0))); on *= min(1.0, 22.0 / max(f.x, f.y)); c = mix(c, vec3(0.035, 0.045, 0.055), on * 0.85 * step(0.0, vf.y)); EMISSION = vec3(1.0, 0.62, 0.3) * on * g_night * 0.5 * step(0.55, fract(floor(vf.x / vf.z * n) * 0.37 + vf.z * 0.713)); }
	c *= vf.w > 0.0 && vf.y < 9.0 ? 0.6 : 1.0; ALBEDO = c; LIT
}
