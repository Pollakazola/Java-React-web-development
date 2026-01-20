using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;

namespace ControllerMouseClamp.Config
{
    public class Settings
    {
        public int RadiusPx { get; set; } = 250;
        public double Sensitivity { get; set; } = 25.0;
        public double Deadzone { get; set; } = 0.15;
        public bool UseCubicCurve { get; set; } = true;
        public int UpdateHz { get; set; } = 500;
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Keys HotkeyToggle { get; set; } = Keys.F8;
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Keys HotkeyEmergency { get; set; } = Keys.F12;

        private const string FILENAME = "settings.json";

        public static Settings LoadOrCreate()
        {
            if (File.Exists(FILENAME))
            {
                try
                {
                    var json = File.ReadAllText(FILENAME);
                    var s = JsonSerializer.Deserialize<Settings>(json);
                    if (s != null) return s;
                }
                catch { /* ignore and fall back to create */ }
            }

            var def = new Settings();
            var opt = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(FILENAME, JsonSerializer.Serialize(def, opt));
            return def;
        }
    }
}

