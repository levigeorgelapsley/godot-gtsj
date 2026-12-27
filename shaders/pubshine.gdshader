shader_type spatial;
render_mode blend_add, depth_draw_never, cull_disabled, ambient_light_disabled, shadows_disabled, skip_vertex_transform;
// the light on a glass, both walls and the rim of it, over what pubglass.gdshader shows through it
global uniform vec3 g_sky; varying vec4 v_col;
void vertex() { v_col = CUSTOM0; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() { vec3 n = normalize(NORMAL), v = normalize(-VERTEX); if (dot(n, v) < 0.0) n = -n; float nv = clamp(dot(n, v), 0.0, 1.0), up = (INV_VIEW_MATRIX * vec4(reflect(-v, n), 0.0)).y; ALBEDO = vec3(0.0); NORMAL = n; SPECULAR = 0.0; EMISSION = g_sky * (0.012 + 0.75 * pow(1.0 - nv, 3.5)) * (0.4 + 0.8 * smoothstep(-0.2, 0.9, up)); ALPHA = 1.0; }
void light() { vec3 h = normalize(VIEW + LIGHT); float c = clamp(dot(NORMAL, h), 0.0, 1.0); SPECULAR_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (pow(c, 420.0) * 2.0 + pow(c, 60.0) * 0.08); }
