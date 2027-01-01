shader_type spatial;
render_mode specular_disabled, ambient_light_disabled, cull_disabled, shadows_disabled;
#define OWN_LIGHT
#include "light.gdshaderinc"
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform float shade = 1.275; varying float fade;
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	fade = 1.0 - smoothstep(g_far.y * 0.6, g_far.y, distance((MAIN_CAM_INV_VIEW_MATRIX[3].xyz * U).xz, (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz * U));
}
void fragment() {
	if (fade <= dither(FRAGCOORD.xy)) discard; vec4 m = texture(map, UV, -0.8); if (m.a < 0.5) discard; ALBEDO = m.rgb * vcol.rgb * shade; NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	LIT
	
}
void light() { float n = clamp(dot(NORMAL, LIGHT) * 0.74 + 0.26, 0.0, 1.0); float sk = LIGHT_IS_DIRECTIONAL ? v_sun : 1.0; DIFFUSE_LIGHT += sk * n * ATTENUATION * LIGHT_COLOR / PI; if (LIGHT_IS_DIRECTIONAL) { float th = clamp(dot(-VIEW, LIGHT), 0.0, 1.0); th *= th; DIFFUSE_LIGHT += sk * LIGHT_COLOR / PI * ATTENUATION * vec3(1.25, 1.2, 0.45) * th * th * 0.34; } }
