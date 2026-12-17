using LogViewer.Models;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace LogViewer.Services
{
    public class AdminService
    {
        private readonly IConfiguration _configuration;
        private readonly string _configFilePath;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AdminService(IConfiguration configuration, IWebHostEnvironment webHostEnvironment)
        {
            _configuration = configuration;
            _webHostEnvironment = webHostEnvironment;
            _configFilePath = Path.Combine(_webHostEnvironment.ContentRootPath, "config", "logfolders.json");
            
            // Create config directory if it doesn't exist
            var configDir = Path.GetDirectoryName(_configFilePath);
            if (!Directory.Exists(configDir))
            {
                Directory.CreateDirectory(configDir!);
            }

            // Create config file if it doesn't exist
            if (!File.Exists(_configFilePath))
            {
                SaveLogFolders(GetLogFoldersFromAppSettings());
            }
        }

        public AdminConfig GetAdminConfig()
        {
            return _configuration.GetSection("AdminCredentials").Get<AdminConfig>() ?? new AdminConfig();
        }

        public bool ValidateLogin(string username, string password)
        {
            var adminConfig = GetAdminConfig();
            if (string.IsNullOrEmpty(adminConfig.Username) || string.IsNullOrEmpty(adminConfig.Password))
            {
                return false;
            }
            return username == adminConfig.Username && password == adminConfig.Password;
        }

        private List<LogFolderConfig> GetLogFoldersFromAppSettings()
        {
            return _configuration.GetSection("LogFolders").Get<List<LogFolderConfig>>() ?? 
                new List<LogFolderConfig>();
        }

        public const string DefaultLogRoot = "/logs";

        /// <summary>
        /// Root folder for all logs: config key "LogRoot" (env var LogRoot), default /logs.
        /// Only folders inside it can be viewed or added, and every subfolder of it is listed automatically.
        /// </summary>
        public string LogRoot
        {
            get
            {
                var root = _configuration["LogRoot"];
                return Path.GetFullPath(string.IsNullOrWhiteSpace(root) ? DefaultLogRoot : root);
            }
        }

        public bool IsInsideLogRoot(string path)
        {
            var root = LogRoot;
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
            {
                return false;
            }

            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            var trimmedRoot = Path.TrimEndingDirectorySeparator(root);
            return full.Equals(trimmedRoot, comparison)
                || full.StartsWith(trimmedRoot + Path.DirectorySeparatorChar, comparison);
        }

        /// <summary>Returns the configured folder whose Path is exactly <paramref name="path"/>, or null.</summary>
        public LogFolderConfig? FindLogFolder(string? path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            return GetLogFolders().FirstOrDefault(f => f.Path == path);
        }

        public List<LogFolderConfig> GetLogFolders()
        {
            var folders = GetSavedLogFolders()
                .Where(f => IsInsideLogRoot(f.Path))
                .ToList();

            var root = LogRoot;
            if (Directory.Exists(root))
            {
                var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                foreach (var dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    if (!folders.Any(f => Path.IsPathRooted(f.Path) &&
                            Path.TrimEndingDirectorySeparator(Path.GetFullPath(f.Path)).Equals(dir, comparison)))
                    {
                        folders.Add(new LogFolderConfig
                        {
                            Name = Path.GetFileName(dir),
                            Path = dir,
                            IsAutoDiscovered = true
                        });
                    }
                }
            }

            return folders;
        }

        private List<LogFolderConfig> GetSavedLogFolders()
        {
            if (!File.Exists(_configFilePath))
            {
                return GetLogFoldersFromAppSettings();
            }

            try
            {
                var json = File.ReadAllText(_configFilePath);
                var folders = JsonSerializer.Deserialize<List<LogFolderConfig>>(json);
                return folders ?? new List<LogFolderConfig>();
            }
            catch
            {
                // If there's an error reading the config file, fallback to appsettings
                return GetLogFoldersFromAppSettings();
            }
        }

        public void SaveLogFolders(List<LogFolderConfig> folders)
        {
            var json = JsonSerializer.Serialize(folders, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            
            File.WriteAllText(_configFilePath, json);
        }

        /// <summary>Adds a folder. Returns an error message, or null on success.</summary>
        public string? AddLogFolder(string name, string path)
        {
            if (!IsInsideLogRoot(path))
            {
                return $"The folder must be an absolute path inside {LogRoot}.";
            }

            var folders = GetSavedLogFolders();
            
            // Check if a folder with the same name already exists
            if (folders.Any(f => f.Name == name))
            {
                return "A folder with this name already exists.";
            }

            folders.Add(new LogFolderConfig { Name = name, Path = path });
            SaveLogFolders(folders);
            return null;
        }

        public void RemoveLogFolder(string name)
        {
            var folders = GetSavedLogFolders();
            folders.RemoveAll(f => f.Name == name);
            SaveLogFolders(folders);
        }
    }
} 