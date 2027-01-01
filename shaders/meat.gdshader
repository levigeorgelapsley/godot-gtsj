shader_type spatial;
render_mode cull_disabled, specular_disabled, ambient_light_disabled;
#define SHINE sh
#include "light.gdshaderinc"
// drops, lumps, and the end of what's been taken off: wet, whatever it is
uniform float wet = 0.16; uniform float lot = 0.0; /* 1: lumps, each with what it is in INSTANCE_CUSTOM.x */ varying vec3 q; varying flat float what;
void vertex() { q = VERTEX; what = lot > 0.5 ? INSTANCE_CUSTOM.x : -1.0; }
void fragment() { float n = textureLod(g_noise, q.xz * 0.21 + q.y * 0.13, 0.0).r; vec3 c = COLOR.rgb; if (what > 2.5) c = vec3(0.016, 0.0008, 0.0008); else if (what > 1.5) c = mix(vec3(0.46, 0.33, 0.21), vec3(0.09, 0.006, 0.005), smoothstep(0.45, 0.7, n)); else if (what > 0.5) c = mix(vec3(0.33, 0.16, 0.055), vec3(0.08, 0.005, 0.004), smoothstep(0.5, 0.62, n));
	// (the grain of it stands up, so it takes the light in beads and not in one sheet)
	NORMAL = FRONT_FACING ? NORMAL : -NORMAL; float h = textureLod(g_noise, q.zy * 0.9 + q.x * 0.37, 0.0).r * 0.35 + n * 0.4; vec3 a = dFdx(VERTEX), b = dFdy(VERTEX), r1 = cross(b, NORMAL), r2 = cross(NORMAL, a); float det = dot(a, r1); vec3 g = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); g *= min(1.0, 0.8 * abs(det) / max(length(g) * 0.02, 1e-9)) * 0.02; NORMAL = normalize(abs(det) * NORMAL - g); ALBEDO = c * (0.25 + 1.1 * n * n); float sh = wet * (0.6 + n); LIT }
