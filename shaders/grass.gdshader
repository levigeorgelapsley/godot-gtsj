shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_disabled, shadows_disabled, skip_vertex_transform;
#include "light.gdshaderinc"
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic; uniform float reach = 384.0; varying vec3 tc;
void vertex() {
	vec3 a = MODEL_MATRIX[3].xyz * U; float kf = INSTANCE_CUSTOM.a, k = floor(kf), f = fract(kf) * 2.0; UV = vec2((mod(k, 8.0) + 0.012 + UV.x * 0.976) / 8.0, (floor(k / 8.0) + 0.995 - UV.y * 0.98) / 2.0); tc = INSTANCE_CUSTOM.rgb * (0.7 + 0.36 * VERTEX.y);
	float g = fract(a.x * 0.137 + a.z * 0.173) * 6.2832, s = length(MODEL_MATRIX[0].xyz) * U * (1.0 - smoothstep(reach * 0.72, reach, distance(g_eye.xz, a.xz))); vec2 d = vec2(cos(g), sin(g)); d = VERTEX.z > 0.5 ? vec2(-d.y, d.x) : d;
	vec3 p = vec3(a.x + d.x * VERTEX.x * s, a.y + VERTEX.y * s * (0.25 + f), a.z + d.y * VERTEX.x * s); float w = VERTEX.y * VERTEX.y * s; p.x += w * (0.09 * sin(g_time * 1.7 + a.x * 0.021 + a.z * 0.013) + 0.045 * sin(g_time * 4.3 + a.x * 0.3)); p.z += w * 0.07 * sin(g_time * 1.31 + a.z * 0.019 + g);
	VERTEX = (VIEW_MATRIX * vec4(p / U, 1.0)).xyz; NORMAL = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz;
}
void fragment() {
	vec4 m = texture(map, UV); if (m.a < 0.42) discard; ALBEDO = m.rgb * tc; NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	EMISSION += ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX);
	FOG = mist(VERTEX);
}
