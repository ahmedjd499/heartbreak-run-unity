using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// English or Tunisian text and voices. The English text is the key into Resources/tunisian.txt, so scenes and prefabs stay in English.
/// TextMeshPro does not join Arabic letters, so Shape picks the joined forms.
/// </summary>
public static class Loc
{
    static Dictionary<string, string> table;

    /// <summary>The player's choice, remembered between runs.</summary>
    public static bool Tunisian
    {
        get { return PlayerPrefs.GetInt("tunisian", 0) == 1; }
        set { PlayerPrefs.SetInt("tunisian", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { table = null; }

    static Dictionary<string, string> Table
    {
        get
        {
            if (table != null) return table;
            table = new Dictionary<string, string>();
            foreach (string row in Resources.Load<TextAsset>("tunisian").text.Split('\n'))
            {
                string[] cells = row.TrimEnd('\r').Split('\t');
                if (cells.Length > 1 && row[0] != '#') table[cells[0].Replace("\\n", "\n")] = cells[1].Replace("\\n", "\n");
            }
            return table;
        }
    }

    /// <summary>The text in the current language. Text without a translation stays as it is.</summary>
    public static string T(string english, params object[] values)
    {
        string found;
        string text = Tunisian && Table.TryGetValue(english ?? "", out found) ? found : english;
        return values.Length > 0 ? string.Format(text, values) : text;
    }

    /// <summary>The Tunisian recording of a line, or the clip itself if there is none (laughs, gasps).</summary>
    public static AudioClip Voice(AudioClip clip)
    {
        if (!clip || !Tunisian) return clip;
        var other = Resources.Load<AudioClip>("Audio/tn/" + clip.name);
        return other ? other : clip;
    }

    /// <summary>Translates the fixed labels of a scene that has just loaded.</summary>
    public static void TranslateScene()
    {
        if (!Tunisian) return;
        foreach (var label in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            if (Table.ContainsKey(label.text ?? "")) Put(label, T(label.text));
    }

    /// <summary>Writes text that is already in the right language, right to left if it is Arabic.</summary>
    public static void Put(TMP_Text label, string text)
    {
        bool arabic = false;
        foreach (char c in text) arabic |= Forms(c) != null;
        label.isRightToLeftText = arabic;
        label.text = arabic ? Shape(text) : text;
    }

    // Final, initial and medial form of each letter. Letters that never join to the next one have only a final form.
    // The isolated form is the letter itself.
    const string Dual = "\u0626\uFE8A\u0628\uFE90\u062A\uFE96\u062B\uFE9A\u062C\uFE9E\u062D\uFEA2\u062E\uFEA6\u0633\uFEB2\u0634\uFEB6\u0635\uFEBA\u0636\uFEBE\u0637\uFEC2\u0638\uFEC6\u0639\uFECA\u063A\uFECE"
        + "\u0641\uFED2\u0642\uFED6\u0643\uFEDA\u0644\uFEDE\u0645\uFEE2\u0646\uFEE6\u0647\uFEEA\u064A\uFEF2\u06A4\uFB6B\u067E\uFB57";
    const string Right = "\u0622\uFE82\u0623\uFE84\u0624\uFE86\u0625\uFE88\u0627\uFE8E\u0629\uFE94\u062F\uFEAA\u0630\uFEAC\u0631\uFEAE\u0632\uFEB0\u0648\uFEEE\u0649\uFEF0";
    const string LamAlef = "\u0622\uFEF5\u0623\uFEF7\u0625\uFEF9\u0627\uFEFB";

    static string Forms(char c)
    {
        if (c == '\u0621') return "";
        for (int i = 0; i < Dual.Length; i += 2) if (Dual[i] == c) return "" + Dual[i + 1] + (char)(Dual[i + 1] + 1) + (char)(Dual[i + 1] + 2);
        for (int i = 0; i < Right.Length; i += 2) if (Right[i] == c) return "" + Right[i + 1];
        return null;
    }

    static bool Joins(char c) { string f = Forms(c); return f != null && f.Length == 3; }

    /// <summary>Joins the letters and drops vowel marks. Numbers and Latin words are reversed, because the label draws everything right to left.</summary>
    public static string Shape(string text)
    {
        var plain = new StringBuilder();
        foreach (char c in text) if (c < '\u064B' || c > '\u0652') plain.Append(c);
        string s = plain.ToString();

        var result = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            string forms = Forms(c);
            if (forms == null)
            {
                int end = i;
                for (int j = i; j < s.Length && s[j] != '\n' && Forms(s[j]) == null; j++) if (LeftToRight(s[j])) end = j + 1;
                if (!LeftToRight(c)) { result.Append(c); continue; }
                for (int j = end - 1; j >= i; j--) result.Append(s[j]);
                i = end - 1;
                continue;
            }
            bool before = i > 0 && Joins(s[i - 1]);
            int alef = c == '\u0644' && i + 1 < s.Length ? LamAlef.IndexOf(s[i + 1]) : -1;
            if (alef >= 0)
            {
                result.Append((char)(LamAlef[alef + 1] + (before ? 1 : 0)));
                i++;
                continue;
            }
            bool after = forms.Length == 3 && i + 1 < s.Length && !string.IsNullOrEmpty(Forms(s[i + 1]));
            result.Append(before && after ? forms[2] : after ? forms[1] : before && forms.Length > 0 ? forms[0] : c);
        }
        return result.ToString();
    }

    static bool LeftToRight(char c) { return c < 128 && char.IsLetterOrDigit(c); }
}
