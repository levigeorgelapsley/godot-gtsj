shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, skip_vertex_transform, cull_disabled;
#define SHINE sh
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
	float green = smoothstep(1.05, 1.25, c.g / max(c.r, 1e-4)), d = length(VERTEX), k = 1.0 - smoothstep(6.0, 26.0, d); if (k > 0.0) c *= mix(vec3(1.0), clamp(textureGrad(photo, w.yx / (tile * 0.31), dFdx(w.yx) / (tile * 0.31), dFdy(w.yx) / (tile * 0.31)).rgb / max(textureLod(photo, vec2(0.5), 9.0).rgb, vec3(0.02)), 0.3, 2.2), 0.55 * k);
	c = moss(c); vec3 n = NORMAL; worn(c, n, VERTEX, INV_VIEW_MATRIX, 0.7); NORMAL = n; float sh = 0.9 * (1.0 - green);
	ALBEDO = c;
	LIT
	
}
