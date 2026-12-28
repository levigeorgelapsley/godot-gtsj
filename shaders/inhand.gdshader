shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_back, shadows_disabled;
#define OWN_LIGHT
#include "light.gdshaderinc"
// What he sees in his own hands (src/InHand.cs): gun.gdshader, but drawn as if it was right at his eye, so that no wall comes before it, and in the sun or out of it all together. CUSTOM0 as there; a hand has the dark between its fingers in its colour already
uniform float lit = 1.0;
varying vec4 paint; varying vec3 v_r; varying float v_gloss;
void vertex() { paint = CUSTOM0; Z_CLIP_SCALE = 0.08; }
void fragment() {
	vec3 v = normalize(-VERTEX), r = (INV_VIEW_MATRIX * vec4(reflect(-v, NORMAL), 0.0)).xyz; float g = paint.a, nv = clamp(dot(NORMAL, v), 0.0, 1.0), metal = smoothstep(0.5, 0.9, g), fr = (0.04 + 0.96 * pow(1.0 - nv, 5.0)) * g;
	ALBEDO = paint.rgb * (1.0 - 0.45 * metal); LIT
	float dayk = 1.0 - 0.9 * g_night; vec3 sky = mix(vec3(0.07, 0.07, 0.065) * dayk, g_sky * 1.5 + 0.02, smoothstep(-0.12, 0.22, r.y + 0.05 * sin(r.x * 9.0 + r.z * 7.0))); EMISSION += sky * (fr * 0.9 + metal * (0.1 + 0.55 * paint.rgb));
	v_r = r; v_gloss = g;
}
void light() {
	vec3 c = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * (LIGHT_IS_DIRECTIONAL ? lit : ATTENUATION) * LIGHT_COLOR / PI; DIFFUSE_LIGHT += LIGHT_IS_DIRECTIONAL ? c * v_sun : eased(c);
	if (v_gloss > 0.02) { vec3 h = normalize(VIEW + LIGHT); float nh = clamp(dot(NORMAL, h), 0.0, 1.0), k = LIGHT_IS_DIRECTIONAL ? v_sun : 1.0; SPECULAR_LIGHT += min(LIGHT_COLOR, vec3(4.0)) * (LIGHT_IS_DIRECTIONAL ? lit : ATTENUATION) * k * v_gloss * v_gloss * (pow(nh, 90.0) * 1.1 + pow(nh, 18.0) * 0.10); }
}
