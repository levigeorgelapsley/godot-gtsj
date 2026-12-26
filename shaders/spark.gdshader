shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Whatever shines by itself. INSTANCE_CUSTOM.x: 0 a round glow, 1 a flying spark, 2 the star at the end of a barrel, 3 the streak of a round
varying vec4 col; varying flat vec2 info;
void vertex() { col = COLOR; info = INSTANCE_CUSTOM.xy; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p), a; if (info.x < 0.5) a = pow(max(0.0, 1.0 - r), 2.0) * 1.6; else if (info.x < 1.5) a = max(0.0, 1.0 - abs(p.y)) * smoothstep(-1.0, 0.7, p.x) * smoothstep(1.0, 0.8, p.x);
	else if (info.x < 2.5) { float w = atan(p.y, p.x), s = 0.5 + 0.5 * cos(w * 5.0) , t = 0.5 + 0.5 * cos(w * 9.0 + 1.3); a = max(0.0, 1.0 - r / (0.32 + 0.55 * s * s * s + 0.2 * t * t)) * 2.2; } else a = (1.0 - abs(p.y)) * (0.25 + 0.75 * smoothstep(-1.0, 1.0, p.x)) * smoothstep(1.0, 0.985, p.x);
	ALBEDO = col.rgb * a * col.a;
}
