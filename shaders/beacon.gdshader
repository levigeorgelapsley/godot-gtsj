shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled;
#define SHINE 0.6
#include "light.gdshaderinc"
// the blue lights on a Garda car
instance uniform float on = 0.0;
void fragment() { ALBEDO = vec3(0.004, 0.03, 0.3); LIT EMISSION += vec3(0.05, 0.22, 1.0) * on * 5.0 + vec3(0.5, 0.7, 1.0) * on * 1.6 * pow(clamp(dot(NORMAL, normalize(-VERTEX)), 0.0, 1.0), 2.0); }
