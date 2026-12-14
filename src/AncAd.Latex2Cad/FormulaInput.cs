using System;
using System.Globalization;

namespace AncAd.Latex2Cad
{
    internal static class FormulaInput
    {
        private const int MaxLength = 4096;
        private const int MaxDepth = 64;

        public static bool TryParseHeight(string value, out double height)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out height) &&
                height > 0 && !double.IsInfinity(height) && height / 0.683332 < double.MaxValue / MaxLength;
        }

        public static void CheckSize(string source)
        {
            if (source.Length > MaxLength)
                throw new FormatException($"Формула должна содержать не более {MaxLength} символов.");

            // Limit recursive parsing and layout while the user is typing. WpfMath validates syntax.
            var groupDepth = 0;
            var delimiterDepth = 0;
            var environmentDepth = 0;
            var rootIndexDepth = 0;
            for (var index = 0; index < source.Length; index++)
            {
                var character = source[index];
                switch (character)
                {
                    case '\\':
                        var commandStart = ++index;
                        while (index < source.Length && char.IsLetter(source[index]))
                            index++;

                        if (index > commandStart)
                        {
                            var command = source.Substring(commandStart, index - commandStart);
                            if (command == "left")
                                delimiterDepth++;
                            else if (command == "right")
                                delimiterDepth = Math.Max(0, delimiterDepth - 1);
                            else if (command == "begin")
                                environmentDepth++;
                            else if (command == "end")
                                environmentDepth = Math.Max(0, environmentDepth - 1);
                            else if (command == "sqrt" && index < source.Length && source[index] == '[')
                                rootIndexDepth++;
                            index--;
                        }
                        break;
                    case '{': groupDepth++; break;
                    case '}': groupDepth = Math.Max(0, groupDepth - 1); break;
                    case ']': rootIndexDepth = Math.Max(0, rootIndexDepth - 1); break;
                }

                if (groupDepth + delimiterDepth + environmentDepth + rootIndexDepth > MaxDepth)
                    throw new FormatException($"Допустимая глубина вложения формулы — {MaxDepth}.");
            }
        }
    }
}
