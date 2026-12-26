// The light of the browser game, shared by every material: sky from above and ground from below, by which way a thing faces; the parish's own light (game/atmos.js there: the dark
// at the foot of walls and hedges, the lamps, light out of windows, the shade of clouds); and how a layer lies on the one under it. The haze and the grade come last: src/Look.cs.
// Everything in the world is in the browser game's units (7.5 to a metre) under one node scaled by 1 / 7.5, so its numbers can be copied over as they are.
global uniform vec3 g_sky; global uniform vec3 g_ground; global uniform vec4 g_fog; global uniform float g_night; global uniform float g_time; global uniform vec3 g_sun; global uniform vec3 g_eye;
// pictures from above. g_map: R lamps, G windows, B shop fronts, A how built-up; g_top: how high things stand, and bridges; g_land: how high the ground is
global uniform sampler2D g_map : filter_linear, repeat_enable; global uniform sampler2D g_top : filter_linear, repeat_enable; global uniform sampler2D g_land : filter_linear, repeat_disable; global uniform sampler2D g_noise : filter_linear_mipmap, repeat_enable;
global uniform vec4 g_land_box; global uniform vec4 g_k; global uniform vec4 g_cloud; global uniform vec4 g_win;
const float U = 7.5;
varying float v_sun;
vec3 from_sky(vec3 nv, mat4 iv) { float y = (iv * vec4(nv, 0.0)).y; return mix(g_ground, g_sky, y * 0.5 + 0.5); }
float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
// all the light but the sun's. w: how much of the sun gets here
vec4 light_at(vec3 nv, vec3 v, mat4 iv) {
	vec3 P = (iv * vec4(v, 1.0)).xyz * U, N = (iv * vec4(nv, 0.0)).xyz; vec2 far = abs(P.xz - g_land_box.zw); float near = 1.0 - smoothstep(3100.0, 3800.0, max(far.x, far.y)), h0 = P.y - textureLod(g_land, (P.xz - g_land_box.xy) * g_k.w, 0.0).r;
	vec4 m = textureLod(g_map, (P.xz + N.xz * 24.0) * 9.765625e-5, 0.0) * near; float up = max(N.y, 0.0), wl = 1.0 - up, h = max(h0, 0.0);
	float ao = min((m.a * 0.8 * exp(-h / 38.0) + wl * 0.34 * exp(-h / 8.0) + max(-N.y, 0.0) * 0.34) * g_k.x, 0.78), sh = 1.0 - ao * 0.4;
	if (g_k.z > 0.0) { vec2 c = (P.xz + g_cloud.xy) / 7200.0; sh *= 1.0 - g_k.z * smoothstep(g_cloud.z, g_cloud.w, textureLod(g_noise, c, 0.0).r * 0.75 + textureLod(g_noise, c * 3.7, 0.0).r * 0.25); }
	vec3 l = mix(g_ground, g_sky, N.y * 0.5 + 0.5) * pow(vec3(1.0 - ao), vec3(1.0, 1.05, 1.12));
	if (g_night > 0.0) { float dk = textureLod(g_top, P.xz * 9.765625e-5, 0.0).g * near * 306.0, lh = dk > 0.0 ? mix(h0, abs(h0 - dk), smoothstep(-26.0, -4.0, h0 - dk)) : h0, u = 0.36 + 0.64 * up, lr = (m.r * m.r * 2.9 + m.r * 0.45) * g_k.y * u * (1.0 - smoothstep(34.0, 104.0, lh)); lr /= 1.0 + 1.1 * wl * lr;
		l += mix(vec3(1.0, 0.53, 0.19), vec3(0.95, 0.57, 0.27), wl) * lr + vec3(1.0, 0.6, 0.27) * m.g * g_win.z * u * (1.0 - smoothstep(6.0, 64.0, lh)) + vec3(1.0, 0.74, 0.45) * m.b * g_win.w * u * (1.0 - smoothstep(14.0, 84.0, lh)); }
	return vec4(l, sh); }
#define LIT { vec4 q_ = light_at(NORMAL, VERTEX, INV_VIEW_MATRIX); v_sun = q_.w; EMISSION += ALBEDO * q_.rgb; }
#ifndef OWN_LIGHT
// headlights: full on the road at their flat angle, but never burning out what is right in front of them
vec3 eased(vec3 c) { return c / (1.0 + max(c.r, max(c.g, c.b)) * 0.7); }
void light() { vec3 c = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI; DIFFUSE_LIGHT += LIGHT_IS_DIRECTIONAL ? c * v_sun : eased(c); }
#endif
// nearer the eye without moving on the screen
vec3 lifted(vec3 v, float k) { return v * (1.0 - k); }
