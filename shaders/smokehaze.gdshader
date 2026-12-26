shader_type spatial;
render_mode unshaded, blend_mul, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// The same smoke again. The picture itself is left as it is (times one); what goes in its spare fourth part is how much is seen through the smoke, so look.glsl, which puts on the haze of what's far off last of all, puts none of it over smoke that's near
global uniform sampler2D g_noise : filter_linear_mipmap, repeat_enable; varying flat vec3 info;
void vertex() { info = vec3(INSTANCE_CUSTOM.xy, COLOR.a); }
void fragment() { float r = length(UV * 2.0 - 1.0), n = textureLod(g_noise, UV * 0.17 + info.x * vec2(3.7, 7.1), 1.0).r * 0.65 + textureLod(g_noise, UV * 0.46 + info.x * vec2(1.3, 2.9), 0.0).r * 0.35; ALBEDO = vec3(1.0); ALPHA = 1.0 - smoothstep(1.0, 0.38, r + (n - 0.5) * 0.8) * info.z; }
