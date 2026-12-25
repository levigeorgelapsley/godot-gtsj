shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, skip_vertex_transform, cull_disabled;
#include "light.gdshaderinc"
uniform sampler2D photo : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D lo : source_color, filter_linear_mipmap, repeat_enable; uniform vec3 tint; uniform float tile = 34.0; uniform float vary = 0.5; uniform float lift = 0.0; uniform bool vc = false;
varying vec4 vcol;
void vertex() {
	vcol = CUSTOM0;
	VERTEX = lifted((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, lift); NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
}
void fragment() {
	vec2 w = UV * 320.0; vec3 c = texture(photo, w / tile).rgb * tint * mix(1.0, texture(lo, w.yx / (tile * 9.7)).g * 2.6, vary);
	if (vc) { c *= 0.72 + 0.75 * vcol.g; c = mix(c, vcol.rgb * (dot(c, vec3(0.2126, 0.7152, 0.0722)) * 1.5 / max(vcol.g, 0.05)), 0.75 * smoothstep(0.95, 1.2, vcol.r / max(vcol.g, 0.01))); }
	ALBEDO = c;
	EMISSION += ALBEDO * from_sky(NORMAL, INV_VIEW_MATRIX);
	FOG = mist(VERTEX);
}
