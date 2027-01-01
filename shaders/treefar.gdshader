shader_type spatial;
render_mode specular_disabled, ambient_light_disabled, cull_disabled, shadows_disabled, skip_vertex_transform;
#define OWN_LIGHT
#include "light.gdshaderinc"
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform float shade = 1.275; varying float fade; uniform float cell = 0.0625; varying vec3 tc;
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	vec3 o = MODEL_MATRIX[3].xyz; vec2 d = normalize((MAIN_CAM_INV_VIEW_MATRIX[3].xyz * U).xz / U - o.xz); vec3 r = vec3(d.y, 0.0, -d.x); fade = 1.0 - smoothstep(g_far.x * 0.96, g_far.x, distance((MAIN_CAM_INV_VIEW_MATRIX[3].xyz * U).xz, o.xz * U)); vec2 q = VERTEX.xy; UV.x += INSTANCE_CUSTOM.a * cell; tc = INSTANCE_CUSTOM.rgb * mix(0.62, 1.08, smoothstep(0.25, 0.8, q.y));   // (the shade under its own leaves, which a flat one cannot throw)
	NORMAL = normalize((VIEW_MATRIX * vec4(vec3(d.x, 0.0, d.y) * 0.75 + r * q.x * 1.5 + vec3(0.0, q.y * 1.1 - 0.2, 0.0), 0.0)).xyz); VERTEX = (VIEW_MATRIX * vec4(o + r * q.x * length(MODEL_MATRIX[0].xyz) + vec3(0.0, q.y * length(MODEL_MATRIX[1].xyz), 0.0), 1.0)).xyz;
	if (fade >= 1.0) VERTEX = vec3(0.0, 0.0, 9.0);
}
void fragment() {
	if (fade > dither(FRAGCOORD.xy)) discard; vec4 m = texture(map, UV, -0.4); if (m.a < 0.5) discard; ALBEDO = moss(m.rgb * vcol.rgb * tc * shade) * 0.94;
	LIT
	
}
void light() { float n = clamp(dot(NORMAL, LIGHT) * 0.74 + 0.26, 0.0, 1.0); float sk = LIGHT_IS_DIRECTIONAL ? v_sun : 1.0; DIFFUSE_LIGHT += sk * n * ATTENUATION * LIGHT_COLOR / PI; if (LIGHT_IS_DIRECTIONAL) { float th = clamp(dot(-VIEW, LIGHT), 0.0, 1.0); th *= th; DIFFUSE_LIGHT += sk * LIGHT_COLOR / PI * ATTENUATION * vec3(1.25, 1.2, 0.45) * th * th * 0.34; } }
