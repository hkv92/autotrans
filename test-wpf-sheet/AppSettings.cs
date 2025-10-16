using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TestSheetApp
{
    public class AppSettings
    {
        [JsonPropertyName("jsonCredentialsPath")]
        public string JsonCredentialsPath { get; set; } = "";

        [JsonPropertyName("spreadsheetId")]
        public string SpreadsheetId { get; set; } = "";

        [JsonPropertyName("sheetName")]
        public string SheetName { get; set; } = "";

        [JsonPropertyName("hardwareId")]
        public string HardwareId { get; set; } = "";

        private static readonly string SettingsFilePath = "settings.json";

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    var json = File.ReadAllText(SettingsFilePath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    return settings ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading settings: {ex.Message}");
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
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving settings: {ex.Message}");
            }
        }
    }
}

