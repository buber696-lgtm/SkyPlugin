
using System.IO;
using System.Reflection;
using OpenKogama.Api;

namespace SkyPlugin;

public sealed class SkyPlugin : IPlugin
{
    private const string TexturesDir = "plugins/data/textures";

    public void Initialize(IServer server)
    {
        ApplyRealLifeSkyAndTextures(server);
    }

    public static void ApplyRealLifeSkyAndTextures(IServer server)
    {
        if (server is null)
            return;

        object? theme =
            GetProp(server, "Theme") ??
            GetProp(GetProp(server, "World"), "Theme");

        object? settings = GetProp(theme, "Settings") ?? theme;
        if (settings is not null)
        {
            TrySet(settings, "DayNightCycle", false);
            TrySet(settings, "Exposure", 1.28f);
            TrySet(settings, "Fog", true);
            TrySet(settings, "FogDensity", 0.0022f);
            TrySet(settings, "CloudsHeight", 340f);
            TrySet(settings, "CloudsRotationSpeed", 0.035f);
            TrySet(settings, "SunAltitude", 32f);
            TrySet(settings, "SunLongitude", 124f);
            TrySet(settings, "SunFlareBrightness", 1.85f);
            TrySet(settings, "SunLightIntensity", 3.2f);
            TrySet(settings, "SunLightContrast", 1.45f);
        }

        if (!Directory.Exists(TexturesDir))
            return;

        var pngFiles = Directory.GetFiles(TexturesDir, "*.png", SearchOption.TopDirectoryOnly);
        if (pngFiles.Length == 0)
            return;

        object? texturesTarget =
            GetProp(theme, "Textures") ??
            GetProp(server, "Bundles") ??
            GetProp(server, "Assets");

        if (texturesTarget is null)
            return;

        foreach (var file in pngFiles)
        {
            string key = Path.GetFileNameWithoutExtension(file);
            byte[] bytes = File.ReadAllBytes(file);
            TryInjectTexture(texturesTarget, key, file, bytes);
        }
    }

    private static void TryInjectTexture(object target, string key, string path, byte[] bytes)
    {
        var type = target.GetType();

        foreach (var methodName in new[] { "AddBytes", "AddFile", "SetTexture", "Add" })
        {
            var method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (method is null)
                continue;

            var pars = method.GetParameters();
            try
            {
                if (pars.Length == 2 && pars[0].ParameterType == typeof(string) && pars[1].ParameterType == typeof(byte[]))
                {
                    method.Invoke(target, new object[] { key, bytes });
                    return;
                }
                if (pars.Length == 2 && pars[0].ParameterType == typeof(string) && pars[1].ParameterType == typeof(string))
                {
                    method.Invoke(target, new object[] { key, path });
                    return;
                }
            }
            catch
            {
            }
        }
    }

    private static object? GetProp(object? target, string name) =>
        target?.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)?.GetValue(target);

    private static void TrySet(object target, string name, object value)
    {
        var prop = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        if (prop is null || !prop.CanWrite)
            return;

        try
        {
            var converted = Convert.ChangeType(value, Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType);
            prop.SetValue(target, converted);
        }
        catch
        {
        }
    }
}
