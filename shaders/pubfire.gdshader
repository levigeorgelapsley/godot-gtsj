shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
// The flames in the grate of The Wee Cannon: filmed in Blender (tools/pub-fire.py), 64 pictures of them, 24 a second, one running over into the next. The card turns about the line up its middle to whoever's looking
uniform sampler2D film : source_color, filter_linear_mipmap, repeat_disable; global uniform float g_time; uniform float wide = 1.0;
void vertex() {
	vec3 side = vec3(NORMAL.z, 0.0, -NORMAL.x), mid = VERTEX - side * (UV.x - 0.5) * wide; vec3 eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz - mid; vec2 d = normalize(normalize(eye.xz) + NORMAL.xz * 0.6);
	VERTEX = (MODELVIEW_MATRIX * vec4(mid + vec3(d.y, 0.0, -d.x) * (UV.x - 0.5) * wide, 1.0)).xyz; NORMAL = vec3(0.0, 0.0, 1.0);
}
// (above and beside them there's only the dark: that much of each picture is left out)
vec3 at(vec2 uv, float f) { f = mod(f, 64.0); uv = vec2(mix(0.05, 0.95, uv.x), mix(0.52, 0.965, uv.y)); return textureLod(film, (vec2(mod(f, 8.0), floor(f / 8.0)) + clamp(uv, vec2(0.006), vec2(0.994))) / 8.0, 0.0).rgb; }
void fragment() { float t = g_time * 24.0, f = floor(t); vec3 c = mix(at(UV, f), at(UV, f + 1.0), t - f); ALBEDO = c * 1.7 * smoothstep(0.0, 0.05, UV.y) * smoothstep(0.0, 0.16, 1.0 - UV.y); }
