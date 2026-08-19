using System.IO; // 需要添加这个
using System.Runtime.CompilerServices;
using System.Xml.Serialization.Configuration;
using BepInEx;
using BepInEx.Logging;

namespace PTBnv.Utils
{
    using static PositionHelper;

    public static class PluginLogger
    {
        private static ManualLogSource _log;

        // 初始化方法，在插件 Awake 中调用
        public static void Initialize(ManualLogSource logSource)
        {
            _log = logSource;
        }

        // 普通日志
        public static void LogInfo(
            string message,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            string fileName = DeleteRootPath(filePath);
            _log.LogInfo($"[{fileName}:{lineNumber}] {message}");
        }

        // 错误日志
        public static void LogError(
            string message,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            string fileName = DeleteRootPath(filePath);
            _log.LogError($"[{fileName}:{lineNumber}] {message}");
        }

        // 警告日志
        public static void LogWarning(
            string message,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            string fileName = DeleteRootPath(filePath);
            _log.LogWarning($"[{fileName}:{lineNumber}] {message}");
        }

        // 调试日志
        public static void LogDebug(
            string message,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            string fileName = DeleteRootPath(filePath);
            _log.LogDebug($"[{fileName}:{lineNumber}] {message}");
        }
    }
}
