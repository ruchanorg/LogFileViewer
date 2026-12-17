using System.Text.Json.Serialization;

namespace LogViewer.Models
{
    public class LogFolderConfig
    {
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;

        /// <summary>True for folders found automatically under LogRoot; these are not saved to logfolders.json.</summary>
        [JsonIgnore]
        public bool IsAutoDiscovered { get; set; }
    }

    public class AdminConfig
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
} 