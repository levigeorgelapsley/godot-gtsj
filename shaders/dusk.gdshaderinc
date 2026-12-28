// The sky as the sun goes and comes: src/Dusk.cs. g_dusk: the way to the sun, and how red it is
global uniform vec4 g_dusk;
vec3 gloaming(vec3 c, vec3 d) {
	if (g_dusk.w <= 0.0) return c; float k = g_dusk.w, y = max(d.y, 0.0), w = dot(normalize(d.xz + 1e-4), normalize(g_dusk.xz)) * 0.5 + 0.5; w *= w;
	c *= mix(vec3(1.0), mix(vec3(0.86, 0.80, 0.96), vec3(1.15, 0.80, 0.68), w), k); vec3 low = mix(vec3(0.62, 0.30, 0.30), vec3(1.25, 0.52, 0.15), w); float a = k * exp(-y * mix(7.0, 3.2, w)) * mix(0.30, 0.92, w); c = mix(c, low, a);
	float s = max(dot(d, normalize(g_dusk.xyz)), 0.0); return c + vec3(1.0, 0.55, 0.22) * k * (pow(s, 40.0) * 0.5 + pow(s, 900.0) * 1.6 + smoothstep(0.99955, 0.99975, s) * 7.0) * smoothstep(-0.02, 0.01, d.y); }
