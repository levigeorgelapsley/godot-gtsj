shader_type canvas_item;
// red in from the edges when he's hurt, with a ragged wet edge like something thrown at the glass
uniform float much = 0.0; uniform sampler2D g : repeat_enable, filter_linear;
void fragment() {
	vec2 o = (UV - 0.5) * 2.0; float n = texture(g, UV * vec2(0.9, 0.5)).r * 0.65 + texture(g, UV * vec2(3.1, 1.8)).g * 0.35;
	float d = max(abs(o.x), abs(o.y)) * 0.5 + length(o) * 0.5 + (n - 0.5) * 0.55, e = 1.18 - much * 0.24;
	float a = smoothstep(e, e + 0.025, d) * 0.55 + smoothstep(e, e + 0.45, d) * 0.45, rim = smoothstep(e, e + 0.02, d) - smoothstep(e + 0.02, e + 0.09, d);
	COLOR = vec4(mix(vec3(0.55, 0.03, 0.02), vec3(0.20, 0.0, 0.0), smoothstep(e, e + 0.4, d)) * (1.0 - rim * 0.35), a * min(1.0, much * 2.2) * 0.9);
}
