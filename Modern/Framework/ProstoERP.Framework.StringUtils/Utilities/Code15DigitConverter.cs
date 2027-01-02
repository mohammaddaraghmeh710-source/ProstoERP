using System.Text;

namespace ProstoERP.Framework.StringUtils.Utilities;

/// <summary>
/// Provides reversible conversion between alphanumeric codes (like "LIC-33") and 15-digit numeric strings.
/// Supports A-Z, 0-9, and hyphen (-) characters with full round-trip fidelity.
/// </summary>
public static class Code15DigitConverter
{
    private const int TotalDigits = 15;
    private const int LengthDigits = 2;
    private const int ValueDigits = TotalDigits - LengthDigits; // 13
    private const long MaxEncodedValue = 9999999999999L; // 13 nines
    private const int Base = 37; // 0-9 (10) + A-Z (26) + hyphen (1) = 37

    // Character mapping: 0-9 = 0-9, A-Z = 10-35, hyphen = 36
    private static readonly Dictionary<char, int> CharToNum;
    private static readonly Dictionary<int, char> NumToChar;
    private static readonly int MaxInputLength;

    /// <summary>
    /// Static constructor initializes character mappings and calculates maximum input length.
    /// </summary>
    static Code15DigitConverter()
    {
        CharToNum = new Dictionary<char, int>();
        NumToChar = new Dictionary<int, char>();

        // Map digits 0-9
        for (int i = 0; i <= 9; i++)
        {
            char digit = (char)('0' + i);
            CharToNum[digit] = i;
            NumToChar[i] = digit;
        }

        // Map letters A-Z
        for (int i = 0; i < 26; i++)
        {
            char letter = (char)('A' + i);
            CharToNum[letter] = 10 + i;
            NumToChar[10 + i] = letter;
        }

        // Map hyphen
        CharToNum['-'] = 36;
        NumToChar[36] = '-';

        // Calculate maximum safe input length
        MaxInputLength = CalculateMaxSafeLength();
    }

    /// <summary>
    /// Gets the maximum input length that can be safely encoded into 15 digits.
    /// </summary>
    public static int MaximumInputLength => MaxInputLength;

    /// <summary>
    /// Encodes a string value into exactly a 15-digit numeric string.
    /// </summary>
    /// <param name="value">The string to encode. Supports A-Z, 0-9, and hyphen. Lowercase is normalized to uppercase.</param>
    /// <returns>A 15-digit numeric string that can be decoded back to the original value.</returns>
    /// <exception cref="ArgumentException">Thrown when input is invalid or exceeds maximum length.</exception>
    /// <example>
    /// <code>
    /// string encoded = Code15DigitConverter.EncodeTo15Digits("LIC-33");
    /// // Returns: "060001490615229"
    /// </code>
    /// </example>
    public static string EncodeTo15Digits(string value)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Input cannot be null, empty, or whitespace.", nameof(value));
        }

        // Normalize to uppercase
        value = value.ToUpperInvariant();

        // Validate characters
        foreach (char c in value)
        {
            if (!CharToNum.ContainsKey(c))
            {
                throw new ArgumentException(
                    $"Invalid character '{c}'. Only A-Z, 0-9, and '-' are supported.",
                    nameof(value));
            }
        }

        // Validate length
        if (value.Length > MaxInputLength)
        {
            throw new ArgumentException(
                $"Input length {value.Length} exceeds maximum supported length of {MaxInputLength} characters.",
                nameof(value));
        }

        // Encode length in first 2 digits
        string lengthPart = value.Length.ToString("D2");

        // Convert string to base-37 number, then to decimal
        long encodedValue = 0;
        foreach (char c in value)
        {
            encodedValue = encodedValue * Base + CharToNum[c];
        }

        // Safety check (should never happen due to MaxInputLength validation)
        if (encodedValue > MaxEncodedValue)
        {
            throw new ArgumentException(
                "Input value exceeds safe encoding range. This should not happen - please report this bug.",
                nameof(value));
        }

        // Encode value in remaining 13 digits with leading zeros
        string valuePart = encodedValue.ToString($"D{ValueDigits}");

        return lengthPart + valuePart;
    }

    /// <summary>
    /// Decodes a 15-digit numeric string back to its original value.
    /// </summary>
    /// <param name="numericValue">A 15-digit numeric string previously created by EncodeTo15Digits.</param>
    /// <returns>The original decoded string value.</returns>
    /// <exception cref="ArgumentException">Thrown when input is invalid or cannot be decoded.</exception>
    /// <example>
    /// <code>
    /// string decoded = Code15DigitConverter.DecodeFrom15Digits("060001490615229");
    /// // Returns: "LIC-33"
    /// </code>
    /// </example>
    public static string DecodeFrom15Digits(string numericValue)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(numericValue))
        {
            throw new ArgumentException("Input cannot be null, empty, or whitespace.", nameof(numericValue));
        }

        if (numericValue.Length != TotalDigits)
        {
            throw new ArgumentException(
                $"Input must be exactly {TotalDigits} digits, but got {numericValue.Length} digits.",
                nameof(numericValue));
        }

        if (!numericValue.All(char.IsDigit))
        {
            throw new ArgumentException("Input must contain only numeric digits.", nameof(numericValue));
        }

        // Decode length from first 2 digits
        int length = int.Parse(numericValue.Substring(0, LengthDigits));

        if (length == 0)
        {
            throw new ArgumentException("Encoded length cannot be zero.", nameof(numericValue));
        }

        if (length > MaxInputLength)
        {
            throw new ArgumentException(
                $"Encoded length {length} exceeds maximum supported length of {MaxInputLength}.",
                nameof(numericValue));
        }

        // Decode value from remaining 13 digits
        long encodedValue = long.Parse(numericValue.Substring(LengthDigits));

        // Convert from decimal to base-37
        var chars = new Stack<char>();

        if (encodedValue == 0)
        {
            // Special case: value is all zeros
            chars.Push(NumToChar[0]);
        }
        else
        {
            long temp = encodedValue;
            while (temp > 0)
            {
                int remainder = (int)(temp % Base);
                chars.Push(NumToChar[remainder]);
                temp /= Base;
            }
        }

        // Build result string
        var result = new StringBuilder();
        while (chars.Count > 0)
        {
            result.Append(chars.Pop());
        }

        // Pad with '0' characters at the beginning to match expected length
        while (result.Length < length)
        {
            result.Insert(0, '0');
        }

        // Validation: ensure decoded length matches metadata
        if (result.Length != length)
        {
            throw new ArgumentException(
                $"Decoded value length ({result.Length}) does not match encoded length metadata ({length}).",
                nameof(numericValue));
        }

        return result.ToString();
    }

    /// <summary>
    /// Calculates the maximum string length that can be safely encoded in ValueDigits decimal digits.
    /// </summary>
    private static int CalculateMaxSafeLength()
    {
        // We can encode values from 0 to (10^ValueDigits - 1)
        // In base-37, we need to find the maximum number of digits that won't exceed this

        // Using logarithm: max_length = floor(ValueDigits * log10(10) / log10(37))
        // = floor(ValueDigits / log10(37))
        // = floor(13 / 1.5682) ≈ 8

        // But let's calculate it precisely to be safe
        long maxValue = MaxEncodedValue;
        int maxLength = 0;
        long testValue = 0;

        // Keep adding the maximum character value (36 for hyphen) until we would exceed maxValue
        while (true)
        {
            // Calculate what the next value would be if we added one more character with max value
            long nextValue = testValue * Base + (Base - 1); // Base-1 = 36 is the max character value

            if (nextValue > maxValue)
            {
                break;
            }

            testValue = nextValue;
            maxLength++;
        }

        return maxLength;
    }
}
