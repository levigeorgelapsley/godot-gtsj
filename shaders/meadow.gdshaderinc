// The light and dark of a field, as fields.gdshader lays it on the ground, for what grows out of it: with the same patches on both there is no telling where the blades stop. Asked once a corner, so not dear
uniform sampler2D uFNz : filter_linear_mipmap, repeat_enable;
// ty: what sort of field (0 pasture, 1 mown, 8 meadow, 9 lawn, and so on)
vec3 meadow(vec2 p, float ty) {
	vec4 n1 = textureLod(uFNz, p / 5200.0, 0.0), n2 = textureLod(uFNz, p.yx / 760.0 + 0.37, 0.0), n3 = textureLod(uFNz, p / 233.0, 1.0), n4 = textureLod(uFNz, p.yx / 1710.0 + 0.61, 0.0); float g = (0.8 + 0.4 * (n1.r * 0.6 + n2.r * 0.4)) * (0.9 + 0.55 * (n3.g - 0.5) + 0.5 * (n4.b - 0.5)); vec3 c = vec3(g) * mix(vec3(1.0), vec3(1.16, 0.98, 0.82), smoothstep(0.5, 0.72, n4.r) * 0.7);
	if (ty < 0.5) { c *= mix(vec3(1.0), vec3(0.72, 0.86, 0.62), smoothstep(0.56, 0.7, n2.g * 0.6 + n1.b * 0.4) * 0.6); c *= mix(vec3(1.0), vec3(1.35, 1.12, 0.95), smoothstep(0.58, 0.8, n1.g) * 0.55); } return c; }
