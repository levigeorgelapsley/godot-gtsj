shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_back, ambient_light_disabled, shadows_disabled, skip_vertex_transform;
// What's in a bottle or a glass (src/RoomBar.cs), drawn after pubglass.gdshader: a rod of it bends what's behind right over, and takes the colour out of it the further there is to come. CUSTOM0: what comes through a cm, and how many cm out from the middle it goes
global uniform vec3 g_sky; uniform sampler2D seen : hint_screen_texture, filter_linear, repeat_disable; uniform sampler2D deep : hint_depth_texture, filter_nearest, repeat_disable; varying vec4 v_col;
void vertex() { v_col = CUSTOM0; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
	const float M = 0.02;   // a cm of theirs in the engine's metres
	vec3 n = normalize(NORMAL), i = normalize(VERTEX), r = refract(i, n, 1.0 / 1.35); float nv = clamp(dot(-i, n), 0.0, 1.0), top = step(0.7, (INV_VIEW_MATRIX * vec4(n, 0.0)).y), cm = mix(2.0 * dot(r, -n), 1.3, top) * v_col.a;
	vec3 o = normalize(r * 2.0 - i), p = VERTEX + r * cm * M + mix(o, r, top) * 0.16; vec4 s = PROJECTION_MATRIX * vec4(p, 1.0); vec2 q = clamp(s.xy / s.w * 0.5 + 0.5, vec2(0.002), vec2(0.998)); q.y = 1.0 - q.y;
	float z = textureLod(deep, q, 0.0).r; vec4 w = INV_PROJECTION_MATRIX * vec4(q * 2.0 - 1.0, z, 1.0); if (w.z / w.w > VERTEX.z + 0.01) q = SCREEN_UV;   // (that's its own label, or something in front)
	vec3 back = textureLod(seen, q, 0.0).rgb; EMISSION = back * pow(v_col.rgb, vec3(cm)) * (0.55 + 0.45 * smoothstep(0.0, 0.45, nv)) + g_sky * 0.16 * pow(v_col.rgb, vec3(min(cm, 5.0))); ALBEDO = vec3(0.0); NORMAL = n; SPECULAR = 0.0; ALPHA = 1.0;
}
void light() { }
