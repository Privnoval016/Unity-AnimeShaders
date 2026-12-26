using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using AnimeShaders.EditorTools;
using UnityEditor;
using UnityEngine;

namespace AnimeShaders.Tests
{
    /** <summary>Reads the pack's shader sources and name tables, wherever the pack is placed.</summary> */
    public static class PackSources
    {
        #region Private Fields

        private static readonly Regex Include = new("#include\\s+\"([^\"]+\\.hlsl)\"");
        private static readonly Regex Declaration = new("^\\s*(?:half|float|int|uint)\\d?\\s+(_\\w+)\\s*;", RegexOptions.Multiline);
        private static readonly Regex Texture = new("TEXTURE2D\\((_\\w+)\\)");
        private static readonly Regex GroupStart = new("^#if defined\\((ANIME_GROUP_\\w+)\\)$");
        private static readonly Regex GroupDefine = new("#define (ANIME_GROUP_\\w+)");

        #endregion

        #region Public API

        /** <summary>The text of a shader's source file.</summary> */
        public static string ShaderText(Shader shader)
        {
            return File.ReadAllText(AssetDatabase.GetAssetPath(shader));
        }

        /** <summary>The folder holding the pack's includes, wherever in the shaders folder <paramref name="shader" /> is.</summary> */
        public static string IncludesFolder(Shader shader)
        {
            return Path.Combine(ShaderDefaults.PackShadersFolder(), "Includes");
        }

        /** <summary>The path of an include by file name, wherever it sits under the includes folder.</summary> */
        public static string IncludePath(Shader shader, string file)
        {
            return Directory.GetFiles(IncludesFolder(shader), file, SearchOption.AllDirectories).Single();
        }

        /** <summary>Every include file under the includes folder.</summary> */
        public static string[] AllIncludes(Shader shader)
        {
            return Directory.GetFiles(IncludesFolder(shader), "*.hlsl", SearchOption.AllDirectories);
        }

        /** <summary>The text of an include by file name.</summary> */
        public static string IncludeText(Shader shader, string file)
        {
            return File.ReadAllText(IncludePath(shader, file));
        }

        /** <summary>Every include file (by name) <paramref name="file" /> reaches through its includes, itself included, following each include's path from the file that names it.</summary> */
        public static HashSet<string> Reached(Shader shader, string file)
        {
            var reached = new HashSet<string>();
            var waiting = new Stack<string>();
            waiting.Push(Path.GetFullPath(IncludePath(shader, file)));
            while (waiting.Count > 0)
            {
                string path = waiting.Pop();
                if (!reached.Add(Path.GetFileName(path)) || !File.Exists(path))
                    continue;
                foreach (Match match in Include.Matches(File.ReadAllText(path)))
                {
                    string named = match.Groups[1].Value;
                    if (!named.StartsWith("Packages/"))
                        waiting.Push(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, named)));
                }
            }
            return reached;
        }

        /** <summary>The includes each pass of a shader file names (the core's, relative), in pass order.</summary> */
        public static List<string> PassIncludes(string shaderText)
        {
            return Include.Matches(shaderText).Cast<Match>().Select(match => match.Groups[1].Value)
                .Where(value => !value.StartsWith("Packages/")).Select(Path.GetFileName).ToList();
        }

        /** <summary>The variables declared in the constant buffer <paramref name="buffer" /> of <paramref name="text" />.</summary> */
        public static HashSet<string> BufferNames(string text, string buffer)
        {
            int start = text.IndexOf("CBUFFER_START(" + buffer + ")", StringComparison.Ordinal);
            int end = text.IndexOf("CBUFFER_END", start, StringComparison.Ordinal);
            string block = text.Substring(start, end - start);
            return new HashSet<string>(Declaration.Matches(block).Cast<Match>().Select(match => match.Groups[1].Value));
        }

        /** <summary>The statements in the constant buffer <paramref name="buffer" /> of <paramref name="text" /> that <see cref="BufferNames" /> does not read (a type it doesn't know): none, or a name could drift unseen.</summary> */
        public static List<string> UnreadStatements(string text, string buffer)
        {
            int start = text.IndexOf("CBUFFER_START(" + buffer + ")", StringComparison.Ordinal);
            int end = text.IndexOf("CBUFFER_END", start, StringComparison.Ordinal);
            string block = text.Substring(start, end - start);
            return block.Split('\n').Select(line => line.Trim())
                .Where(line => line.EndsWith(";") && !line.StartsWith("//") && !Declaration.IsMatch(line)).ToList();
        }

        /** <summary>The first capture of <paramref name="pattern" /> in <paramref name="text" />, or null.</summary> */
        public static string Capture(string text, string pattern)
        {
            Match match = Regex.Match(text, pattern);
            return match.Success ? match.Groups[1].Value : null;
        }

        /** <summary>The variables of the constant buffer <paramref name="buffer" /> by feature group: the core under "", each group under its define (ANIME_GROUP_...).</summary> */
        public static Dictionary<string, HashSet<string>> BufferGroups(string text, string buffer)
        {
            int start = text.IndexOf("CBUFFER_START(" + buffer + ")", StringComparison.Ordinal);
            int end = text.IndexOf("CBUFFER_END", start, StringComparison.Ordinal);
            var groups = new Dictionary<string, HashSet<string>> { [string.Empty] = new() };
            string current = string.Empty;
            foreach (string raw in text.Substring(start, end - start).Split('\n'))
            {
                string line = raw.Trim();
                Match group = GroupStart.Match(line);
                if (group.Success)
                {
                    current = group.Groups[1].Value;
                    groups[current] = new HashSet<string>();
                    continue;
                }
                if (line.StartsWith("#endif"))
                {
                    current = string.Empty;
                    continue;
                }
                Match declared = Declaration.Match(raw);
                if (declared.Success)
                    groups[current].Add(declared.Groups[1].Value);
            }
            return groups;
        }

        /** <summary>The feature groups a shader file defines in its HLSLINCLUDE.</summary> */
        public static HashSet<string> ShaderGroups(string shaderText)
        {
            return new HashSet<string>(GroupDefine.Matches(shaderText).Cast<Match>().Select(match => match.Groups[1].Value));
        }

        /** <summary>Every texture declared in any include.</summary> */
        public static HashSet<string> AllTextureNames(Shader shader)
        {
            var names = new HashSet<string>();
            foreach (string path in AllIncludes(shader))
                names.UnionWith(TextureNames(File.ReadAllText(path)));
            return names;
        }

        /** <summary>The textures declared in <paramref name="text" />.</summary> */
        public static HashSet<string> TextureNames(string text)
        {
            return new HashSet<string>(Texture.Matches(text).Cast<Match>().Select(match => match.Groups[1].Value));
        }

        /** <summary>The values of the public string constants of a nested name table.</summary> */
        public static HashSet<string> NameTable(Type table)
        {
            return new HashSet<string>(table.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue()));
        }

        #endregion
    }
}
