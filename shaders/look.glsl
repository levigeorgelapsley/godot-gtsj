#[compute]
#version 450
// The finishing of the picture, in the browser game's order: corners, glow, the tone curve (AgX, with its own extra contrast and colour), the haze over that, and the hour's grade. src/Look.cs runs it
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(rgba16f, set = 0, binding = 0) uniform image2D pic; layout(set = 0, binding = 1) uniform sampler2D depth; layout(set = 0, binding = 2) uniform sampler2D corners; layout(set = 0, binding = 3) uniform sampler2D glow;
layout(set = 0, binding = 4, std140) uniform P { vec4 size, lens, right, up, back, fog, fogAt, sunAt, haze, darks, lights, more; } p;   // size: w h 1/w 1/h; lens: tan x, tan y, near, far (units); back.w: the eye's height; fogAt: from, to, mist, 1 / its depth; more: exposure, corners?, glow, vignette
const mat3 IN = mat3(0.856627153315983, 0.137318972929847, 0.11189821299995, 0.0951212405381588, 0.761241990602591, 0.0767994186031903, 0.0482516061458583, 0.101439036467562, 0.811302368396859);
const mat3 OUT = mat3(1.1271005818144368, -0.1413297634984383, -0.14132976349843826, -0.11060664309660323, 1.157823702216272, -0.11060664309660294, -0.016493938717834573, -0.016493938717834257, 1.2519364065950405);
const mat3 TO = mat3(0.6274, 0.0691, 0.0164, 0.3293, 0.9195, 0.0880, 0.0433, 0.0113, 0.8956), FROM = mat3(1.6605, -0.1246, -0.0182, -0.5876, 1.1329, -0.1006, -0.0728, -0.0083, 1.1187);
const vec3 Y = vec3(0.2126, 0.7152, 0.0722);
vec3 agx(vec3 c) { c = IN * (TO * c); c = clamp((log2(max(c, 1e-10)) + 12.47393) / 16.499999, 0.0, 1.0); vec3 a = c * c, b = a * a; c = 15.5 * b * a - 40.14 * b * c + 31.96 * b - 6.868 * a * c + 0.4298 * a + 0.1191 * c - 0.00232;
	c = pow(max(c, 0.0), vec3(1.18)); c = max(vec3(0.0), mix(vec3(dot(c, Y)), c, 1.2)); return clamp(FROM * pow(max(vec3(0.0), OUT * c), vec3(2.2)), 0.0, 1.0); }
vec3 enc(vec3 c) { return mix(c * 12.92, 1.055 * pow(max(c, 0.0), vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }
vec3 dec(vec3 c) { return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); }
float ign(vec2 q) { return fract(52.9829189 * fract(dot(q, vec2(0.06711056, 0.00583715)))); }
void main() {
	ivec2 i = ivec2(gl_GlobalInvocationID.xy); if (i.x >= int(p.size.x) || i.y >= int(p.size.y)) return; vec2 uv = (vec2(i) + 0.5) * p.size.zw; vec4 pc = imageLoad(pic, i); vec3 c = max(pc.rgb, 0.0); float d = texelFetch(depth, i, 0).r, z = p.lens.z * p.lens.w / (d * (p.lens.w - p.lens.z) + p.lens.z);
	if (p.more.y > 0.5 && d > 0.0) { vec2 o = p.size.zw, best = textureLod(corners, uv, 0.0).xy; float bd = abs(best.y - z); if (bd > z * 0.02) for (int k = 0; k < 4; k++) { vec2 q = textureLod(corners, uv + vec2(k % 2 == 0 ? -o.x : o.x, k < 2 ? -o.y : o.y) * 1.6, 0.0).xy; float e = abs(q.y - z); if (e < bd) { bd = e; best = q; } }
		c *= mix(vec3(1.0), pow(vec3(best.x), vec3(1.0, 1.04, 1.1)), 1.0 - 0.45 * smoothstep(0.3, 1.6, dot(c, Y))); }
	if (p.more.z > 0.0) c += textureLod(glow, uv, 0.0).rgb * p.more.z;
	if (p.more.w > 0.0) { vec2 q = (uv - 0.5) * vec2(mix(1.0, p.size.x * p.size.w, 0.35), 1.0); c *= 1.0 - p.more.w * smoothstep(0.12, 0.75, dot(q, q) * 1.6); }
	c = enc(agx(c * p.more.x));
	if (d > 0.0) { vec3 v = vec3((uv.x * 2.0 - 1.0) * p.lens.x, (1.0 - uv.y * 2.0) * p.lens.y, -1.0), w = p.right.xyz * v.x + p.up.xyz * v.y - p.back.xyz; float f = smoothstep(p.fogAt.x, p.fogAt.y, z), far = p.fogAt.y; float lit = dot(c, Y);
		f *= 1.0 - 0.3 * smoothstep(2800.0, 4100.0, far) * (1.0 - smoothstep(far * 1.5, far * 9.0, z));
		if (p.fogAt.z > 0.0) { float y0 = p.back.w * p.fogAt.w, y1 = (p.back.w + w.y * z) * p.fogAt.w, dy = y1 - y0, k = abs(dy) < 0.02 ? exp(-y0) : (exp(-y0) - exp(-y1)) / dy; f = 1.0 - (1.0 - f) * exp(-min(k, 3.0) * z * p.fogAt.z); }
		f *= 1.0 - 0.45 * smoothstep(0.45, 0.9, lit) * smoothstep(0.30, 0.10, dot(p.fog.rgb, Y));   // (lights carry through the haze at night)
		c = mix(c, mix(p.fog.rgb, p.haze.rgb, pow(max(dot(normalize(w), p.sunAt.xyz), 0.0), 3.0) * 0.75), f * clamp(pc.a, 0.0, 1.0)); }   // (smoke says in the fourth part how much is seen through it: shaders/smokehaze)
	c = clamp(c, 0.0, 1.0); c = mix(c, c * c * (3.0 - 2.0 * c), p.darks.w); float l = dot(c, Y); c = max(mix(vec3(l), c, 1.0 + p.lights.w), 0.0) * (1.0 + mix(p.darks.rgb, p.lights.rgb, smoothstep(0.02, 0.7, l)));
	c += (ign(vec2(i)) + ign(vec2(i.yx) + 37.0) - 1.0) / 255.0; imageStore(pic, i, vec4(dec(clamp(c, 0.0, 1.0)), 1.0));
}
