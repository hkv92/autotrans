using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TestSheetApp
{
    public class AppSettings
    {
        [JsonPropertyName("authMode")]
        public string AuthMode { get; set; } = "ServiceAccount";

        [JsonPropertyName("serviceAccountPath")]
        public string ServiceAccountPath { get; set; } = "";

        [JsonPropertyName("oauthClientSecretPath")]
        public string OAuthClientSecretPath { get; set; } = "";

        // Backward compatibility only - not saved anymore
        [JsonPropertyName("jsonCredentialsPath")]
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public string? JsonCredentialsPath { get; set; }

        [JsonPropertyName("spreadsheetId")]
        public string SpreadsheetId { get; set; } = "";

        [JsonPropertyName("sheetName")]
        public string SheetName { get; set; } = "";

        [JsonPropertyName("hardwareId")]
        public string HardwareId { get; set; } = "";

        private static string GetProjectRoot()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var parent1 = Directory.GetParent(baseDir);
            var parent2 = parent1?.Parent;
            var parent3 = parent2?.Parent;
            var parent4 = parent3?.Parent;
            return parent4?.FullName ?? baseDir;
        }

        private static readonly string SettingsFilePath = Path.Combine(
            GetProjectRoot(), 
            "settings.json");

        public static AppSettings Load()
        {
            try
            {
                Console.WriteLine($"📂 Loading settings from: {SettingsFilePath}");
                Console.WriteLine($"📂 File exists: {File.Exists(SettingsFilePath)}");
                
                if (File.Exists(SettingsFilePath))
                {
                    var json = File.ReadAllText(SettingsFilePath);
                    Console.WriteLine($"📄 Settings JSON length: {json.Length} chars");
                    
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    
                    if (settings != null)
                    {
                        Console.WriteLine($"✅ Loaded settings:");
                        Console.WriteLine($"   - AuthMode: {settings.AuthMode}");
                        Console.WriteLine($"   - ServiceAccountPath: {settings.ServiceAccountPath}");
                        Console.WriteLine($"   - OAuthClientSecretPath: {settings.OAuthClientSecretPath}");
                        Console.WriteLine($"   - SpreadsheetId: {settings.SpreadsheetId}");
                        Console.WriteLine($"   - SheetName: {settings.SheetName}");
                        Console.WriteLine($"   - HardwareId: {settings.HardwareId}");
                    }
                    
                    return settings ?? new AppSettings();
                }
                else
                {
                    Console.WriteLine("⚠️ Settings file not found, creating new settings");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error loading settings: {ex.Message}");
            }

            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                var json = JsonSerializer.Serialize(this, options);
                File.WriteAllText(SettingsFilePath, json);
                
                Console.WriteLine($"💾 Settings saved to: {SettingsFilePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error saving settings: {ex.Message}");
                Console.WriteLine($"   Path: {SettingsFilePath}");
            }
        }
    }
}

