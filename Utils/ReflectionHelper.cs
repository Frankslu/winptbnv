using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace PTBnv.Utils
{
    public static class ReflectionHelper
    {
        public static Type TypeByName(this string typeName)
        {
            return AccessTools.TypeByName(typeName)
                ?? throw new ExceptionWithPos($"Type not found: {typeName}");
        }

        public static (object obj, FieldInfo field) Field(
            this object obj,
            string fieldName,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            var type = obj as Type ?? obj.GetType();
            var field =
                AccessTools.Field(type, fieldName)
                ?? throw new ExceptionWithPos(
                    $"Field '{fieldName}' not found in type '{type.FullName}'",
                    filePath,
                    lineNumber
                );
            return (obj, field);
        }

        public static FieldInfo Field(
            this Type type,
            string fieldName,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            return AccessTools.Field(type, fieldName)
                ?? throw new ExceptionWithPos(
                    $"Field '{fieldName}' not found in type '{type.FullName}'",
                    filePath,
                    lineNumber
                );
        }

        public static object Get(
            this (object obj, FieldInfo field) self,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            return self.field.GetValue(self.obj)
                ?? throw new ExceptionWithPos(
                    $"Field '{self.field.Name}' value is null",
                    filePath,
                    lineNumber
                );
        }

        public static T Get<T>(
            this (object obj, FieldInfo field) self,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            var res =
                self.field.GetValue(self.obj)
                ?? throw new ExceptionWithPos(
                    $"Field '{self.field.Name}' value is null",
                    filePath,
                    lineNumber
                );
            return (T)res;
        }

        public static void Set(
            this (object obj, FieldInfo field) self,
            object value,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            self.field.SetValue(self.obj, value);
        }

        public static MethodInfo Method(
            this object obj,
            string methodName,
            Type[] parameters = null,
            Type[] generics = null,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            var type = obj.GetType();
            return AccessTools.Method(type, methodName, parameters, generics)
                ?? throw new ExceptionWithPos(
                    $"Method '{methodName}' not found in type '{type.FullName}'",
                    filePath,
                    lineNumber
                );
        }

        public static MethodInfo Method(
            this Type type,
            string methodName,
            Type[] parameters = null,
            Type[] generics = null,
            [CallerFilePath] string filePath = "",
            [CallerLineNumber] int lineNumber = 0
        )
        {
            return AccessTools.Method(type, methodName, parameters, generics)
                ?? throw new ExceptionWithPos(
                    $"Method '{methodName}' not found in type '{type.FullName}'",
                    filePath,
                    lineNumber
                );
        }
    }
}
