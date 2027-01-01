shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, shadows_disabled;
#define SHINE sh
#include "light.gdshaderinc"
// Blood on the ground and the walls, game/gore-blood.js of the browser game. The sheet holds how thick it is, sixteen pictures of it, so the edges stay crisp at any size.
// INSTANCE_CUSTOM: which picture, how strong, the thickness it starts at (less as a pool spreads), how dry
uniform float sick = 0.0; uniform sampler2D sheet : filter_linear_mipmap, repeat_disable; varying flat vec4 info; varying vec2 at;
void vertex() { info = INSTANCE_CUSTOM; at = (vec2(mod(info.x, 4.0), floor(info.x * 0.25 + 0.001)) + 0.004 + UV * 0.992) * 0.25; VERTEX = lifted((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, 0.0); VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(VERTEX * 0.9985, 1.0)).xyz; }
void fragment() {
	float a = texture(sheet, at).r, thick = smoothstep(info.z, info.z + 0.42, a), e = max(fwidth(a), 0.02), o = smoothstep(info.z, info.z + e * 1.6, a) * info.y * mix(0.86, 1.0, thick); if (o < 0.01) discard; NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	ALBEDO = mix(mix(vec3(0.032, 0.001, 0.0007), vec3(0.012, 0.0004, 0.0003), smoothstep(0.0, 0.6, thick)), mix(vec3(0.04, 0.006, 0.004), vec3(0.018, 0.002, 0.0016), thick), clamp(info.w, 0.0, 1.0)); ALBEDO = mix(ALBEDO, mix(vec3(0.24, 0.17, 0.055), vec3(0.15, 0.1, 0.03), thick), sick); ALPHA = o;
	float sh = 0.055 * thick * thick * (1.0 - 0.85 * clamp(info.w, 0.0, 1.0));
	LIT
}
