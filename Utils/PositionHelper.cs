using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace PTBnv.Utils
{
    internal static class PositionHelper
    {
        public static string rootPath = Path.GetDirectoryName(
            System.Reflection.Assembly.GetExecutingAssembly().Location
        );

        public static string DeleteRootPath(string path)
        {
            if (path.StartsWith(rootPath))
            {
                return path.Substring(rootPath.Length).TrimStart(Path.DirectorySeparatorChar);
            }
            return path;
        }

        public static (string path, int line) GetPosition(
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            string fileName = DeleteRootPath(filePath);
            return (fileName, lineNumber);
        }
    }

    internal class ExceptionWithPos : Exception
    {
        public ExceptionWithPos(
            string message,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0,
            Exception inner = null
        )
            : base($"[{filePath}:{lineNumber}] {message}", inner) { }
    }
}
