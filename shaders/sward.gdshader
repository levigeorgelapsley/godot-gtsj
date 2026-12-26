shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_disabled, shadows_disabled, skip_vertex_transform;
#include "light.gdshaderinc"
#include "meadow.gdshaderinc"
// Short grass, blade by blade: no picture, so nothing to cut out. A tuft is two dozen blades, or a few broad ones for far off (src/Grass.cs). VERTEX.y: how far up the blade; UV: which way it leans; INSTANCE_CUSTOM.a: how tall, and 16 for each sort of field
// from: where the ring inside this one gives out (0: there is none); reach: where this one does. Tufts come and go one at a time over a long stretch, so there is no edge to be seen
uniform float reach = 384.0; uniform float from = 0.0; varying vec3 tc;
void vertex() {
	vec3 a = MODEL_MATRIX[3].xyz * U; float D = distance(g_eye.xz, a.xz), d = D / reach, s = length(MODEL_MATRIX[0].xyz) * U, u = clamp(length(MODEL_MATRIX[1].xyz) * U / s, 0.0, 1.0), far = 0.3 + 0.7 * u, ty = floor(INSTANCE_CUSTOM.a / 16.0), tall = (INSTANCE_CUSTOM.a - ty * 16.0) * (1.0 - smoothstep(far * 0.75, far, d)); if (from > 0.0) { float at = from * (0.25 + 0.6 * u); tall *= smoothstep(at, at + from * 0.15, D); }
	if (tall <= 0.0) { VERTEX = vec3(0.0, 0.0, 9.0); } else {
		float g = fract(a.x * 0.137 + a.z * 0.173) * 6.2832; mat2 r = mat2(vec2(cos(g), sin(g)), vec2(-sin(g), cos(g)));
		// (never thinner than a dot or so on the screen, or it would twinkle)
		vec2 mid = CUSTOM0.xy, side = VERTEX.xz - mid; float wide = max(1.0, D * 0.00062 / max(CUSTOM0.z, 0.01)); float y = VERTEX.y, w = y * y; vec2 at = r * ((mid + side * wide) * s + UV * w * tall * 0.55); at += w * tall * vec2(0.13 * sin(g_time * 1.7 + a.x * 0.021 + a.z * 0.013) + 0.06 * sin(g_time * 4.3 + a.x * 0.3 + UV.x * 5.0), 0.1 * sin(g_time * 1.31 + a.z * 0.019 + g));
		vec3 p = vec3(a.x + at.x, a.y + y * tall * (0.75 + 0.5 * fract(UV.x * 9.0)), a.z + at.y); float k = smoothstep(150.0, 900.0, D); tc = INSTANCE_CUSTOM.rgb * mix(0.34 + 0.95 * y, 0.72 + 0.32 * y, k) * (0.85 + 0.3 * fract(UV.y * 7.0)) * mix(vec3(1.0), vec3(1.22, 1.05, 0.8), y * fract(UV.x * 3.0) * (1.0 - 0.6 * k)) * meadow(a.xz, ty);
		VERTEX = (VIEW_MATRIX * vec4(p / U, 1.0)).xyz; NORMAL = normalize((VIEW_MATRIX * vec4(vec3(UV.x * 0.35, 1.0, UV.y * 0.35), 0.0)).xyz); }
}
void fragment() { ALBEDO = moss(tc); NORMAL = normalize(FRONT_FACING ? NORMAL : -NORMAL); if ((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y < 0.0) NORMAL = -NORMAL; LIT }
