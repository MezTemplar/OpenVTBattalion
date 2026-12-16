shader_type sky;
#include "CoastalNoise.gdshaderinc"

void sky() {
    vec2 p = EYEDIR.xz / max(EYEDIR.y + 0.09, 0.05);
    float clouds = 0.55 * coastal_noise(p) + 0.28 * coastal_noise(p * 3.2) + 0.17 * coastal_noise(p * 11.0);
    vec3 storm = mix(vec3(0.033, 0.045, 0.065), vec3(0.29, 0.33, 0.37), smoothstep(0.23, 0.84, clouds));
    COLOR = mix(vec3(0.34, 0.4, 0.46), storm, smoothstep(0.0, 0.36, EYEDIR.y));
}
