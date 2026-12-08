using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Shared helper that resolves VGC's writable config directory and Settings.json path
/// consistently across FirstLaunch and SampleScene.
/// </summary>
public static class VgcConfigPath
{
    public const string SettingsFileName = "Settings.json";

    private static string _cachedWritablePath;

    public static string ResolveWritableApplicationPath()
    {
        if (!string.IsNullOrEmpty(_cachedWritablePath))
        {
            return _cachedWritablePath;
        }

        try
        {
            string candidate = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string probeFile = Path.Combine(candidate, ".vgc_write_probe.tmp");
            File.WriteAllText(probeFile, "ok");
            File.Delete(probeFile);
            _cachedWritablePath = candidate;
            return _cachedWritablePath;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC] Application directory is read-only ({ex.Message}). Using persistentDataPath: {Application.persistentDataPath}");
            _cachedWritablePath = Application.persistentDataPath;
            return _cachedWritablePath;
        }
    }

    public static string GetSettingsFilePath(string overrideBaseDir = null)
    {
        string baseDir = !string.IsNullOrEmpty(overrideBaseDir)
            ? overrideBaseDir
            : ResolveWritableApplicationPath();

        return Path.Combine(baseDir, SettingsFileName);
    }

    public static bool SettingsFileExists(string overrideBaseDir = null)
    {
        return File.Exists(GetSettingsFilePath(overrideBaseDir));
    }
}
