shader_type spatial;
render_mode specular_disabled, ambient_light_disabled;
#include "light.gdshaderinc"
// empty cases, broken glass and bits of car
varying vec4 col;
void vertex() { col = COLOR; }
void fragment() { ALBEDO = col.rgb; LIT EMISSION += g_sky * 0.25 * col.a; }
