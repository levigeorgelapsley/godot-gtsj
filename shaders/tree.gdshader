shader_type spatial;
render_mode specular_disabled, ambient_light_disabled, cull_disabled;
#define OWN_LIGHT
#include "light.gdshaderinc"
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform float shade = 1.275; varying float fade; varying vec3 tc;
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	vec3 o = MODEL_MATRIX[3].xyz * U; fade = 1.0 - smoothstep(g_far.x * 0.96, g_far.x, distance((MAIN_CAM_INV_VIEW_MATRIX[3].xyz * U).xz, MODEL_MATRIX[3].xz * U)); float w = VERTEX.y * VERTEX.y * 0.0016; tc = INSTANCE_CUSTOM.rgb;
	if (fade <= 0.0) VERTEX = vec3(0.0); // (all of it put away in a point: nothing to draw)
	VERTEX.x += w * sin(g_time * 1.1 + o.x * 0.01 + VERTEX.y); VERTEX.z += w * 0.8 * sin(g_time * 0.83 + o.z * 0.013 + VERTEX.x * 2.0); float d2 = dot(VERTEX.xz, VERTEX.xz), lf = 0.014 * d2 / (0.4 + d2); VERTEX += lf * vec3(sin(g_time * 2.9 + VERTEX.y * 9.0 + o.x), sin(g_time * 3.7 + VERTEX.x * 11.0), cos(g_time * 3.1 + VERTEX.z * 9.0 + o.z));
}
void fragment() {
	if (fade <= dither(FRAGCOORD.xy)) discard; vec4 m = texture(map, UV, -0.8); if (m.a < 0.5) discard; vec3 c = m.rgb * vcol.rgb * tc * shade, n = FRONT_FACING ? NORMAL : -NORMAL;
	// sprays of leaves, lit and dark, where the browser game has smooth green lumps: light catches the ones that stand out, and a few at the edge are left off
	float leafy = smoothstep(1.02, 1.2, c.g / max(c.r, 1e-4)); if (leafy > 0.0) { vec3 P = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * U; float d = length(VERTEX), k = leafy * (1.0 - smoothstep(60.0, 130.0, d)), lo = max(log2(d * U * 0.0011 * 256.0 / 46.0), 0.0); vec2 q = P.xz + P.y * vec2(0.71, -0.53);
		vec4 a = textureLod(g_noise, q / 46.0, lo), b = textureLod(g_noise, vec2(P.x - P.z, P.y * 1.3) / 131.0, max(lo - 1.5, 0.0)); float s = (a.r - 0.5) * 0.9 + (b.g - 0.5) * 1.1, rim = 1.0 - abs(dot(NORMAL, normalize(-VERTEX))); if (k > 0.3 && rim > 0.62 && a.g + (0.62 - rim) * 0.9 < 0.3) discard;
		c *= 1.0 + k * clamp(s * 1.5, -0.6, 0.6); c = mix(c, c * vec3(1.18, 1.03, 0.75), k * clamp(s * 2.0, 0.0, 1.0)); n = normalize(n + (VIEW_MATRIX * vec4(vec3(a.b, a.r, a.g) - 0.5, 0.0)).xyz * 1.5 * k); c = moss(c) * mix(1.0, 0.92, leafy); }
	ALBEDO = c; NORMAL = n;
	LIT
	
}
void light() { float n = clamp(dot(NORMAL, LIGHT) * 0.74 + 0.26, 0.0, 1.0); float sk = LIGHT_IS_DIRECTIONAL ? v_sun : 1.0; DIFFUSE_LIGHT += sk * n * ATTENUATION * LIGHT_COLOR / PI; if (LIGHT_IS_DIRECTIONAL) { float th = clamp(dot(-VIEW, LIGHT), 0.0, 1.0); th *= th; DIFFUSE_LIGHT += sk * LIGHT_COLOR / PI * ATTENUATION * vec3(1.25, 1.2, 0.45) * th * th * 0.34; } }
