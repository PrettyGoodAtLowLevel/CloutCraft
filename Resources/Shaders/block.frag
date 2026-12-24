﻿//base rendering of game
#version 460 core
#extension GL_ARB_bindless_texture : require

//inputs
in vec2 TexCoords;
in vec3 FragPos;
flat in uint normalIndex;

//texture id coming from vertex shader
flat in uint TextureID;

//output fragment color
out vec4 FragColor;

//all textures on GPU
layout(std430, binding = 0) readonly buffer TextureBuffer
{
	sampler2D textures[];
};

//normal based lighting values, btm, top, frnt, bck, rght, lft
const float FACE_LIGHT[6] = float[6](0.60, 1.00, 0.78, 0.78, 0.72, 0.72);

void main()
{
    //sample texture
    vec4 texColor = texture(textures[TextureID], TexCoords);
    float normalColor = FACE_LIGHT[normalIndex];

    if(texColor.a < 0.01) discard; //skip fully transparent   

    texColor *= normalColor;
    FragColor = vec4(texColor.xyz, texColor.a);
}
