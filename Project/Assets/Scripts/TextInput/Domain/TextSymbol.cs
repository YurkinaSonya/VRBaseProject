using System;
using System.Globalization;
using System.Text;

namespace VRTextInput.Domain
{
    /// <summary>One normalized Unicode text element. Editing operations are not printable symbols.</summary>
    public readonly struct TextSymbol : IEquatable<TextSymbol>
    {
        public string Value { get; }
        public bool IsValid => !string.IsNullOrEmpty(Value);
        private TextSymbol(string value) => Value = value;

        public static TextSymbol From(string value)
        {
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("A symbol must contain one Unicode text element.", nameof(value));
            for (var i = 0; i < value.Length; ++i)
            {
                if (char.IsHighSurrogate(value[i]))
                {
                    if (++i >= value.Length || !char.IsLowSurrogate(value[i]))
                        throw new ArgumentException("Malformed UTF-16 symbol.", nameof(value));
                }
                else if (char.IsLowSurrogate(value[i]))
                    throw new ArgumentException("Malformed UTF-16 symbol.", nameof(value));
            }
            var normalized = value.Normalize(NormalizationForm.FormC);
            if (StringInfo.ParseCombiningCharacters(normalized).Length != 1)
                throw new ArgumentException("Use one text element per input operation.", nameof(value));
            for (var i = 0; i < normalized.Length; ++i)
                if (char.IsControl(normalized, i))
                    throw new ArgumentException("Control characters are not printable symbols.", nameof(value));
            return new TextSymbol(normalized);
        }

        public bool Equals(TextSymbol other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is TextSymbol symbol && Equals(symbol);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(TextSymbol left, TextSymbol right) => left.Equals(right);
        public static bool operator !=(TextSymbol left, TextSymbol right) => !left.Equals(right);
    }
}
