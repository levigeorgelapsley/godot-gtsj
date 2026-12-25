#[compute]
#version 450
// The small pictures look.glsl puts together. What: 0 how closed-in each spot is, from the depth alone; 1 that, smoothed; 2 only what's brighter than white; 3 halved; 4 back up, added to what's there. (real/ultra-post.js of the browser game)
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(rgba16f, set = 0, binding = 0) uniform image2D to; layout(set = 0, binding = 1) uniform sampler2D from;
layout(push_constant, std430) uniform P { vec4 size, lens, more; } p;   // size: of "to"; more: what, and two numbers
float ign(vec2 q) { return fract(52.9829189 * fract(dot(q, vec2(0.06711056, 0.00583715)))); }
float zAt(vec2 uv) { float d = textureLod(from, uv, 0.0).r; return p.lens.z * p.lens.w / (d * (p.lens.w - p.lens.z) + p.lens.z); }
vec3 posAt(vec2 uv, float z) { return vec3((uv * 2.0 - 1.0) * p.lens.xy * z, -z); }
vec3 g(vec2 uv, vec2 o) { return min(max(textureLod(from, uv + o * p.size.zw, 0.0).rgb, 0.0), vec3(30.0)); }
vec3 w(vec3 c) { return c / (1.0 + max(c.r, max(c.g, c.b)) * 0.25); }
void main() {
	ivec2 i = ivec2(gl_GlobalInvocationID.xy); if (i.x >= int(p.size.x) || i.y >= int(p.size.y)) return; vec2 uv = (vec2(i) + 0.5) * p.size.zw; int k = int(p.more.x + 0.5);
	if (k == 0) {
		float d = textureLod(from, uv, 0.0).r, z = zAt(uv), far = 1.0 - smoothstep(500.0, 1500.0, z); if (d <= 0.0 || far <= 0.0) { imageStore(to, i, vec4(1.0, z, 0.0, 1.0)); return; }
		vec3 q = posAt(uv, z); vec2 ex = vec2(p.size.z, 0.0), ey = vec2(0.0, p.size.w); float zl = zAt(uv - ex), zr = zAt(uv + ex), zd = zAt(uv - ey), zu = zAt(uv + ey);
		vec3 dx = abs(zl - z) < abs(zr - z) ? q - posAt(uv - ex, zl) : posAt(uv + ex, zr) - q, dy = abs(zd - z) < abs(zu - z) ? q - posAt(uv - ey, zd) : posAt(uv + ey, zu) - q; vec3 n = normalize(cross(dx, dy)); float s = 0.0, a0 = ign(vec2(i)) * 6.2832;
		for (int j = 0; j < 12; j++) { float f = (float(j) + 0.5) / 12.0, a = a0 + float(j) * 2.39996, r = (j % 2 == 0 ? 13.0 : 46.0) * sqrt(f); vec2 u = uv + vec2(cos(a), sin(a)) * min(vec2(r / z), vec2(0.16)) / (2.0 * p.lens.xy); vec3 v = posAt(u, zAt(u)) - q; float l2 = dot(v, v), R = j % 2 == 0 ? 15.0 : 52.0; s += max(0.0, dot(v, n) - 0.003 * z - 0.25) / sqrt(l2 + 0.6) * max(0.0, 1.0 - l2 / (R * R)); }
		imageStore(to, i, vec4(1.0 - clamp(s / 12.0 * 2.1, 0.0, 0.88) * far, z, 0.0, 1.0));
	} else if (k == 1) {
		vec2 c = textureLod(from, uv, 0.0).xy; float s = c.x, t = 1.0; for (int j = -3; j <= 3; j++) if (j != 0) { vec2 q = textureLod(from, uv + p.more.yz * float(j), 0.0).xy; float m = exp(-float(j * j) * 0.12) * max(0.0, 1.0 - abs(q.y - c.y) / (c.y * 0.03 + 1.0)); s += q.x * m; t += m; } imageStore(to, i, vec4(s / t, c.y, 0.0, 1.0));
	} else if (k == 2) {
		vec3 c = (w(g(uv, vec2(-0.5))) + w(g(uv, vec2(0.5, -0.5))) + w(g(uv, vec2(-0.5, 0.5))) + w(g(uv, vec2(0.5)))) * 0.25; c /= max(1.0 - max(c.r, max(c.g, c.b)) * 0.25, 0.05); float cut = p.more.y, b = max(c.r, max(c.g, c.b)), q = clamp(b - cut * 0.6, 0.0, cut * 0.8); q = q * q / (cut * 1.6 + 0.0001); imageStore(to, i, vec4(c * max(q, b - cut) / max(b, 0.0001), 1.0));
	} else if (k == 3) {
		vec3 c = g(uv, vec2(0.0)) * 0.25; for (int j = 0; j < 4; j++) { vec2 o = vec2(j % 2 == 0 ? -0.5 : 0.5, j < 2 ? -0.5 : 0.5); c += g(uv, o) * 0.125 + g(uv, vec2(o.x + o.y, o.y - o.x)) * 0.0625; } imageStore(to, i, vec4(c, 1.0));
	} else {
		vec3 c = g(uv, vec2(0.0)) * 4.0 + (g(uv, vec2(2.0, 0.0)) + g(uv, vec2(-2.0, 0.0)) + g(uv, vec2(0.0, 2.0)) + g(uv, vec2(0.0, -2.0))) * 2.0 + g(uv, vec2(2.0)) + g(uv, vec2(-2.0)) + g(uv, vec2(2.0, -2.0)) + g(uv, vec2(-2.0, 2.0)); imageStore(to, i, vec4(imageLoad(to, i).rgb + c / 16.0 * p.more.y, 1.0));
	}
}
