shader_type canvas_item;
// the paper the map is printed on: tinted by how high the ground is, shaded as if lit from the north-west, contour lines in brown and a blue square to every kilometre, as on a walker's map
uniform sampler2D high : filter_linear, repeat_disable;
uniform vec2 size = vec2(135760.0, 166400.0);
uniform float upp = 4.0;
uniform float step_m = 10.0;
uniform float folds = 0.0;
uniform vec3 disc = vec3(0.0);
varying vec2 where;
void vertex() { where = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy; }
float H(vec2 u) { return texture(high, u).r / 7.5; }
float line(float v, float w, float px) { return 1.0 - smoothstep(px * 0.5 - 0.5, px * 0.5 + 0.5, abs(fract(v - 0.5) - 0.5) / max(w, 1e-6)); }
void fragment() {
	vec2 e = vec2(max(80.0, upp * 1.5)) / size; float h = H(UV), l = H(UV - vec2(e.x, 0.0)), r = H(UV + vec2(e.x, 0.0)), u = H(UV - vec2(0.0, e.y)), d = H(UV + vec2(0.0, e.y));
	vec3 c = mix(vec3(0.835, 0.878, 0.690), vec3(0.925, 0.890, 0.735), smoothstep(8.0, 70.0, h)); c = mix(c, vec3(0.880, 0.760, 0.580), smoothstep(80.0, 260.0, h));
	vec2 s = vec2(r - l, d - u) * 7.5 / (2.0 * e * size); c *= 1.0 + clamp(dot(s, vec2(0.75, 0.65)) * 1.1, -0.26, 0.10);
	float f = h / step_m, w = fwidth(f); c = mix(c, vec3(0.70, 0.48, 0.28), line(f, w, 1.0) * 0.42 * (1.0 - smoothstep(0.12, 0.4, w)));
	f = h / (step_m * 5.0); w = fwidth(f); c = mix(c, vec3(0.62, 0.38, 0.20), line(f, w, 1.6) * 0.55 * (1.0 - smoothstep(0.15, 0.5, w)));
	vec2 g = UV * size / 7500.0, gw = fwidth(g) + 1e-6; c = mix(c, vec3(0.30, 0.55, 0.72), max(line(g.x, gw.x, 1.0), line(g.y, gw.y, 1.0)) * 0.35);
	if (folds > 0.0) { vec2 o = fract(UV * vec2(4.0, 3.0) + 0.5) - 0.5; vec2 p = fwidth(UV * vec2(4.0, 3.0)) * 26.0; c *= 1.0 - 0.13 * (1.0 - smoothstep(0.0, p.x, -o.x)) * step(o.x, 0.0) - 0.13 * (1.0 - smoothstep(0.0, p.y, -o.y)) * step(o.y, 0.0); c += 0.05 * (1.0 - smoothstep(0.0, p.x, o.x)) * step(0.0, o.x); }
	float a = 1.0; if (disc.z > 0.0) a = clamp(0.5 + (disc.z - length(where - disc.xy)) / fwidth(where.x + where.y), 0.0, 1.0);
	COLOR = vec4(c, a);
}
