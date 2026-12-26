shader_type canvas_item;
// Down the scope of the deer rifle: black all round, a bright circle, fine cross hairs with marks on them. seen: 0 nothing at all (it's only being warmed up)
uniform float seen = 1.0; uniform float shape = 1.7778; uniform float power = 9.0;
void fragment() {
	vec2 p = (UV - 0.5) * vec2(shape, 1.0) * 2.0; float r = length(p), px = fwidth(p.y) + 1e-5; float black = smoothstep(0.86, 0.90, r); float ring = smoothstep(0.80, 0.90, r) * 0.55 + 0.18 * smoothstep(0.35, 0.85, r);
	vec2 a = abs(p); float line = max(smoothstep(px * 1.6, px * 0.6, a.x) * step(0.012, a.y), smoothstep(px * 1.6, px * 0.6, a.y) * step(0.012, a.x)); float post = max(smoothstep(px * 5.0, px * 4.0, a.x) * step(0.34, a.y) , smoothstep(px * 5.0, px * 4.0, a.y) * step(0.34, a.x));
	float tick = 0.0; float g = 0.085; for (int i = 1; i < 4; i++) { float d = float(i) * g; tick = max(tick, smoothstep(px * 1.5, px * 0.5, abs(p.y - d)) * step(a.x, 0.030 - 0.005 * float(i))); tick = max(tick, smoothstep(px * 1.5, px * 0.5, abs(a.x - d)) * step(a.y, 0.012)); }
	float dotk = smoothstep(px * 2.6, px * 1.4, r); float ink = max(max(line, post), tick) * (1.0 - black); vec3 c = mix(vec3(0.0), vec3(0.85, 0.05, 0.03), dotk); float glare = smoothstep(0.05, 0.0, abs(r - 0.885)) * 0.10; COLOR = vec4(mix(c, vec3(0.5, 0.6, 0.7), glare * (1.0 - ink)), clamp(max(max(max(black, ring), ink * 0.92), dotk), 0.0, 1.0) * seen);
}
