using System;
using System.IO;
using System.Text.Json;
using KeyPunchActivator.App.Models;

namespace KeyPunchActivator.App.Services
{
    public class ConfigService
    {
        private readonly string _configPath;
        private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

        public ConfigService()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var folder = Path.Combine(appData, "KeyPunchActivator");
            Directory.CreateDirectory(folder);
            _configPath = Path.Combine(folder, "config.json");
        }

        public AppConfig Load()
        {
            if (!File.Exists(_configPath))
            {
                return new AppConfig();
            }

            try
            {
                var json = File.ReadAllText(_configPath);
                var config = JsonSerializer.Deserialize<AppConfig>(json, _jsonOptions);
                return config ?? new AppConfig();
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void Save(AppConfig config)
        {
            var json = JsonSerializer.Serialize(config, _jsonOptions);
            File.WriteAllText(_configPath, json);
        }
    }
}

