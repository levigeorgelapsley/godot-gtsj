shader_type sky;
uniform samplerCube day : filter_linear; uniform samplerCube night : filter_linear; global uniform float g_night;
void sky() { COLOR = mix(texture(day, EYEDIR).rgb, texture(night, EYEDIR).rgb, g_night); }
