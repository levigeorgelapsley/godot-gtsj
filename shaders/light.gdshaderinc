// The light of the browser game, shared by every material: sky from above and ground from below, by which way a thing faces; its fog; and how a layer lies on the one under it.
// Everything in the world is in the browser game's units (7.5 to a metre) under one node scaled by 1 / 7.5, so its numbers can be copied over as they are.
global uniform vec3 g_sky; global uniform vec3 g_ground; global uniform vec4 g_fog; global uniform vec2 g_fog_at; global uniform float g_night; global uniform float g_time; global uniform vec3 g_sun; global uniform vec3 g_eye;
const float U = 7.5;
vec3 from_sky(vec3 nv, mat4 iv) { float y = (iv * vec4(nv, 0.0)).y; return mix(g_ground, g_sky, y * 0.5 + 0.5); }
vec4 mist(vec3 v) { return vec4(g_fog.rgb, smoothstep(g_fog_at.x, g_fog_at.y, -v.z * U)); }
float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
// nearer the eye without moving on the screen
vec3 lifted(vec3 v, float k) { return v * (1.0 - k); }
