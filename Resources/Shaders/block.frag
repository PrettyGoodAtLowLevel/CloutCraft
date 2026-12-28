﻿//base rendering of game
#version 460 core
#extension GL_ARB_bindless_texture : require

//inputs
in vec2 TexCoords;
in vec3 FragPos;
flat in uint normalIndex;
in vec3 lightColor;
in float skyLight;

//texture id coming from vertex shader
flat in uint TextureID;

//output fragment color
out vec4 FragColor;

//all textures on GPU
layout(std430, binding = 0) readonly buffer TextureBuffer
{
	sampler2D textures[];
};
uniform vec3 skyColor = vec3(0.35f, 0.55f, 0.7f);

//normal based lighting values, btm, top, frnt, bck, rght, lft
const float FACE_LIGHT[6] = float[6](0.60, 1.00, 0.78, 0.78, 0.72, 0.72);

void main()
{
    vec4 texColor = texture(textures[TextureID], TexCoords);

    if(texColor.a < 0.1) discard;

    //lighting
    vec3 skyLighting = pow(skyLight,2.0) * skyColor;
    vec3 blockLighting = pow(lightColor, vec3(2.0)) * 2.0;
    vec3 lightFinal = max(blockLighting, skyLighting);

    //face lighting
    lightFinal *= FACE_LIGHT[normalIndex];

    //ambient
    vec3 ambient = vec3(0.02);
    vec3 litColor = texColor.rgb * (lightFinal + ambient);

    FragColor = vec4(litColor, texColor.a);
}
