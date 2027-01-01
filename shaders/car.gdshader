shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_disabled;
#define OWN_LIGHT
#include "light.gdshaderinc"
#include "round.gdshaderinc"
// real/car-paint.js of the browser game. The sheet's alpha says what a spot is: over 0.7 solid or a groove, about 0.5 glass, about 0.25 a lamp. CUSTOM1: gloss, metal, and glass (or what part of a wheel)
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic; uniform vec3 from_c = vec3(0.0); uniform vec3 to_c = vec3(0.0); uniform vec4 sunroof = vec4(0.0);
instance uniform vec4 lamp = vec4(0.0); instance uniform float tail = 0.05; instance uniform vec3 lined = vec3(0.0); instance uniform vec3 eye = vec3(0.0); instance uniform vec3 paint = vec3(-1.0); instance uniform float garda = 0.0; instance uniform float burnt = 0.0; uniform sampler2D badge : filter_linear_mipmap_anisotropic, hint_default_black, repeat_disable; varying vec3 vno;
varying vec3 vm; varying vec3 vp; varying vec3 vc; varying float v_gloss; varying vec3 v_r;
// the Polo's own sheet, four times as fine as the shared one (tools/polo-sheet.py): what colour, and how it leans, shines and is shut in
uniform float own = 0.0; uniform sampler2D own_colour : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform sampler2D own_shape : filter_linear_mipmap_anisotropic, repeat_disable;

void vertex() { vm = CUSTOM1.xyz; vp = VERTEX; vc = CUSTOM0.rgb; vno = NORMAL; }
void fragment() {
	bool inside = lined.x > 0.5 && (CAMERA_VISIBLE_LAYERS & (lined.x > 1.5 ? 2048u : 1024u)) != 0u;   // (seen from the driver's own seat; 2: player 2's. To anybody else it's a whole car)
	vec4 t = texture(map, UV); float ta = t.a, lampk = 1.0 - smoothstep(0.32, 0.4, ta), glassk = (1.0 - lampk) * (1.0 - smoothstep(0.58, 0.66, ta)), near = 1.0 - smoothstep(260.0, 420.0, -VERTEX.z * U);
	// a glass panel in the roof: from behind, it's all that shows who is in it. (where its middle is along the car, half its length, half its width; how high the roof starts)
	float pane = 0.0; if (sunroof.y > 0.0 && vp.y > sunroof.w && vno.y > 0.6 && vm.z < 0.1) { vec2 e = abs(vec2(vp.x - sunroof.x, vp.z)) - sunroof.yz; float o = length(max(e + 1.5, 0.0)) - 1.5; pane = o < 0.0 ? 2.0 : o < 0.45 ? 1.0 : 0.0; if (pane > 0.5) { lampk = 0.0; glassk = pane - 1.0; } }
	// (the Polo's sheet is laid on flat, from the side, the front and the back: so which way is along it and which up is known)
	float open_ = 1.0, sheen = 1.0; vec2 at = UV * 1024.0; bool fine = own > 0.5 && at.y > 797.0 && at.x < 979.0;
	if (fine) { vec2 q = vec2(at.x / 980.0, (at.y - 797.0) / 227.775); t = texture(own_colour, q); vec4 s = texture(own_shape, q); ta = t.a; lampk = 1.0 - smoothstep(0.32, 0.4, ta); glassk = (1.0 - lampk) * (1.0 - smoothstep(0.58, 0.66, ta)); open_ = s.a; sheen = s.b * 2.0;
		if (FRONT_FACING) { vec2 lean = (s.rg * 2.0 - 1.0) * near; vec3 along = at.x < 660.0 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 0.0, sign(vp.z)); NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(normalize(normalize(vno) + along * lean.x + vec3(0.0, lean.y, 0.0)), 0.0)).xyz); } }
	if (own > 0.5 && at.x > 870.0 && at.y > 690.0 && at.y < 790.0) { t.rgb = vec3(1.0); ta = 1.0; }
	vec3 c = t.rgb * vc; float gloss = vm.x, metalk = vm.y, wheelk = step(0.2, vm.z) * step(vm.z, 0.6), paintk = step(0.88, gloss) * (1.0 - step(1.16, gloss)) * (1.0 - lampk) * (1.0 - glassk) * (1.0 - wheelk);
	if (own > 0.5 && !fine && vm.x > 1.45 && vm.x < 1.55 && vm.z < 0.1) { c = vec3(0.8); metalk = 1.0; } gloss *= sheen; if (pane == 1.0) { c = vec3(0.01); gloss = 0.4; metalk = 0.0; paintk = 0.0; ta = 1.0; }
	if (inside) { vec3 q = vp - eye; if (q.x > -13.0 && q.y < 2.0 && q.y > -17.0 && (q.y > -4.5 ? q.x < 5.0 && abs(q.z) < 3.6 : q.x < 16.0 && abs(q.z) < 6.2)) discard; }   // (and the driver that is moulded into some of them, now that he is the driver)
	if (own > 0.5 && inside && !fine && max(vc.r, vc.g) < 0.05 && vm.z < 0.1 && vp.x > -11.0 && vp.x < 13.0 && vp.y > 9.3 && vp.y < 23.5 && abs(vp.z) < 12.2) discard;   // (and the Polo's moulded dash and front seats: it has real ones)
	// (the Polo's body goes on in under its glass, along the tops of the doors and the back of the bonnet: that much of it is lining, and not paint)
	if (own > 0.5 && vm.z < 0.1 && vno.y > 0.8 && vp.y > 15.0 && vp.y < 18.8 && vp.x > -28.6 && vp.x + (vp.y - 16.2) * 1.47 < 15.7 - 0.0165 * vp.z * vp.z - 1.3 * max(abs(vp.z) - 9.5, 0.0) && abs(vp.z) < 12.7) { c = vec3(0.02); gloss = 0.15; metalk = 0.0; paintk = 0.0; }
	// (its bonnet's shut line, seen from above: laid on the body itself, down each side and round to the lamp, as it crosses from one picture to another)
	if (own > 0.5 && FRONT_FACING && paintk > 0.5 && vno.y > 0.3 && vp.x > 11.0 && vp.y > 12.6) { vec2 q = vec2(vp.x, abs(vp.z)); vec2 l[7] = { vec2(10.0, 10.55), vec2(18.0, 10.70), vec2(23.0, 10.62), vec2(26.0, 10.36), vec2(28.0, 9.98), vec2(29.4, 9.50), vec2(31.0, 8.70) }; float d = 99.0; for (int i = 0; i < 6; i++) { vec2 a = q - l[i], b = l[i + 1] - l[i]; d = min(d, length(a - b * clamp(dot(a, b) / dot(b, b), 0.0, 1.0))); } float w = max(fwidth(q.y), 0.004), k = (1.0 - smoothstep(0.03, 0.03 + w * 1.4, d)) * min(1.0, 0.07 / w); c = mix(c * (1.0 - 0.35 * exp(-d * d * 90.0)), vec3(0.012), k); gloss *= 1.0 - k; }
	if (inside && FRONT_FACING && vp.x < lined.y && abs(vp.z) < lined.z) discard;   // (he is sitting in it: some of them have painted sheets across the inside)
	if (!FRONT_FACING) { if (glassk > 0.5) discard; c = inside ? mix(vec3(0.05, 0.05, 0.055), vec3(0.3, 0.29, 0.27), smoothstep(18.0, 21.0, vp.y)) * (1.0 - 0.8 * g_night) : vec3(0.022, 0.022, 0.025); gloss = 0.0; metalk = 0.0; paintk = 0.0; }
	gloss *= mix(0.3, 1.0, smoothstep(0.004, 0.03, max(c.r, max(c.g, c.b)))); vec3 toc = paint.r < 0.0 ? to_c : paint; float fl = from_c.r + from_c.g + from_c.b;
	
#ifdef GLASS
	if (glassk < 0.5 || vm.z >= 0.5 || !FRONT_FACING) discard; if (burnt > 0.5) discard; float dim = min(vm.z * 2.0, 1.0);
#else
	if (glassk > 0.5 && vm.z < 0.5) discard;
#endif
	if (glassk > 0.5) { c = vec3(0.012, 0.017, 0.02); gloss = pane > 1.5 ? 1.5 : 2.4; metalk = 0.0; }
	if (fl > 0.0 && toc.r >= 0.0) { float dl = c.r + c.g + c.b, same = (1.0 - smoothstep(0.08, 0.17, distance(c / max(dl, 0.001), from_c / fl))) * smoothstep(0.0, 0.02, dl) * (1.0 - lampk) * (1.0 - glassk); c = mix(c, toc * min(dl / fl, 1.6), same); }
	// a Garda car (1): white, with yellow and blue blocks down the sides and its name on it. The PSNI's (2) has one low row of long ones; and so has their wagon (3), that was the post's
	if (garda > 2.5 && glassk < 0.5 && lampk < 0.5 && wheelk < 0.5 && abs(vno.z) > 0.6 && vp.y > 16.0 && vp.x < -1.0 && max(abs(c.r - c.b), abs(c.g - c.b)) > 0.04) { paintk = 1.0; gloss = 1.0; metalk = 0.0; }
	if (garda > 0.5 && paintk > 0.5) { c = vec3(0.7, 0.72, 0.74); vec3 blue = vec3(0.01, 0.05, 0.36), yel = vec3(0.86, 0.72, 0.01); float across = abs(vno.z); vec2 q;
		if (across > 0.6) { float row = floor((vp.y - 7.0) / 4.2), col = floor(vp.x / 9.0); if (row >= 0.0 && row < 2.0 && !(row > 0.5 && abs(vp.x + 0.5) < 9.5)) c = mod(row + col, 2.0) < 0.5 ? blue : yel; if (garda > 1.5) { c = vec3(0.7, 0.72, 0.74); if (vp.y > 5.5 && vp.y < 10.2) c = mod(floor(vp.x / 13.0), 2.0) < 0.5 ? blue : yel; else if (vp.y >= 10.2 && vp.y < 10.9) c = blue; }
			q = garda > 2.5 ? vec2((vp.z > 0.0 ? vp.x + 14.0 : -vp.x - 14.0) / 22.0 + 0.5, (25.6 - vp.y) / 5.0) : vec2((vp.z > 0.0 ? vp.x + 0.5 : -vp.x - 0.5) / 17.6 + 0.5, (15.3 - vp.y) / 3.9); }
		else if (vno.y > 0.6) q = vp.x > 0.0 ? vec2(-vp.z / 18.0 + 0.5, (vp.x - 21.5) / 4.6) : vec2(-1.0); else q = vno.x < -0.5 ? vec2(vp.z / 13.0 + 0.5, (15.6 - vp.y) / 3.0) : vec2(-1.0);
		if (q.x > 0.0 && q.x < 1.0 && q.y > 0.0 && q.y < 1.0) c = mix(c, blue, texture(badge, vec2(q.x, (q.y + (garda > 1.5 ? 1.0 : 0.0)) * 0.5)).r); }
	if (garda > 0.5 && wheelk > 0.5) c = vec3(dot(c, vec3(0.5, 0.4, 0.1)));
	if (paintk > 0.5) c = mix(c, c * (0.72 + 0.28 * c / (max(c.r, max(c.g, c.b)) + 0.02)), 0.75);
	c *= 1.0 - 0.8 * metalk; float sunk = fine ? 0.0 : near * (1.0 - lampk) * (1.0 - glassk) * (1.0 - smoothstep(0.76, 0.97, ta)); c *= open_; c *= 1.0 - 0.75 * sunk; gloss *= 1.0 - 0.9 * sunk;
	vec3 lc = c, lampc = vec3(0.0); if (lampk > 0.0) { float white = step(lc.r * 0.42, lc.b), amber = (1.0 - white) * step(lc.r * 0.11, lc.g) * step(0.3, lc.r), bl = dot(lc, vec3(0.333)), front = step(0.0, vp.x);
		float on = white > 0.5 ? front > 0.5 ? lamp.x * (0.35 + 2.6 * bl * bl) * 2.2 : lamp.w * 1.6 : amber > 0.5 ? (vp.z > 0.0 ? lamp.z : lamp.y) * 2.6 : tail * (1.0 - front);
		lampc = (white > 0.5 ? mix(lc, vec3(1.0, 0.95, 0.85), 0.5 * min(on, 1.0)) : amber > 0.5 ? lc : vec3(0.32, 0.007, 0.004) * lc.r * (0.4 + 0.8 * lc.r) * 3.0) * lampk * on; gloss = mix(gloss, fine ? 0.9 : 1.7, lampk); }
	if (burnt > 0.5) { float n = textureLod(g_noise, vp.xz * 0.021 + vp.yy * 0.017, 0.0).r, m = textureLod(g_noise, vp.xy * 0.07 + vp.z * 0.05, 0.0).r; c = mix(vec3(0.010, 0.009, 0.008), vec3(0.075, 0.030, 0.014), smoothstep(0.52, 0.72, n)); c = mix(c, vec3(0.13, 0.125, 0.12), smoothstep(0.62, 0.8, m) * 0.5) * (0.4 + 0.6 * dot(t.rgb, vec3(0.6))); gloss = 0.0; metalk = 0.0; paintk = 0.0; lampc = vec3(0.0); }
	vec3 v = normalize(-VERTEX), P = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * U; float dirt = 0.0;
	if (burnt < 0.5 && !inside) {
		// the road it has been down: a film along the bottom, thrown up behind the wheels, and streaks run down out of it
		float n1 = textureLod(g_noise, vp.xy * vec2(0.021, 0.034) + vp.z * 0.017, 0.0).r, n2 = textureLod(g_noise, vp.xy * vec2(0.19, 0.06) + vp.z * 0.11, 0.0).g; dirt = clamp(smoothstep(12.5, 2.5, vp.y + (n1 - 0.5) * 9.0) * 0.55 + smoothstep(0.55, 0.95, n2) * 0.10 * smoothstep(20.0, 8.0, vp.y), 0.0, 1.0) * (wheelk > 0.5 ? 0.5 : 1.0) * (1.0 - 0.6 * lampk) * (1.0 - glassk); dirt += 0.035 * max(vno.y, 0.0) * n1 * (1.0 - glassk);
		c = mix(c, vec3(0.115, 0.095, 0.072) * (0.75 + 0.5 * n2), dirt * 0.62); gloss *= 1.0 - 0.8 * dirt;
		// flakes of metal down in the paint, that catch the light one by one
		if (paintk > 0.5 && metalk > 0.05 && near > 0.0) { vec3 q = pow(abs(vno), vec3(6.0)); q /= q.x + q.y + q.z; float f = textureLod(g_noise, vp.zy * 0.55, 0.0).b * q.x + textureLod(g_noise, vp.xz * 0.55, 0.0).b * q.y + textureLod(g_noise, vp.xy * 0.55, 0.0).b * q.z - 0.5, k = 1.0 - smoothstep(30.0, 110.0, -VERTEX.z * U); c *= 1.0 + f * 0.30 * k; }
	}
	float low = wheelk < 0.5 ? mix(0.62, 1.0, smoothstep(1.5, 9.0, vp.y)) : 1.0; vec3 r = (INV_VIEW_MATRIX * vec4(reflect(-v, NORMAL), 0.0)).xyz; float nv = clamp(dot(NORMAL, v), 0.0, 1.0), fr = min(1.0, (0.045 + 0.955 * pow(1.0 - nv, 5.0)) * gloss * (0.4 + 0.6 * open_)), chrome = smoothstep(0.92, 1.0, metalk);
	float keep = low * (1.0 - 0.7 * fr) * (1.0 - 0.6 * chrome) * (paintk > 0.5 ? 1.0 + metalk * (0.55 * nv * nv - 0.28) : 1.0); ALBEDO = c * keep; EMISSION = lampc; LIT if (gloss > 0.01) EMISSION += car_sky(normalize(r), P, clamp(0.9 - gloss, 0.0, 0.8) * (1.0 - chrome)) * (fr * 0.95 + c * metalk * 0.8 + 0.62 * chrome);
#ifdef GLASS
	ALPHA = max(clamp((pane > 1.5 ? 0.55 : 0.3) + fr * 0.7, 0.0, 0.94), dim);   // (seen through from the front, and more of a mirror from the side)
#endif
	v_gloss = gloss; v_r = r;
}
void light() {
	vec3 c = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI; DIFFUSE_LIGHT += LIGHT_IS_DIRECTIONAL ? c * v_sun : c / (1.0 + max(c.r, max(c.g, c.b)) * 0.7);
	if (LIGHT_IS_DIRECTIONAL && v_gloss > 0.01) { float sd = max(dot(v_r, g_sun), 0.0), cap = min(1.0, v_gloss); SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * v_gloss * (pow(sd, 350.0) * 0.9 + (pow(sd, 1400.0) * 2.2 * cap + pow(sd, 60.0) * 0.05) * step(0.6, v_gloss) + pow(sd, 24.0) * 0.02); }
}
