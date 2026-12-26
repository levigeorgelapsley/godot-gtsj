shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// the post of light over somebody with a job for him, the ring at its foot, and the arrows over a car or a head. UV.y is 0 at the top
global uniform float g_night; global uniform float g_time;
instance uniform vec4 tint = vec4(1.0, 0.74, 0.1, 1.0); // (a: 1 a post or a ring, 2 an arrow)
varying float up;
void vertex() { up = 1.0 - UV.y; }
void fragment() {
	float n = clamp(g_night, 0.0, 1.0); vec3 c = tint.rgb * mix(1.15, 0.85, n); float a;
	if (tint.a > 1.5) { a = 0.92; c *= 0.72 + 0.4 * abs(NORMAL.y) + 0.15 * NORMAL.x; }
	else { float r = 0.5 + 0.5 * sin((up * 9.0 - g_time * 2.4)); a = pow(1.0 - up, 1.25) * mix(0.85 + 0.25 * r, 0.6 + 0.25 * r, n); c += vec3(0.25) * (1.0 - up); }
	ALBEDO = c; ALPHA = clamp(a, 0.0, 1.0);
}
