shader_type canvas_item;
// red in from the edges when he's hurt, ragged like something thrown at the glass
uniform float much = 0.0; uniform sampler2D g : repeat_enable, filter_linear;
void fragment() {
	vec2 o = (UV - 0.5) * 2.0; float n = texture(g, UV * vec2(1.7, 1.0)).r * 0.6 + texture(g, UV * vec2(5.3, 3.1)).g * 0.4;
	float e = max(abs(o.x), abs(o.y)) * 0.55 + length(o) * 0.45, a = smoothstep(1.02 - much * 0.42, 1.42 - much * 0.30, e + (n - 0.5) * 0.45);
	COLOR = vec4(mix(vec3(0.62, 0.05, 0.03), vec3(0.22, 0.0, 0.0), a), a * min(1.0, much * 1.6) * 0.85);
}
