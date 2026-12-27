shader_type spatial;
render_mode cull_disabled, specular_disabled, ambient_light_disabled;
#define SHINE 0.0
#define OWN_LIGHT
#include "light.gdshaderinc"
// What comes up (Gush.cs): thick, wet, and not all of it chewed. COLOR: what it is there, and in the fourth how lumpy (0: a string of slime). UV: round it and along it, going with it as it falls
void fragment() {
	vec2 q = UV * vec2(0.0625, 0.085); float a = textureLod(g_noise, q, 1.0).r, b = textureLod(g_noise, q * 2.7 + 0.37, 0.0).r, bx = textureLod(g_noise, (q + vec2(0.006, 0.0)) * 2.7 + 0.37, 0.0).r, by = textureLod(g_noise, (q + vec2(0.0, 0.006)) * 2.7 + 0.37, 0.0).r;
	vec3 n = FRONT_FACING ? NORMAL : -NORMAL, s = normalize(cross(n, vec3(0.31, 0.9, 0.3))), u = cross(s, n); n = normalize(n - (s * (bx - b) + u * (by - b)) * 1.5 * COLOR.a); NORMAL = n;
	vec3 c = COLOR.rgb; c *= mix(1.0, 0.45 + 1.0 * a, COLOR.a); c = mix(c, vec3(0.60, 0.47, 0.20), smoothstep(0.58, 0.66, b) * 0.75 * COLOR.a); ALBEDO = c; LIT EMISSION += g_sky * 0.05 * pow(1.0 - clamp(dot(n, normalize(-VERTEX)), 0.0, 1.0), 3.0);
}
// wet all over, whatever light it is: a flash shows as hard white spots on it
void light() {
	float nl = clamp(dot(NORMAL, LIGHT), 0.0, 1.0); vec3 l = LIGHT_IS_DIRECTIONAL ? LIGHT_COLOR / PI * v_sun : eased(LIGHT_COLOR / PI * ATTENUATION); if (LIGHT_IS_DIRECTIONAL) l *= ATTENUATION; DIFFUSE_LIGHT += (nl * 0.85 + 0.15 * clamp(dot(NORMAL, LIGHT) * 0.5 + 0.5, 0.0, 1.0)) * l;
	vec3 h = normalize(VIEW + LIGHT); float nh = clamp(dot(NORMAL, h), 0.0, 1.0), a2 = 0.012, d = nh * nh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += min(a2 / (d * d), 14.0) * 0.016 * nl * l * PI;
}
