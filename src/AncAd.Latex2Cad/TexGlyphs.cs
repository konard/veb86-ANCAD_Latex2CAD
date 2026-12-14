using System;
using XamlMath;

namespace AncAd.Latex2Cad
{
    internal static class TexGlyphs
    {
        internal const int ExtensionFontId = 2;

        // WpfMath 2.1 uses the legacy slots in XamlMath.Shared/Data/DefaultTexFont.xml.
        // Entries below are Unicode equivalents, indexed by slot minus the indicated start.
        private const string MathItalicPunctuation = "ωεϑϖϱςφ↼↽⇀⇁↩↪▷◁";
        private const string GreekCapitals = "ΓΔΘΛΞΠΣΥΦΨ\0\0Ω"; // slots 161–173
        private const string GreekLowercase = "αβγδϵζηθικλμνξπρστυϕχψ"; // slots 174–195
        private const string RomanExtended = "ﬀﬁﬂﬃﬄıȷ`´ˇ˘¯˚¸ßæœøÆŒØł¨"; // slots 174–196
        private const string ScriptCapitals = "𝒜ℬ𝒞𝒟ℰℱ𝒢ℋℐ𝒥𝒦ℒℳ𝒩𝒪𝒫𝒬ℛ𝒮𝒯𝒰𝒱𝒲𝒳𝒴𝒵";

        private static readonly System.Globalization.StringInfo CalligraphicLetters =
            new System.Globalization.StringInfo(ScriptCapitals);

        private const string ExtensionLow =
            ")[]⌊⌋⌈⌉{}⟨⟩/\\/\\"
            + "⎛⎞⎡⎤⎣⎦⎢⎥⎧⎫⎩⎭⎨⎬⎪│⎝⎠⎜⎟⟨⟩"
            + "⨆⨆∮∮⨀⨀⨁⨁⨂⨂∑∏∫⋃⋂⨄⋀⋁∑∏∫⋃⋂⨄⋀⋁∐∐"
            + "ˆˆˆ˜˜˜[]⌊⌋⌈⌉{}√√√√⎷│┐║↑↓⏞⏞⏟⏟⇑";
        private const string ExtensionHigh = "()[]⌊⌋⌈⌉{}\0\0⟨⟩│║/\\()()[]⌊⌋⌈⌉{}⟨⟩/\\(⇓";

        private const string SymbolsLow =
            "→↑↓↔↗↘≃⇐⇒⇑⇓⇔↖↙∝′∞∈∋△▽⁄↦∀∃¬∅ℜℑ⊤⊥ℵ"
            + "ABCDEFGHIJKLMNOPQRSTUVWXYZ"
            + "∪∩⊎∧∨⊢⊣⌊⌋⌈⌉{}⟨⟩|‖↕⇕∖≀√⨿∇∫⊔⊓⊑⊒§†‡¶♣♢♡♠";
        private const string SymbolsHigh = "−⋅×∗÷⋄±∓⊕⊖\0\0⊗⊘⊙◯∘∙≍≡⊆⊇≤≥⪯⪰∼≈⊂⊃≪≫≺≻←";
        private const string AmsLow =
            "↭↫↬≗≿≳⪆⊸∴∵≑≜≾≲⪅⪕⪖⋞⋟≼≦⩽≶‵\0≓≒≽≧⩾≷"
            + "⊏⊐⊳⊲⊵⊴★≬▾▶◀\0\0▵▴▿≖⋚⋛⪋⪌¥⇛⇚✓⊻⊼⩞∠∡∢∝⌣⌢"
            + "⋐⋑⋓⋒⋏⋎⋋⋌⫅⫆≏≎⋘⋙⌜⌝®Ⓢ⋔∔∽⋍⌞⌟✠∁⊺⊚⊛";
        private const string AmsHigh = "⊡⊞⊠□■·◊◆↻↺\0\0⇌⇋⊟⊩⊪⊨↠↞⇇⇉⇈⇊↾⇂↿⇃↣↢⇆⇄↰↱⇝⊝";

        public static string ToUnicode(CharInfo glyph)
        {
            var slot = glyph.Character;
            char character;
            switch (glyph.FontId)
            {
                case -1: // The system font used by \text already uses Unicode.
                    return slot.ToString();
                case 0:
                    character = Lookup(MathItalicPunctuation, 33, slot);
                    if (character == '\0')
                        character = Lookup(GreekCapitals, 161, slot);
                    if (character == '\0')
                        character = Lookup(GreekLowercase, 174, slot);
                    if (character == '\0')
                        character = MathItalic(slot);
                    break;
                case 1:
                    character = Lookup(GreekCapitals, 161, slot);
                    if (character == '\0')
                        character = Lookup(RomanExtended, 174, slot);
                    if (character == '\0')
                        character = slot == '_' ? '˙' : slot == '^' ? 'ˆ' : slot == '~' ? '˜' : slot;
                    break;
                case ExtensionFontId:
                    character = Lookup(ExtensionLow, 33, slot);
                    if (character == '\0')
                        character = Lookup(ExtensionHigh, 161, slot);
                    break;
                case 3:
                    if (slot >= 'A' && slot <= 'Z')
                        return CalligraphicLetters.SubstringByTextElements(slot - 'A', 1);
                    character = Lookup(SymbolsLow, 33, slot);
                    if (character == '\0')
                        character = Lookup(SymbolsHigh, 161, slot);
                    break;
                case 4:
                    character = Lookup(AmsLow, 33, slot);
                    if (character == '\0')
                        character = Lookup(AmsHigh, 161, slot);
                    break;
                default:
                    character = '\0';
                    break;
            }

            if (character == '\0')
                throw new InvalidOperationException($"Нет соответствия Unicode для символа TeX (шрифт {glyph.FontId}, код {(int)slot}).");

            return character.ToString();
        }

        private static char Lookup(string mapping, int start, char slot)
        {
            var index = slot - start;
            return index >= 0 && index < mapping.Length ? mapping[index] : '\0';
        }

        private static char MathItalic(char slot)
        {
            switch (slot)
            {
                case ':': return '.';
                case ';': return ',';
                case '=': return '/';
                case '?': return '⋆';
                case '@': return '∂';
                case '[': return '♭';
                case '\\': return '♮';
                case ']': return '♯';
                case '^': return '⌣';
                case '_': return '⌢';
                case '`': return 'ℓ';
                case '{': return 'ı';
                case '|': return 'ȷ';
                case '}': return '℘';
                case '~': return '→';
                default: return slot;
            }
        }
    }
}
