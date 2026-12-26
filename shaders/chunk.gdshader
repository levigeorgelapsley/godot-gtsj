shader_type spatial;
render_mode specular_disabled, ambient_light_disabled;
#include "light.gdshaderinc"
// empty cases, broken glass and bits of car
varying vec4 col;
void vertex() { col = COLOR; }
void fragment() { ALBEDO = col.rgb; LIT EMISSION += g_sky * col.a * (0.05 + 0.55 * col.rgb); }
