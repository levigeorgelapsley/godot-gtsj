shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, shadows_disabled;
#include "light.gdshaderinc"
// What's left by a round or a fire. INSTANCE_CUSTOM: 0 a hole in a wall, 1 in the ground, 2 in a car, 3 scorching; which one
varying flat vec3 info;
void vertex() { info = INSTANCE_CUSTOM.xyz; VERTEX = (inverse(MODELVIEW_MATRIX) * vec4((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * 0.9985, 1.0)).xyz; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float n = textureLod(g_noise, UV * (info.x > 2.5 ? 0.24 : 0.09) + info.y * vec2(3.1, 5.7), 0.0).r - 0.5, r = length(p) + n * (info.x > 2.5 ? 0.9 : 0.55); vec3 c; float a;
	if (info.x < 0.5) { a = smoothstep(0.85, 0.55, r); c = mix(vec3(0.012), vec3(0.42, 0.40, 0.36), smoothstep(0.24, 0.42, r)); a *= mix(1.0, 0.75, smoothstep(0.3, 0.8, r)); }
	else if (info.x < 1.5) { a = smoothstep(0.95, 0.35, r) * 0.85; c = mix(vec3(0.016, 0.011, 0.007), vec3(0.09, 0.065, 0.04), smoothstep(0.2, 0.6, r)); }
	else if (info.x < 2.5) { a = smoothstep(0.75, 0.6, r); c = mix(vec3(0.004), vec3(0.45, 0.46, 0.48), smoothstep(0.30, 0.44, r)); }
	else { a = smoothstep(1.0, 0.2, r) * 0.92; c = vec3(0.007, 0.006, 0.005); }
	if (a < 0.01) discard; ALBEDO = c; ALPHA = a; if (!FRONT_FACING) NORMAL = -NORMAL; LIT
}
