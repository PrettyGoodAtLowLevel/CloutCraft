#version 460 core
#extension GL_ARB_bindless_texture : require

in vec2 TexCoords;
in vec3 FragPos;
in flat int TextureID;
out vec4 FragColor;

//all textures on GPU
layout(std430, binding = 2) readonly buffer TextureBuffer
{
	sampler2D textures[];
};

void main()
{
    vec4 texColor = texture(textures[TextureID], TexCoords);
    if (texColor.a <= 0.01) discard;
    vec3 litColor = texColor.rgb;

    FragColor = vec4(litColor, texColor.a);
}