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
	float ru = texture(dz, vec2(s / 120.0, (dp.y + s * 0.2) / 420.0)).g * 0.6 + texture(dz, dp.xz / 90.0 + dp.y / 200.0).r * 0.4, red = smoothstep(1.3, 2.2, vcol.r / max(vcol.b, 0.01)); c = mix(c, vec3(0.2, 0.075, 0.03) * (0.7 + ru), smoothstep(0.62 - red * 0.2, 0.76 - red * 0.1, ru) * 0.85);
	ALBEDO = c;
	EMISSION += ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX);
	FOG = mist(VERTEX);
}
