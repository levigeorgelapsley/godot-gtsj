shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, ambient_light_disabled, shadows_disabled, skip_vertex_transform;
// panes, tumblers and jars: nearly nothing head on, and a shine at the edges
global uniform vec3 g_sky; varying vec4 v_col;
void vertex() { v_col = CUSTOM0; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() { vec3 n = FRONT_FACING ? NORMAL : -NORMAL; float f = pow(1.0 - clamp(dot(n, normalize(-VERTEX)), 0.0, 1.0), 2.5); NORMAL = n; ALBEDO = v_col.rgb; EMISSION = g_sky * (0.25 + 0.9 * f) * v_col.rgb; ALPHA = clamp(v_col.a + 0.22 * f, 0.0, 0.9); }
void light() { vec3 h = normalize(VIEW + LIGHT); vec3 s = LIGHT_COLOR / PI * ATTENUATION; SPECULAR_LIGHT += s * pow(clamp(dot(NORMAL, h), 0.0, 1.0), 90.0) * 0.9; DIFFUSE_LIGHT += s * 0.12; }
