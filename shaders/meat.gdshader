shader_type spatial;
render_mode cull_disabled, specular_disabled, ambient_light_disabled;
#define SHINE sh
#include "light.gdshaderinc"
// drops, lumps, and the end of what's been taken off: wet, whatever it is
uniform float wet = 0.12; varying vec3 q;
void vertex() { q = VERTEX; }
void fragment() { float n = textureLod(g_noise, q.xz * 0.21 + q.y * 0.13, 0.0).r; ALBEDO = COLOR.rgb * (0.25 + 1.1 * n * n); NORMAL = FRONT_FACING ? NORMAL : -NORMAL; float sh = wet; LIT }
