shader_type canvas_item;
// everything on the paper map that is drawn in ink: roads and streets as rounded lines, houses as boxes, woods and water as plain fills. A line stays a line however far out he looks.
// CUSTOM0: which way it runs (x, y), half its width, its length (less than 0: square ends, a house). Width 0: a plain fill. UV: which corner, and along a route how far on it starts
uniform float upp = 4.0;     // map units to a dot of the display
uniform float aa = 4.0;      // and to a real dot of the screen
uniform int pass = 1;        // 0: the dark edge under a road, 1: its colour, 2: a set colour (the route, or its edge)
uniform float edge = 1.5;    // how thick the dark edge is
uniform float least = 0.0;   // never thinner than this (half, in dots); 0: by what sort of road it is
uniform float from = -1.0;   // a route that far along is behind him: not drawn
uniform vec4 ink : source_color = vec4(0.24, 0.21, 0.16, 1.0);
uniform vec3 disc = vec3(0.0); // the round window it's seen through: its middle, and how big. 0: no window
varying vec2 at; varying flat vec4 q; uniform vec4 sheet = vec4(0.0, -58240.0, 135760.0, 108160.0); // the corners of the map: nothing is drawn past them
varying vec2 where; varying vec2 place;
void vertex() {
	q = vec4(CUSTOM0.z, CUSTOM0.w, COLOR.a, abs(UV.x) - 1.0);
	if (CUSTOM0.z > 0.0) {
		float code = COLOR.a * 8.0, hw = CUSTOM0.z, r;
		if (CUSTOM0.w > 0.0) hw = max(hw, (least > 0.0 ? least : max(0.55, 2.6 - code * 0.55)) * upp);
		q.x = hw + (pass == 1 ? 0.0 : edge * upp); r = q.x + aa;
		vec2 d = CUSTOM0.xy, n = vec2(-d.y, d.x); VERTEX += (d * sign(UV.x) + n * UV.y) * r;
		at = vec2(UV.x > 0.0 ? abs(CUSTOM0.w) + r : -r, UV.y * r);
	}
	place = VERTEX; where = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}
void fragment() {
	vec4 c = vec4(COLOR.rgb, 1.0);
	if (q.x > 0.0) {
		float d;
		if (q.y > 0.0) { d = length(vec2(at.x - clamp(at.x, 0.0, q.y), at.y)) - q.x; c.a = clamp(1.3 - max(q.z * 8.0 - 2.0, 0.0) * max(upp - 14.0, 0.0) * 0.02, q.z * 8.0 > 3.5 ? 0.0 : 0.35, 1.0); if (pass == 2) { c.a = 1.0; if (q.w + at.x < from) discard; } }
		else d = max(max(-at.x, at.x + q.y), abs(at.y) - q.x);
		if (pass != 1) c.rgb = ink.rgb; c.a *= clamp(0.5 - d / aa, 0.0, 1.0);
	}
	if (disc.z > 0.0) { float o = length(where - disc.xy); c.a *= clamp(0.5 + (disc.z - o) / fwidth(where.x + where.y), 0.0, 1.0); }
	if (any(lessThan(place, sheet.xy)) || any(greaterThan(place, sheet.zw))) discard;
	COLOR = c;
}
