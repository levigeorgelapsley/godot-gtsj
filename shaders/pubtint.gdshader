shader_type spatial;
render_mode blend_mul, unshaded, depth_draw_never, cull_back, shadows_disabled, skip_vertex_transform;
// the colour of a bottle over all that's seen through it: both walls of it, and further to come through them at the sides. CUSTOM0 as in pubglass.gdshader
varying vec4 v_col;
void vertex() { v_col = CUSTOM0; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); if (COLOR.g > 0.2 && COLOR.g < 0.8) VERTEX = vec3(0.0, 0.0, 1e5); }
void fragment() { ALBEDO = pow(v_col.rgb, vec3(v_col.a * 2.0 / max(dot(normalize(NORMAL), normalize(-VERTEX)), 0.16))); }
