shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_back;
#define OWN_LIGHT
#include "light.gdshaderinc"
// What he carries: painted corner by corner. CUSTOM0: the colour, and how shiny (0 cloth, .35 wood, .7 blued steel, 1 bright). glint: something lying about that wants to be seen
instance uniform float glint = 0.0; varying vec4 paint; varying vec3 v_r; varying float v_gloss;
void vertex() { paint = CUSTOM0; }
void fragment() {
	vec3 v = normalize(-VERTEX), r = (INV_VIEW_MATRIX * vec4(reflect(-v, NORMAL), 0.0)).xyz; float g = paint.a, nv = clamp(dot(NORMAL, v), 0.0, 1.0), metal = smoothstep(0.5, 0.9, g), fr = (0.04 + 0.96 * pow(1.0 - nv, 5.0)) * g;
	ALBEDO = paint.rgb * (1.0 - 0.45 * metal); LIT
	float dayk = 1.0 - 0.9 * g_night; vec3 sky = mix(vec3(0.07, 0.07, 0.065) * dayk, g_sky * 1.5 + 0.02, smoothstep(-0.12, 0.22, r.y + 0.05 * sin(r.x * 9.0 + r.z * 7.0))); EMISSION += sky * (fr * 0.9 + metal * (0.1 + 0.55 * paint.rgb));
	if (glint > 0.0) { float w = smoothstep(0.90, 1.0, sin(dot((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, vec3(2.2, 3.1, 1.7)) - g_time * 2.6)); EMISSION += paint.rgb * 0.35 * glint + vec3(1.0, 0.85, 0.5) * (w * 0.9 + pow(1.0 - nv, 3.0) * 0.5) * glint; }
	v_r = r; v_gloss = g;
}
void light() {
	vec3 c = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI; DIFFUSE_LIGHT += LIGHT_IS_DIRECTIONAL ? c * v_sun : eased(c);
	if (v_gloss > 0.02) { vec3 h = normalize(VIEW + LIGHT); float nh = clamp(dot(NORMAL, h), 0.0, 1.0), k = LIGHT_IS_DIRECTIONAL ? v_sun : 1.0; SPECULAR_LIGHT += min(LIGHT_COLOR, vec3(4.0)) * ATTENUATION * k * v_gloss * v_gloss * (pow(nh, 90.0) * 1.1 + pow(nh, 18.0) * 0.10); }
}
