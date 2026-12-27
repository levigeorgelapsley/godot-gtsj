shader_type spatial;
render_mode cull_disabled, specular_disabled, ambient_light_disabled;
#define SHINE 0.0
#define OWN_LIGHT
#include "light.gdshaderinc"
// What comes up (Gush.cs): thick, wet, and not all of it chewed. COLOR: what it is there, and in the fourth 1 for the liquid and .7 for a lump of his dinner. UV: round it and along it, going with it as it falls
varying float wet;
void fragment() {
	vec2 q = UV * vec2(0.05, 0.05); float a = textureLod(g_noise, q * vec2(2.2, 0.9), 1.0).r, b = texture(g_noise, q * 6.0 + 0.37).r, bx = texture(g_noise, (q + vec2(0.0012, 0.0)) * 6.0 + 0.37).r, by = texture(g_noise, (q + vec2(0.0, 0.0012)) * 6.0 + 0.37).r, e = texture(g_noise, q * 11.0 + 0.71).r, which = textureLod(g_noise, q * 2.0 + 0.13, 2.0).r;
	vec3 n = FRONT_FACING ? NORMAL : -NORMAL, s = normalize(cross(n, vec3(0.31, 0.9, 0.3))), u = cross(s, n); n = normalize(n - (s * (bx - b) + u * (by - b)) * 1.7); NORMAL = n; float liquid = step(0.85, COLOR.a);
	// bile and stout, streaked; pale curds in it; and here and there a speck of carrot or something green
	vec3 c = COLOR.rgb; c *= mix(1.0, 0.5 + 0.9 * a, liquid); float curd = smoothstep(0.55, 0.64, b); c = mix(c, vec3(0.43, 0.35, 0.16), curd * 0.6 * liquid); c = mix(c, which > 0.47 ? vec3(0.46, 0.15, 0.025) : vec3(0.13, 0.17, 0.04), smoothstep(0.67, 0.71, e) * 0.8 * liquid);
	// thin at the edges, and the light comes through there
	float rim = pow(1.0 - clamp(dot(n, normalize(VIEW)), 0.0, 1.0), 3.0); c = mix(c, c * vec3(1.25, 1.2, 0.85) + vec3(0.03, 0.03, 0.0), rim * liquid); wet = mix(1.0, 0.45, curd); ALBEDO = c; LIT EMISSION += g_sky * 0.045 * rim;
}
// wet, whatever light it is: small hard spots of it, broken up by the lumps
void light() {
	float nl = clamp(dot(NORMAL, LIGHT), 0.0, 1.0); vec3 l = LIGHT_IS_DIRECTIONAL ? LIGHT_COLOR / PI * v_sun : eased(LIGHT_COLOR / PI * ATTENUATION); if (LIGHT_IS_DIRECTIONAL) l *= ATTENUATION; DIFFUSE_LIGHT += (nl * 0.85 + 0.15 * clamp(dot(NORMAL, LIGHT) * 0.5 + 0.5, 0.0, 1.0)) * l;
	vec3 h = normalize(VIEW + LIGHT); float nh = clamp(dot(NORMAL, h), 0.0, 1.0), a2 = 0.01, d = nh * nh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += min(a2 / (d * d), 14.0) * 0.010 * wet * nl * l * PI;
}
