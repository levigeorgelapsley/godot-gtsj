shader_type spatial;
render_mode skip_vertex_transform, blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, shadows_disabled;
#include "light.gdshaderinc"
// What the boat or the jet ski leaves on the water (src/Ski.cs). The trail: UV how far off the middle of it and how far along, UV2 how old in seconds and how hard he was going; or, skirt on, the froth round the hull itself: UV where, from the middle of the hull
uniform bool skirt = false; uniform float going = 0.0; uniform float lift = 0.0; uniform vec4 hull = vec4(5.8, 1.0, 18.0, -19.0); uniform float big = 1.0; uniform bool open = false; uniform float brim = 1.0;   // hull: half its width at the water, where it starts to narrow, its nose and its stern; big: beside a jet ski; open: you can see down into it
 varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz * U; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * (1.0 - lift); NORMAL = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz; }
float lace(vec2 p, float T) { float a = textureLod(g_noise, p / 41.0 + T * 0.006, 0.0).b, b = textureLod(g_noise, p.yx / 17.0 - T * 0.011, 0.0).b, c = textureLod(g_noise, p / 7.3, 0.0).b; return a * 0.42 + b * 0.36 + c * 0.22; }
void fragment() {
	float f = 0.0, solid = 0.0, n = lace(wp.xz, g_time);
	if (skirt) { float x = UV.x, w = hull.x * sqrt(max(0.0, 1.0 - pow(max(x - hull.y, 0.0) / (hull.z - hull.y), 2.0))), d = max(abs(UV.y) - w, max(x - hull.z + 1.0, hull.w - x)), front = 1.0 - going * smoothstep(3.0 - 6.0 * going, 9.0 - 6.0 * going, x / big); d += sin(g_time * 1.7 + x * 0.35) * 0.4;
		f = smoothstep(2.0 + 5.0 * going, 0.0, d) * front * (0.42 + 0.55 * going); solid = smoothstep(0.5 + 2.6 * going, -0.4, d) * front * going; if (open) { float k = smoothstep(-2.5 * brim, -1.0 * brim, d); f *= k; solid *= k; } }
	else { float age = UV2.x, k = UV2.y, off = abs(UV.x), half_ = 5.0 * big + 30.0 * age, churn = 4.2 * big + 5.5 * age, e = exp(-age * 0.75), arm = 1.4 + 2.6 * age;
		f = k * max(exp(-pow(off / churn, 2.0)) * (0.35 + 0.75 * e), smoothstep(arm * 1.7, 0.0, abs(off - half_ * 0.86)) * 0.85 * exp(-age * 0.95)) * (1.0 - smoothstep(3.2, 4.4, age)); solid = k * exp(-pow(off / (churn * 0.62), 2.0)) * exp(-age * 2.0); }
	float a = max(smoothstep(0.0, 0.13, n - (0.67 - 0.34 * f)) * min(1.0, f * 2.2), solid * (0.12 + 1.05 * n)); a = clamp(a, 0.0, 0.93); if (a < 0.004) discard;
	ALBEDO = mix(vec3(0.50, 0.56, 0.54), vec3(0.86, 0.88, 0.87), smoothstep(0.1, 0.8, a)) * (0.82 + 0.3 * n); ALPHA = a; NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); LIT
}
