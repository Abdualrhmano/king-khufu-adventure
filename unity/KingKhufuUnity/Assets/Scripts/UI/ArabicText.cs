using System.Collections.Generic;
using System.Text;

namespace KingKhufu.UI
{
    // Legacy Unity Text does not shape Arabic on every platform. This converts logical-order
    // Arabic to presentation forms and visual order for right-aligned UI labels.
    public static class ArabicText
    {
        private static readonly HashSet<char> RightJoiningOnly = new HashSet<char>
        {
            '\u0622','\u0623','\u0624','\u0625','\u0627','\u0629','\u062F','\u0630','\u0631','\u0632','\u0648','\u0649'
        };
        private static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            { '\u0621', new[] { '\uFE80', '\uFE80', '\uFE80', '\uFE80' } },
            { '\u0622', new[] { '\uFE81', '\uFE82', '\uFE81', '\uFE82' } },
            { '\u0623', new[] { '\uFE83', '\uFE84', '\uFE83', '\uFE84' } },
            { '\u0624', new[] { '\uFE85', '\uFE86', '\uFE85', '\uFE86' } },
            { '\u0625', new[] { '\uFE87', '\uFE88', '\uFE87', '\uFE88' } },
            { '\u0626', new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' } },
            { '\u0627', new[] { '\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E' } },
            { '\u0628', new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' } },
            { '\u0629', new[] { '\uFE93', '\uFE94', '\uFE93', '\uFE94' } },
            { '\u062A', new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' } },
            { '\u062B', new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' } },
            { '\u062C', new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' } },
            { '\u062D', new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' } },
            { '\u062E', new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' } },
            { '\u062F', new[] { '\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA' } },
            { '\u0630', new[] { '\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC' } },
            { '\u0631', new[] { '\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE' } },
            { '\u0632', new[] { '\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0' } },
            { '\u0633', new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' } },
            { '\u0634', new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' } },
            { '\u0635', new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' } },
            { '\u0636', new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' } },
            { '\u0637', new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' } },
            { '\u0638', new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' } },
            { '\u0639', new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' } },
            { '\u063A', new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' } },
            { '\u0641', new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' } },
            { '\u0642', new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' } },
            { '\u0643', new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' } },
            { '\u0644', new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' } },
            { '\u0645', new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' } },
            { '\u0646', new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' } },
            { '\u0647', new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' } },
            { '\u0648', new[] { '\uFEED', '\uFEEE', '\uFEED', '\uFEEE' } },
            { '\u0649', new[] { '\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0' } },
            { '\u064A', new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' } },
        };

        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            string[] words = input.Split(' ');
            for (int w = 0; w < words.Length; w++) words[w] = ShapeWord(words[w]);
            System.Array.Reverse(words);
            return string.Join(" ", words);
        }

        private static string ShapeWord(string word)
        {
            bool hasArabic = false;
            foreach (char c in word) if (Forms.ContainsKey(c)) { hasArabic = true; break; }
            if (!hasArabic) return word;
            var shaped = new StringBuilder(word.Length);
            for (int i = 0; i < word.Length; i++)
            {
                char c = word[i];
                if (!Forms.TryGetValue(c, out char[] forms)) { shaped.Append(c); continue; }
                bool joinsPrevious = i > 0 && Forms.ContainsKey(word[i - 1]) && !RightJoiningOnly.Contains(word[i - 1]);
                bool joinsNext = i + 1 < word.Length && Forms.ContainsKey(word[i + 1]) && !RightJoiningOnly.Contains(c);
                int index = joinsPrevious && joinsNext ? 3 : joinsPrevious ? 1 : joinsNext ? 2 : 0;
                shaped.Append(forms[index]);
            }
            char[] chars = shaped.ToString().ToCharArray();
            System.Array.Reverse(chars);
            return new string(chars);
        }
    }
}
