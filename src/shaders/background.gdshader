shader_type canvas_item;

void fragment() {
	vec4 color = texture(TEXTURE, UV + vec2(0.1 * TIME, 0.05 * TIME));
	COLOR = color;
}