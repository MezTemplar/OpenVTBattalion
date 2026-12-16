shader_type spatial;
#include "CoastalNoise.gdshaderinc"
varying vec2 p;

void vertex() {
    p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
    float x = p.x;
    float depth = p.y - (1184.0 + 0.00012 * x * x + 25.0 * sin(x / 154.0) + 10.0 * sin(x / 58.0));
    float chop = coastal_noise(p * vec2(0.066, 0.26) + TIME * vec2(0.15, 0.55));
    float swell = sin(depth * 0.32 + TIME * 1.55 + 3.0 * coastal_noise(p / 34.0) + chop);
    float foam = smoothstep(0.94, 1.4, swell + chop) * (1.0 - smoothstep(20.0, 125.0, depth));
    vec3 water = mix(vec3(0.09, 0.23, 0.24), vec3(0.034, 0.082, 0.115), smoothstep(0.0, 150.0, depth));
    ALBEDO = mix(water + chop * 0.075, vec3(0.7, 0.8, 0.81), max(foam, 1.0 - smoothstep(1.0, 7.0, depth)));
    ROUGHNESS = 0.36;
}
