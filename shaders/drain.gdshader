shader_type canvas_item;
// the life gone out of the picture, behind the big words and when the game is stopped
uniform sampler2D scr : hint_screen_texture, repeat_disable, filter_linear;
uniform float much = 0.0; uniform float dark = 0.5; uniform vec3 tint = vec3(0.86, 0.95, 0.90);
void fragment() {
	vec3 c = textureLod(scr, SCREEN_UV, 0.0).rgb; float g = dot(c, vec3(0.3, 0.59, 0.11)); vec2 o = SCREEN_UV - 0.5;
	vec3 d = mix(vec3(smoothstep(0.02, 0.95, g)) * tint, c, 0.10) * dark * (1.0 - dot(o, o) * 1.1); COLOR = vec4(mix(c, d, much), 1.0);
}
