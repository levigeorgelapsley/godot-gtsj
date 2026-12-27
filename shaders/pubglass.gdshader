shader_type spatial;
render_mode blend_mix, unshaded, depth_draw_never, cull_back, shadows_disabled, skip_vertex_transform;
// Bottles and glasses (src/RoomBar.cs), in turn: this bends what's behind them, pubdrink.gdshader is what's in them, pubtint.gdshader their colour and pubshine.gdshader the light on them. CUSTOM0: what comes through a cm of the glass, and how many cm thick it is there. COLOR.g about a half: the inside of a glass, which only the last draws
uniform sampler2D seen : hint_screen_texture, filter_linear, repeat_disable; varying float v_cm;
void vertex() { v_cm = CUSTOM0.a; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); if (COLOR.g > 0.2 && COLOR.g < 0.8) VERTEX = vec3(0.0, 0.0, 1e5); }
void fragment() {
	vec3 n = normalize(NORMAL); float nv = clamp(dot(n, normalize(-VERTEX)), 0.0, 1.0), bend = 0.0016 + 0.010 * pow(1.0 - nv, 2.0) + 0.012 * smoothstep(0.5, 1.4, v_cm);
	vec2 q = SCREEN_UV + vec2(-n.x * VIEWPORT_SIZE.y / VIEWPORT_SIZE.x, n.y) * bend * abs(PROJECTION_MATRIX[1][1]) / max(-VERTEX.z, 0.05); ALBEDO = textureLod(seen, clamp(q, vec2(0.001), vec2(0.999)), 0.0).rgb; ALPHA = 1.0;
}
