shader_type spatial;
#include "CoastalNoise.gdshaderinc"

varying vec3 pos;
varying float slope;

void vertex() {
    pos = VERTEX;
    slope = 1.0 - NORMAL.y;
}

void fragment() {
    float patches = coastal_noise(pos.xz / 63.0) + 0.4 * coastal_noise(pos.xz / 13.0);
    float grit = coastal_noise(pos.xz * 1.7);
    vec3 sand = mix(vec3(0.235, 0.205, 0.158), vec3(0.57, 0.51, 0.41), smoothstep(8.0, 48.0, UV.y));
    vec3 brush = mix(vec3(0.064, 0.112, 0.088), vec3(0.32, 0.34, 0.19), patches * 0.7);
    vec3 land = mix(sand, brush, smoothstep(220.0, 300.0, UV.y + patches * 120.0));
    float rock = smoothstep(0.024, 0.16, slope + 0.06 * patches + pos.y * 0.00036);
    land = mix(land, vec3(0.19, 0.195, 0.19) * (0.55 + patches), rock);
    float edge = UV.x + 0.6 * grit;
    vec3 gravel = mix(vec3(0.116, 0.125, 0.135), vec3(0.44, 0.4, 0.32), smoothstep(14.0, 15.0, edge));
    ALBEDO = mix(gravel, land, smoothstep(16.0, 19.0, edge)) * (0.8 + grit * 0.3 + patches * 0.12);
    ROUGHNESS = mix(0.43, 0.94, smoothstep(0.0, 48.0, UV.y));
}
