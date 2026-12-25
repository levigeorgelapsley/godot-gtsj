shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, skip_vertex_transform, cull_disabled;
#include "light.gdshaderinc"
uniform vec4 col = vec4(1.0); uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D dz : filter_linear_mipmap, repeat_enable; uniform float lift = 0.0; varying vec3 dp; varying vec3 dn;
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	dp = VERTEX; dn = NORMAL;
	VERTEX = lifted((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, lift); NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
}
void fragment() {
	vec3 c = col.rgb * vcol.rgb * texture(map, UV).rgb; vec2 h = normalize(dn.xz + 1e-4); float s = dot(dp.xz, vec2(-h.y, h.x));
	float st = texture(dz, vec2(s / 95.0, dp.y / 1500.0)).g, bl = texture(dz, vec2(s, dp.y) / 330.0).r; c *= 1.0 - 0.2 * smoothstep(0.55, 0.82, st) * abs(1.0 - abs(dn.y)); c = mix(c, c * vec3(0.74, 0.8, 0.62), smoothstep(0.5, 0.75, bl) * (0.25 + 0.45 * (1.0 - smoothstep(-0.8, 0.2, dn.z))));
	ALBEDO = c;
	EMISSION += ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX);
	FOG = mist(VERTEX);
}
