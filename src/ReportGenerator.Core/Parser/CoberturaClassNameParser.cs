using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Palmmedia.ReportGenerator.Core.Common;

namespace Palmmedia.ReportGenerator.Core.Parser
{
    /// <summary>
    /// Parses class names and extracts generic type information.
    /// </summary>
    internal static class CoberturaClassNameParser
    {
        /// <summary>
        /// Regex to clean class names from compiler generated parts.
        /// </summary>
        private static readonly Regex CleanupRegex = new Regex(".<.*>\\w_?_?\\w*\\d*", RegexOptions.Compiled);

        /// <summary>
        /// Regex to analyze if a class name represents a generic class.
        /// </summary>
        private static readonly Regex GenericClassRegex = new Regex("(?<ClassName>.+)(?<GenericTypes><.+>)$", RegexOptions.Compiled);

        /// <summary>
        /// Parses the class name and extracts generic type information.
        /// </summary>
        /// <param name="rawName">The raw/full name.</param>
        /// <param name="rawMode">Indicates whether class names are interpreted (false) or not (true).</param>
        /// <returns>The parser result.</returns>
        public static CoberturaClassNameParserResult ParseClassName(string rawName, bool rawMode)
        {
            if (rawName == null)
            {
                throw new ArgumentNullException(nameof(rawName));
            }

            if (rawMode)
            {
                return new CoberturaClassNameParserResult(rawName, rawName, rawName, true);
            }

            int nestedClassSeparatorIndex = rawName.IndexOf('/');

            if (nestedClassSeparatorIndex > -1)
            {
                string className = rawName.Substring(0, nestedClassSeparatorIndex);
                return new CoberturaClassNameParserResult(className, className, rawName, IncludeClass(className));
            }

            if (rawName.Contains("<"))
            {
                string cleanedClassName = CleanupRegex.Replace(rawName, string.Empty);

                if (cleanedClassName.Equals(rawName))
                {
                    return new CoberturaClassNameParserResult(rawName, rawName, rawName, IncludeClass(rawName));
                }

                var match = GenericClassRegex.Match(cleanedClassName);

                if (match.Success)
                {
                    return new CoberturaClassNameParserResult(
                        match.Groups["ClassName"].Value,
                        match.Groups["ClassName"].Value + match.Groups["GenericTypes"].Value,
                        rawName,
                        IncludeClass(match.Groups["ClassName"].Value));
                }
                else
                {
                    return new CoberturaClassNameParserResult(
                        cleanedClassName,
                        cleanedClassName,
                        rawName,
                        IncludeClass(cleanedClassName));
                }
            }

            return new CoberturaClassNameParserResult(rawName, rawName, rawName, IncludeClass(rawName));
        }

        /// <summary>
        /// Parses the names of all classes of an assembly.
        /// Compiler generated classes with generic types (e.g. 'Class.&lt;Method&gt;d__1&lt;T1, T2&gt;') are assigned to the class they belong to.
        /// Their name ends with the generic types of the class followed by the generic types of the method.
        /// Therefore the names of the other classes are required to find the class.
        /// If several classes match (e.g. 'Class' and 'Class&lt;T1&gt;'), the class with the most generic types is used.
        /// </summary>
        /// <param name="rawNames">The raw/full names.</param>
        /// <param name="rawMode">Indicates whether class names are interpreted (false) or not (true).</param>
        /// <returns>The parser results (one result per raw name in the same order).</returns>
        public static CoberturaClassNameParserResult[] ParseClassNames(IEnumerable<string> rawNames, bool rawMode)
        {
            if (rawNames == null)
            {
                throw new ArgumentNullException(nameof(rawNames));
            }

            var results = rawNames
                .Select(n => ParseClassName(n, rawMode))
                .ToArray();

            // The display name only differs from the name, if a compiler generated class has generic types
            var compilerGeneratedClassesByName = results
                .Where(r => !r.Name.Equals(r.DisplayName))
                .Distinct()
                .GroupBy(r => r.Name)
                .ToArray();

            if (compilerGeneratedClassesByName.Length == 0)
            {
                return results;
            }

            var classesByName = results
                .Where(r => r.Name.Equals(r.DisplayName))
                .DistinctBy(r => r.Name)
                .ToDictionary(r => r.Name);

            var declaringClasses = new Dictionary<CoberturaClassNameParserResult, CoberturaClassNameParserResult>();

            foreach (var compilerGeneratedClasses in compilerGeneratedClassesByName)
            {
                string name = compilerGeneratedClasses.Key;
                var classesWithoutDeclaringClass = new List<CoberturaClassNameParserResult>();

                foreach (var compilerGeneratedClass in compilerGeneratedClasses)
                {
                    // Search the declaring class: 'Class<T1, T2>' -> 'Class<T1>' -> 'Class'
                    string declaringClassName = compilerGeneratedClass.DisplayName;
                    CoberturaClassNameParserResult declaringClass;

                    while (!classesByName.TryGetValue(declaringClassName, out declaringClass)
                        && declaringClassName.Length > name.Length)
                    {
                        declaringClassName = RemoveLastGenericType(declaringClassName, name);
                    }

                    if (declaringClass == null)
                    {
                        classesWithoutDeclaringClass.Add(compilerGeneratedClass);
                    }
                    else
                    {
                        declaringClasses.Add(compilerGeneratedClass, declaringClass);
                    }
                }

                if (classesWithoutDeclaringClass.Count > 1)
                {
                    // The declaring class has no class element.
                    // It can only have the generic types which all of its compiler generated classes have in common
                    string displayName = classesWithoutDeclaringClass[0].DisplayName;

                    while (displayName.Length > name.Length
                        && !classesWithoutDeclaringClass.All(c => StartsWithGenericTypes(c.DisplayName, displayName)))
                    {
                        displayName = RemoveLastGenericType(displayName, name);
                    }

                    var commonDeclaringClass = classesWithoutDeclaringClass.FirstOrDefault(c => c.DisplayName.Equals(displayName))
                        ?? new CoberturaClassNameParserResult(
                            name,
                            displayName,
                            classesWithoutDeclaringClass[0].RawName,
                            classesWithoutDeclaringClass[0].Include);

                    foreach (var compilerGeneratedClass in classesWithoutDeclaringClass)
                    {
                        declaringClasses.Add(compilerGeneratedClass, commonDeclaringClass);
                    }
                }
            }

            return results
                .Select(r => declaringClasses.TryGetValue(r, out CoberturaClassNameParserResult declaringClass) ? declaringClass : r)
                .ToArray();
        }

        /// <summary>
        /// Determines whether the given class name should be included in the report.
        /// </summary>
        /// <param name="name">The name of the class.</param>
        /// <returns>True if the class should be included; otherwise, false.</returns>
        private static bool IncludeClass(string name)
        {
            return !name.Contains("$");
        }

        /// <summary>
        /// Removes the last generic type from the given class name (e.g. 'Class&lt;T1, T2&gt;' -> 'Class&lt;T1&gt;' -> 'Class').
        /// </summary>
        /// <param name="className">The name of the class including generic types.</param>
        /// <param name="classNameWithoutGenericTypes">The name of the class without generic types.</param>
        /// <returns>The name of the class without the last generic type.</returns>
        private static string RemoveLastGenericType(string className, string classNameWithoutGenericTypes)
        {
            int index = className.LastIndexOf(',');

            return index > classNameWithoutGenericTypes.Length
                ? className.Substring(0, index) + ">"
                : classNameWithoutGenericTypes;
        }

        /// <summary>
        /// Determines whether the generic types of the given class name start with the generic types of the other class name
        /// (e.g. 'Class&lt;T1, T2&gt;' starts with the generic types of 'Class&lt;T1&gt;').
        /// </summary>
        /// <param name="className">The name of the class including generic types.</param>
        /// <param name="otherClassName">The name of the other class including generic types.</param>
        /// <returns>True if the generic types start with the generic types of the other class name; otherwise, false.</returns>
        private static bool StartsWithGenericTypes(string className, string otherClassName)
        {
            return className.Equals(otherClassName)
                || className.StartsWith(otherClassName.Substring(0, otherClassName.Length - 1) + ",", StringComparison.Ordinal);
        }
    }
}
