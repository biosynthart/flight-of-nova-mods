using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NovaExplorer
{
    /// <summary>
    /// Reflection helpers for finding object instances, dumping their state,
    /// and parsing/serializing field values. Useful from the Poke window,
    /// your own patches, and quick experiments.
    /// </summary>
    public static class Poke
    {
        public const BindingFlags AllInstances =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>Every type in every loaded assembly (game code, Unity, BepInEx, ...).</summary>
        public static IEnumerable<Type> AllTypes()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    // Partially-loadable assemblies still yield most of their types.
                    types = e.Types.Where(t => t != null).ToArray();
                }
                foreach (var t in types) yield return t;
            }
        }

        /// <summary>
        /// All loaded objects of type T — including inactive and DontDestroyOnLoad ones.
        /// (Unlike FindObjectOfType, this does not skip inactive/hidden objects.)
        /// </summary>
        public static List<T> FindAll<T>() where T : UnityEngine.Object
            => Resources.FindObjectsOfTypeAll<T>().ToList();

        /// <summary>Same as FindAll&lt;T&gt;() but takes a runtime Type (for search terms typed by a user).</summary>
        public static List<UnityEngine.Object> FindAll(Type type)
            => Resources.FindObjectsOfTypeAll(type).OfType<UnityEngine.Object>().ToList();

        /// <summary>Instance fields of a type, walking up the inheritance chain (includes private fields).</summary>
        public static List<FieldInfo> InstanceFields(Type type)
        {
            var fields = new List<FieldInfo>();
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                fields.AddRange(t.GetFields(AllInstances | BindingFlags.DeclaredOnly));
            return fields;
        }

        /// <summary>Short human-readable description: TypeName 'name' [scene].</summary>
        public static string Describe(UnityEngine.Object obj)
        {
            if (obj == null) return "null";
            string scene = "";
            try
            {
                Scene s = obj is GameObject go ? go.scene
                         : obj is Component comp ? comp.gameObject.scene
                         : default;
                if (s.IsValid()) scene = $" [{s.name}]";
            }
            catch { /* not every object belongs to a scene */ }
            return $"{obj.GetType().Name} '{obj.name}'{scene}";
        }

        /// <summary>Recursive field dump of an object (used by "Dump to log" and by patches).</summary>
        public static string Dump(object target, int maxDepth = 2)
        {
            var sb = new StringBuilder();
            DumpValue(sb, target, maxDepth, 0);
            return sb.ToString();
        }

        private static void DumpValue(StringBuilder sb, object value, int maxDepth, int depth)
        {
            if (value == null) { sb.Append("null"); return; }

            var type = value.GetType();
            if (depth >= maxDepth || IsLeaf(type))
            {
                sb.Append(FormatValue(value));
                return;
            }

            sb.Append(type.Name).Append(" {");
            bool first = true;
            foreach (var field in InstanceFields(type))
            {
                object fieldValue;
                try { fieldValue = field.GetValue(value); }
                catch (Exception e)
                {
                    sb.Append($"\n  {field.Name} <unreadable: {e.Message}>");
                    continue;
                }

                if (!first) sb.Append(',');
                first = false;
                sb.Append($"\n  {ShortTypeName(field.FieldType)} {field.Name} = ");
                DumpValue(sb, fieldValue, maxDepth, depth + 1);
            }
            sb.Append('}');
        }

        private static bool IsLeaf(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal))
                return true;
            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return false; // Unity objects have interesting fields — recurse into them
            if (type == typeof(Vector3) || type == typeof(Vector2) ||
                type == typeof(Quaternion) || type == typeof(Color))
                return true;
            if (type.IsArray || typeof(IList).IsAssignableFrom(type))
                return true; // don't walk collections element-by-element
            return false;
        }

        /// <summary>Single-value formatting used in dumps and the field list.</summary>
        public static string FormatValue(object value)
        {
            if (value == null) return "null";
            var type = value.GetType();

            if (value is string s)
                return s.Length <= 100 ? $"\"{s}\"" : $"\"{s.Substring(0, 100)}...\"";
            if (type.IsPrimitive || type.IsEnum || value is decimal)
                return value.ToString();
            if (value is Vector3 v) return $"({v.x:0.###}, {v.y:0.###}, {v.z:0.###})";
            if (value is Vector2 v2) return $"({v2.x:0.###}, {v2.y:0.###})";
            if (value is Quaternion q) return $"({q.x:0.###}, {q.y:0.###}, {q.z:0.###}, {q.w:0.###})";
            if (value is ICollection collection) return $"{ShortTypeName(type)}[{collection.Count}]";
            if (type.IsArray) return $"{ShortTypeName(type.GetElementType())}[{((Array)value).Length}]";

            var text = value.ToString();
            return text != null && text.Length <= 60 ? text : ShortTypeName(type);
        }

        /// <summary>Parse UI text into a value of the given field type (used when applying edits).</summary>
        public static object ParseValue(string text, Type type)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var target = Unwrap(type);

            if (target == typeof(string)) return text;
            if (target.IsEnum) return Enum.Parse(target, text.Trim(), ignoreCase: true);
            if (target == typeof(bool))
            {
                var s = text.Trim();
                if (bool.TryParse(s, out var b)) return b;
                if (s == "1") return true;
                if (s == "0") return false;
                throw new FormatException($"cannot read '{text}' as bool (use true/false or 1/0)");
            }
            if (target == typeof(Vector3))
            {
                var parts = text.Replace('(', ' ').Replace(')', ' ').Replace(',', ' ')
                                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 3 &&
                    float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                    float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                    float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z))
                    return new Vector3(x, y, z);
                throw new FormatException("Vector3 needs 3 numbers, e.g. '1, 2, 3'");
            }
            if (target.IsPrimitive || target == typeof(decimal) || target == typeof(DateTime))
                return Convert.ChangeType(text.Trim(), target, CultureInfo.InvariantCulture);

            throw new FormatException($"no parser for {ShortTypeName(target)} — change this field from a patch instead");
        }

        /// <summary>Unwrap Nullable&lt;T&gt; to its underlying type (any other type is returned as-is).</summary>
        public static Type Unwrap(Type type)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
                return type.GetGenericArguments()[0];
            return type;
        }

        public static string ShortTypeName(Type type)
        {
            if (type == null) return "?";
            if (type.IsGenericType)
            {
                var name = type.Name.Substring(0, type.Name.IndexOf('`'));
                var args = string.Join(", ", type.GetGenericArguments().Select(ShortTypeName));
                return $"{name}<{args}>";
            }
            return type.Name;
        }
    }
}