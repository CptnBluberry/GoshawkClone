using System;
using System.IO;

namespace CBE_Speaker_Manager.Services;

public static class DotEnvLoader
{
    public static void Load()
    {
        var basePath = AppContext.BaseDirectory;
        var envPath = Path.Combine(basePath, ".env");
        
        if (!File.Exists(envPath))
        {
            // Try parent directory
            envPath = Path.Combine(Directory.GetParent(basePath)?.FullName ?? basePath, ".env");
        }
        
        if (File.Exists(envPath))
        {
            foreach (var line in File.ReadAllLines(envPath))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                    continue;
                
                var parts = trimmed.Split('=', 2);
                if (parts.Length == 2)
                {
                    var key = parts[0].Trim();
                    var value = parts[1].Trim().Trim('"', '\'');
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
        }
    }
}
