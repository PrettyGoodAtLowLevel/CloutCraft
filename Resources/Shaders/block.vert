﻿//base rendering of the game
#version 460 core
layout(location = 0) in float aXPos; //short mapped to float
layout(location = 1) in float aYPos; //half precision mapped to float
layout(location = 2) in float aZPos; //short mapped to float
layout(location = 3) in vec2 aUV;
layout(location = 4) in uint aTexID;
layout(location = 5) in uint aNormal;
layout(location = 6) in int aLighting;

//output variables to frag shader
out vec2 TexCoords;
flat out uint TextureID;
flat out uint normalIndex;
out vec3 lightColor;
out float skyLight;

//positioning and transformations
uniform mat4 camMatrix;
uniform mat4 model;
uniform float uChunkSize = 16.0;



void main()
{
    //convert to normal vec3
    float x = (aXPos / 65535.0) * uChunkSize;
    float y = (aYPos / 65535.0) * uChunkSize;
    float z = (aZPos / 65535.0) * uChunkSize;
    vec3 aPos = vec3(x, y, z);

    //calculate screen position
    vec4 worldPos = model * vec4(aPos, 1.0);  
    gl_Position = camMatrix * worldPos;

    //lighting decode
    int L = int(aLighting);
    float lightR = ((L >> 0) & 0xF) / 15.0;
    float lightG = ((L >> 4) & 0xF) / 15.0;
    float lightB = ((L >> 8) & 0xF) / 15.0;
    float lightS = ((L >> 12) & 0xF) / 15.0;

    //upload attributes to frag shader
    TexCoords = aUV;
    TextureID = aTexID;
    normalIndex = aNormal;
    lightColor = vec3(lightR, lightG, lightB);
    skyLight = lightS;
}
