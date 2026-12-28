shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, skip_vertex_transform, cull_back;
#define SHINE sh
#include "light.gdshaderinc"
uniform float grain = 1.0;
uniform vec4 col = vec4(1.0); uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform bool vc = false; uniform bool has_map = false; uniform float lift = 0.0; uniform vec3 glow = vec3(0.0); uniform float clip = 0.0; uniform bool lone = false; uniform vec4 part = vec4(0.0, 0.0, 1.0, 1.0);
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	VERTEX = lifted((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, lift); NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
}
void fragment() {
	vec4 c = col; if (vc) c.rgb *= vcol.rgb; if (has_map) { vec4 m = texture(map, part.xy + UV * part.zw); c *= m; if (clip > 0.0 && m.a < clip) discard; } if (!FRONT_FACING) NORMAL = NORMAL;
	float sh = 0.0; if (!has_map && !lone && grain > 0.0 && glow.r + glow.g + glow.b == 0.0) { vec3 n = NORMAL; worn(c.rgb, n, VERTEX, INV_VIEW_MATRIX, grain); NORMAL = n; sh = 0.6 * grain; }
	ALBEDO = c.rgb; EMISSION = glow * c.rgb;
	if (lone) { EMISSION = c.rgb; ALBEDO = vec3(0.0); }
	
	LIT
	
}
