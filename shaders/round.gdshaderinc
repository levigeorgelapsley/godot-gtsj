// what's round it: the sky there really is, and in front of that the hedges, trees and road of one place in Donegal (tools/car-round.mjs), going by as it goes along. rough: how blurred
uniform sampler2D round_ : source_color, filter_linear_mipmap, repeat_enable; uniform samplerCube day : filter_linear; uniform samplerCube night : filter_linear;
vec3 car_sky(vec3 d, vec3 P, float rough) {
	float flat_ = max(length(d.xz), 0.001), up = d.y / flat_, az = atan(d.z, d.x) / 6.2831853 + (P.x + P.z) * 0.00022; vec3 s = gloaming(mix(textureLod(day, d, 0.0).rgb, textureLod(night, d, 0.0).rgb, g_night), d); s = min(s, vec3(1.6));
	vec4 g = textureLod(round_, vec2(az, clamp(0.5 - up / 1.3, 0.004, 0.996)), 0.6 + rough * 5.0); return mix(s, g.rgb * (1.0 - 0.95 * g_night) * 0.85, up > 0.62 ? 0.0 : g.a); }
