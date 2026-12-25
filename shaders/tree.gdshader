shader_type spatial;
render_mode specular_disabled, ambient_light_disabled, cull_disabled;
#define OWN_LIGHT
#include "light.gdshaderinc"
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform float shade = 1.275; varying float fade; varying vec3 tc;
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	vec3 o = MODEL_MATRIX[3].xyz * U; fade = 1.0 - smoothstep(960.0, 1050.0, distance(g_eye.xz, MODEL_MATRIX[3].xz * U)); float w = VERTEX.y * VERTEX.y * 0.0016; tc = INSTANCE_CUSTOM.rgb;
	VERTEX.x += w * sin(g_time * 1.1 + o.x * 0.01 + VERTEX.y); VERTEX.z += w * 0.8 * sin(g_time * 0.83 + o.z * 0.013 + VERTEX.x * 2.0); float d2 = dot(VERTEX.xz, VERTEX.xz), lf = 0.014 * d2 / (0.4 + d2); VERTEX += lf * vec3(sin(g_time * 2.9 + VERTEX.y * 9.0 + o.x), sin(g_time * 3.7 + VERTEX.x * 11.0), cos(g_time * 3.1 + VERTEX.z * 9.0 + o.z));
}
void fragment() {
	if (fade <= dither(FRAGCOORD.xy)) discard; vec4 m = texture(map, UV, -0.8); if (m.a < 0.5) discard; ALBEDO = m.rgb * vcol.rgb * tc * shade; NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	LIT
	
}
void light() { float n = clamp(dot(NORMAL, LIGHT) * 0.74 + 0.26, 0.0, 1.0); float sk = LIGHT_IS_DIRECTIONAL ? v_sun : 1.0; DIFFUSE_LIGHT += sk * n * ATTENUATION * LIGHT_COLOR / PI; if (LIGHT_IS_DIRECTIONAL) { float th = clamp(dot(-VIEW, LIGHT), 0.0, 1.0); th *= th; DIFFUSE_LIGHT += sk * LIGHT_COLOR / PI * ATTENUATION * vec3(1.25, 1.2, 0.45) * th * th * 0.34; } }
