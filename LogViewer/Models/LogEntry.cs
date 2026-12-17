using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LogViewer.Models
{
    public enum LogLevel
    {
        TRACE,
        DEBUG,
        INF,
        WRN,
        ERR,
        FATAL
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; } = string.Empty;
        public string FullText { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;

        // Example log line: [2025-05-16 00:44:03 INF] Request starting HTTP/1.1 GET http://68.221.168.39/.env - null null
        private static readonly Regex LinePattern = new Regex(@"\[([\d-]+ [\d:]+) (\w+)\] (.+)", RegexOptions.Compiled);

        // Serilog's three-letter levels ({Level:u3}) and full level names, mapped to the viewer's levels
        private static readonly Dictionary<string, LogLevel> LevelAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["VRB"] = LogLevel.TRACE, ["TRC"] = LogLevel.TRACE, ["VERBOSE"] = LogLevel.TRACE, ["TRACE"] = LogLevel.TRACE,
            ["DBG"] = LogLevel.DEBUG, ["DEBUG"] = LogLevel.DEBUG,
            ["INF"] = LogLevel.INF, ["INFO"] = LogLevel.INF, ["INFORMATION"] = LogLevel.INF,
            ["WRN"] = LogLevel.WRN, ["WARN"] = LogLevel.WRN, ["WARNING"] = LogLevel.WRN,
            ["ERR"] = LogLevel.ERR, ["ERROR"] = LogLevel.ERR,
            ["FTL"] = LogLevel.FATAL, ["FATAL"] = LogLevel.FATAL, ["CRT"] = LogLevel.FATAL, ["CRITICAL"] = LogLevel.FATAL
        };

        public static LogEntry? ParseLogLine(string line, string fileName)
        {
            var match = LinePattern.Match(line);

            if (!match.Success) return null;

            if (!DateTime.TryParse(match.Groups[1].Value, out var timestamp)) return null;
            var levelStr = match.Groups[2].Value;
            var message = match.Groups[3].Value;

            if (!LevelAliases.TryGetValue(levelStr, out var level))
            {
                level = LogLevel.INF; // Default to INFO if level is unknown
            }

            return new LogEntry
            {
                Timestamp = timestamp,
                Level = level,
                Message = message,
                FullText = line,
                FileName = fileName
            };
        }
    }
} 