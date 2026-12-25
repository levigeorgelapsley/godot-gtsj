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
	vec4 a = texture(dz, dp.xz / 210.0), b2 = texture(dz, dp.zx / 47.0); float tl = smoothstep(1.12, 1.3, vcol.r / max(vcol.b, 0.01));
	{ vec2 q = UV * 46.0 / vec2(6.4, 5.2); float f = 1.0 - smoothstep(0.25, 0.7, fwidth(q.y)), y = fract(q.y), x = fract(q.x + 0.5 * mod(floor(q.y), 2.0)); c = mix(c, vcol.rgb * 0.52 * (0.86 + 0.3 * fract(sin(dot(floor(vec2(q.x + 0.5 * mod(floor(q.y), 2.0), q.y)), vec2(12.99, 78.2))) * 437.5)) * (1.0 + f * (0.24 * cos((x - 0.5) * 6.28) - 0.55 * (1.0 - smoothstep(0.0, 0.2, y)))), tl); }
	c = mix(c, vec3(0.085, 0.1, 0.035), smoothstep(0.56, 0.74, a.r * 0.62 + b2.g * 0.38) * 0.75); c = mix(c, c * 1.5 + 0.03, smoothstep(0.7, 0.8, b2.b) * 0.5);
	ALBEDO = c;
	EMISSION += ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX);
	FOG = mist(VERTEX);
}
