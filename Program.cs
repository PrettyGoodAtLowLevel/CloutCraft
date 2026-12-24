using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using CloutCraft;

//create modern OpenGL context
var nativeSettings = new NativeWindowSettings()
{
    //default size
    ClientSize = new OpenTK.Mathematics.Vector2i(1920, 1080),
    Title = "CloutCraft 0.0.1",

    //newest version, supports bindless textures
    API = ContextAPI.OpenGL,
    APIVersion = new Version(4, 6),

    //default settings
    Profile = ContextProfile.Core,
    Flags = ContextFlags.Default,
};

using var game = new Game(nativeSettings);
game.Run();