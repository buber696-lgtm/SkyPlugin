using System;
using System.IO;
using System.Linq;
using System.Reflection;
using OpenKogama.Api;

namespace SkyPlugin;

public sealed class SkyPlugin : IPlugin
{
    private const string TexturesDir = "plugins/data/textures";

    public void Load(IServer server)
    {
        if (server is null)
            return;

        Log($"[SkyPlugin] Start. Server type: {server.GetType().FullName}");
        LogMembers("Server", server);

        object? theme =
            GetProp(server, "Theme") ??
            GetProp(GetProp(server, "World"), "Theme");

        Log($"[SkyPlugin] Theme found: {theme?.GetType().FullName ?? "NULL"}");
        if (theme is not null)
            LogMembers("Theme", theme);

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

        string fullDir = Path.GetFullPath(TexturesDir);
        Log($"[SkyPlugin] Checking textures dir: {fullDir} (exists={Directory.Exists(fullDir)})");

        if (!Directory.Exists(fullDir))
        {
            Directory.CreateDirectory(fullDir);
            Log("[SkyPlugin] Created textures folder. Put .png files there and restart.");
            return;
        }

        var pngFiles = Directory.GetFiles(fullDir, "*.png", SearchOption.TopDirectoryOnly);
        Log($"[SkyPlugin] PNG count: {pngFiles.Length}");
        if (pngFiles.Length == 0)
            return;

        object? texturesTarget =
            GetProp(theme, "Textures") ??
            GetProp(server, "Bundles") ??
            GetProp(server, "Assets");

        Log($"[SkyPlugin] TexturesTarget: {texturesTarget?.GetType().FullName ?? "NULL"}");
        if (texturesTarget is not null)
            LogMembers("TexturesTarget", texturesTarget);

        foreach (var file in pngFiles)
        {
            string key = Path.GetFileNameWithoutExtension(file);
            byte[] bytes = File.ReadAllBytes(file);
            bool ok = texturesTarget is not null && TryInjectTexture(texturesTarget, key, file, bytes);
            Log($"[SkyPlugin] Texture '{key}' ({bytes.Length} B) -> injected={ok}");
        }
    }

    private static bool TryInjectTexture(object target, string key, string path, byte[] bytes)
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
                    return true;
                }
                if (pars.Length == 2 && pars[0].ParameterType == typeof(string) && pars[1].ParameterType == typeof(string))
                {
                    method.Invoke(target, new object[] { key, path });
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log($"[SkyPlugin] {methodName} failed for '{key}': {ex.GetBaseException().Message}");
            }
        }
        return false;
    }

    private static void LogMembers(string label, object obj)
    {
        var props = obj.GetType()
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Select(p => p.Name);
        var methods = obj.GetType()
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Select(m => m.Name)
            .Distinct();

        Log($"[SkyPlugin] {label} props: {string.Join(", ", props)}");
        Log($"[SkyPlugin] {label} methods: {string.Join(", ", methods)}");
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
            Log($"[SkyPlugin] Set {name} = {converted}");
        }
        catch (Exception ex)
        {
            Log($"[SkyPlugin] Failed set {name}: {ex.GetBaseException().Message}");
        }
    }

    private static void Log(string message) => Console.WriteLine(message);
}
