shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, skip_vertex_transform, cull_disabled, shadows_disabled;
#include "light.gdshaderinc"
// The Foyle, the Mourne, the Finn and every lough: game/river.js of the browser game. Ripples in four sizes sliding down the tide, brown and see-through at the edges and near black in the channel,
// the sky with its clouds, the banks and the towns standing in it, the sun's path, and froth where it meets land
uniform float burn = 0.0;   // a stream lies on the ground, so it says how deep it is itself
uniform sampler2D wave : filter_linear_mipmap, repeat_enable; uniform samplerCube sky_day : filter_linear_mipmap; uniform samplerCube sky_night : filter_linear_mipmap; uniform float lift = 0.0; varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz * U; VERTEX = lifted((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, lift); NORMAL = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz; }
float near_him(vec2 p) { vec2 f = abs(p - g_land_box.zw); return 1.0 - smoothstep(3100.0, 3800.0, max(f.x, f.y)); }
void fragment() {
	vec2 p = wp.xz; float zD = distance((CAMERA_POSITION_WORLD * U), wp), T = g_time, dep = max(wp.y - textureLod(g_land, (p - g_land_box.xy) * g_k.w, 0.0).r, burn), fine = 1.0 - smoothstep(300.0, 1500.0, zD);
	vec3 w0 = texture(wave, p / 1310.0 + T * vec2(0.004, 0.012)).xyz, w1 = texture(wave, p.yx / 417.0 - T * vec2(0.021, 0.013)).xyz, w2 = texture(wave, p / 139.0 + T * vec2(-0.045, 0.05)).xyz, w3 = texture(wave, p.yx / 47.0 + T * vec2(0.1, 0.07)).xyz;
	float gust = 0.55 + 0.9 * smoothstep(0.35, 0.65, texture(g_noise, p / 2600.0 + T * 0.004).r);   // cat's paws: rougher here, glassy there
	vec2 sl = ((w0.xy - 0.5) * 0.24 + (w1.yx - 0.5) * 0.36 + (w2.xy - 0.5) * 0.5 * (1.0 - smoothstep(900.0, 3600.0, zD)) + (w3.yx - 0.5) * 0.55 * fine) * gust * (0.55 + 0.3 * smoothstep(0.0, 18.0, dep));
	vec3 nW = normalize(vec3(-sl.x, 1.0, -sl.y)); NORMAL = normalize((VIEW_MATRIX * vec4(nW, 0.0)).xyz);
	vec3 deep = vec3(0.012, 0.03, 0.03), mid = vec3(0.06, 0.07, 0.038), sand = vec3(0.34, 0.27, 0.16), c = mix(mix(sand, mid, smoothstep(0.0, 7.0, dep)), deep, 1.0 - exp(-dep * 0.05));
	float lace = texture(g_noise, p / 58.0 + vec2(T * 0.013, -T * 0.01)).b * 0.55 + texture(g_noise, p / 21.0 - T * 0.02).b * 0.45, wash = 1.6 + 1.4 * sin(T * 0.7 + (w1.z + lace) * 9.0), foam = smoothstep(3.4 + wash, 0.3, dep) * smoothstep(0.42, 0.6, lace + 0.06) * fine;
	c = mix(c, vec3(0.75, 0.77, 0.74), foam * 0.85); vec3 V = normalize((CAMERA_POSITION_WORLD * U) - wp), R = reflect(-V, nW); R.y = abs(R.y) + 0.01; R = normalize(R); float fr = 0.03 + 0.97 * pow(1.0 - clamp(dot(nW, V), 0.0, 1.0), 5.0); fr = min(mix(fr, fr * 0.72, smoothstep(500.0, 3500.0, zD)) * (1.0 - foam * 0.9), 0.95);
	vec3 sky = gloaming(mix(textureLod(sky_day, R, 0.0).rgb, textureLod(sky_night, R, 0.0).rgb, g_night), R);
	if (fr > 0.05) { float t = 26.0; vec3 r = normalize(vec3(R.x, max(R.y, 0.02), R.z)); for (int k = 0; k < 11; k++) { vec3 q = wp + r * t; float n = near_him(q.xz); vec2 ob = textureLod(g_top, q.xz * 9.765625e-5, 0.0).rg * 306.0 * n; float ld = textureLod(g_land, (q.xz - g_land_box.xy) * g_k.w, 0.0).r, top = ld + ob.r; if (ob.g > 0.0 && q.y > ld + ob.g - 26.0 && q.y < ld + ob.g + 9.0) top = q.y + 15.0;
		if (top > q.y + 1.0) { vec4 b = textureLod(g_map, q.xz * 9.765625e-5, 0.0) * n; vec3 bank = mix(vec3(0.075, 0.1, 0.045), vec3(0.34, 0.32, 0.29), smoothstep(0.55, 0.9, b.a)) * (g_sky * 1.3 + 0.55 * (1.0 - g_night)) + vec3(1.0, 0.6, 0.3) * (b.g * g_win.z + b.b * g_win.w + b.r * b.r * g_k.y) * g_night; sky = mix(sky, mix(bank, g_fog.rgb, smoothstep(600.0, 3800.0, t)), smoothstep(1.0, 14.0, top - q.y)); break; } t *= 1.5; } }
	float sd = max(dot(R, g_sun), 0.0), sp = smoothstep(0.52, 0.8, texture(g_noise, p / 33.0 + T * vec2(0.05, -0.04)).b * 0.6 + texture(g_noise, p.yx / 13.0 - T * 0.06).b * 0.4), rough = smoothstep(200.0, 2600.0, zD);
	sky += vec3(1.0, 0.88, 0.7) * mix(3.2, 0.25, g_night) * (pow(sd, mix(520.0, 160.0, rough)) * mix(sp * 5.0, 0.9, rough) + pow(sd, 46.0) * 0.07 * (0.35 + sp)) / max(fr, 0.12) * 0.6;
	ALBEDO = c * (1.0 - fr); EMISSION = sky * fr; LIT
}
