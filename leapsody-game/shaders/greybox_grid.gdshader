shader_type spatial;

uniform vec3 base_color : source_color = vec3(0.62);

varying vec3 world_position;
varying vec3 world_normal;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float grid_line(vec2 p) {
	vec2 g = abs(fract(p - 0.5) - 0.5) / fwidth(p);
	return 1.0 - min(min(g.x, g.y), 1.0);
}

void fragment() {
	vec3 n = abs(world_normal);
	vec2 p = n.y > 0.5 ? world_position.xz : (n.x > 0.5 ? world_position.zy : world_position.xy);
	float lines = max(grid_line(p) * 0.3, grid_line(p * 0.25) * 0.7);
	ALBEDO = mix(base_color, base_color * 0.55, lines);
	ROUGHNESS = 0.9;
}
