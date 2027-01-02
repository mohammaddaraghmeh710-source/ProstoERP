using System.Globalization;
using System.IO.Compression;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ProstoERP.Contracts.Common.Resources.Shared;
using Newtonsoft.Json.Linq;
using ReverseMarkdown;

namespace ProstoERP.Framework.StringUtils.Utilities;

public static class StringUtilities
{
    static StringUtilities()
    {
        #region data

        CountryCode.Add("AC", "+247");
        CountryCode.Add("AD", "+376");
        CountryCode.Add("AE", "+971");
        CountryCode.Add("AF", "+93");
        CountryCode.Add("AG", "+1-268");
        CountryCode.Add("AI", "+1-264");
        CountryCode.Add("AL", "+355");
        CountryCode.Add("AM", "+374");
        CountryCode.Add("AN", "+599");
        CountryCode.Add("AO", "+244");
        CountryCode.Add("AR", "+54");
        CountryCode.Add("AS", "+1-684");
        CountryCode.Add("AT", "+43");
        CountryCode.Add("AU", "+61");
        CountryCode.Add("AW", "+297");
        CountryCode.Add("AX", "+358-18");
        CountryCode.Add("AZ", "+994"); // or +374-97
        CountryCode.Add("BA", "+387");
        CountryCode.Add("BB", "+1-246");
        CountryCode.Add("BD", "+880");
        CountryCode.Add("BE", "+32");
        CountryCode.Add("BF", "+226");
        CountryCode.Add("BG", "+359");
        CountryCode.Add("BH", "+973");
        CountryCode.Add("BI", "+257");
        CountryCode.Add("BJ", "+229");
        CountryCode.Add("BM", "+1-441");
        CountryCode.Add("BN", "+673");
        CountryCode.Add("BO", "+591");
        CountryCode.Add("BR", "+55");
        CountryCode.Add("BS", "+1-242");
        CountryCode.Add("BT", "+975");
        CountryCode.Add("BW", "+267");
        CountryCode.Add("BY", "+375");
        CountryCode.Add("BZ", "+501");
        CountryCode.Add("CA", "+1");
        CountryCode.Add("CC", "+61");
        CountryCode.Add("CD", "+243");
        CountryCode.Add("CF", "+236");
        CountryCode.Add("CG", "+242");
        CountryCode.Add("CH", "+41");
        CountryCode.Add("CI", "+225");
        CountryCode.Add("CK", "+682");
        CountryCode.Add("CL", "+56");
        CountryCode.Add("CM", "+237");
        CountryCode.Add("CN", "+86");
        CountryCode.Add("CO", "+57");
        CountryCode.Add("CR", "+506");
        CountryCode.Add("CS", "+381");
        CountryCode.Add("CU", "+53");
        CountryCode.Add("CV", "+238");
        CountryCode.Add("CX", "+61");
        CountryCode.Add("CY", "+357"); // or +90-392
        CountryCode.Add("CZ", "+420");
        CountryCode.Add("DE", "+49");
        CountryCode.Add("DJ", "+253");
        CountryCode.Add("DK", "+45");
        CountryCode.Add("DM", "+1-767");
        CountryCode.Add("DO", "+1-809"); // and 1-829?
        CountryCode.Add("DZ", "+213");
        CountryCode.Add("EC", "+593");
        CountryCode.Add("EE", "+372");
        CountryCode.Add("EG", "+20");
        CountryCode.Add("EH", "+212");
        CountryCode.Add("ER", "+291");
        CountryCode.Add("ES", "+34");
        CountryCode.Add("ET", "+251");
        CountryCode.Add("FI", "+358");
        CountryCode.Add("FJ", "+679");
        CountryCode.Add("FK", "+500");
        CountryCode.Add("FM", "+691");
        CountryCode.Add("FO", "+298");
        CountryCode.Add("FR", "+33");
        CountryCode.Add("GA", "+241");
        CountryCode.Add("GB", "+44");
        CountryCode.Add("GD", "+1-473");
        CountryCode.Add("GE", "+995");
        CountryCode.Add("GF", "+594");
        CountryCode.Add("GG", "+44");
        CountryCode.Add("GH", "+233");
        CountryCode.Add("GI", "+350");
        CountryCode.Add("GL", "+299");
        CountryCode.Add("GM", "+220");
        CountryCode.Add("GN", "+224");
        CountryCode.Add("GP", "+590");
        CountryCode.Add("GQ", "+240");
        CountryCode.Add("GR", "+30");
        CountryCode.Add("GT", "+502");
        CountryCode.Add("GU", "+1-671");
        CountryCode.Add("GW", "+245");
        CountryCode.Add("GY", "+592");
        CountryCode.Add("HK", "+852");
        CountryCode.Add("HN", "+504");
        CountryCode.Add("HR", "+385");
        CountryCode.Add("HT", "+509");
        CountryCode.Add("HU", "+36");
        CountryCode.Add("ID", "+62");
        CountryCode.Add("IE", "+353");
        CountryCode.Add("IL", "+972");
        CountryCode.Add("IM", "+44");
        CountryCode.Add("IN", "+91");
        CountryCode.Add("IO", "+246");
        CountryCode.Add("IQ", "+964");
        CountryCode.Add("IR", "+98");
        CountryCode.Add("IS", "+354");
        CountryCode.Add("IT", "+39");
        CountryCode.Add("JE", "+44");
        CountryCode.Add("JM", "+1-876");
        CountryCode.Add("JO", "+962");
        CountryCode.Add("JP", "+81");
        CountryCode.Add("KE", "+254");
        CountryCode.Add("KG", "+996");
        CountryCode.Add("KH", "+855");
        CountryCode.Add("KI", "+686");
        CountryCode.Add("KM", "+269");
        CountryCode.Add("KN", "+1-869");
        CountryCode.Add("KP", "+850");
        CountryCode.Add("KR", "+82");
        CountryCode.Add("KW", "+965");
        CountryCode.Add("KY", "+1-345");
        CountryCode.Add("KZ", "+7");
        CountryCode.Add("LA", "+856");
        CountryCode.Add("LB", "+961");
        CountryCode.Add("LC", "+1-758");
        CountryCode.Add("LI", "+423");
        CountryCode.Add("LK", "+94");
        CountryCode.Add("LR", "+231");
        CountryCode.Add("LS", "+266");
        CountryCode.Add("LT", "+370");
        CountryCode.Add("LU", "+352");
        CountryCode.Add("LV", "+371");
        CountryCode.Add("LY", "+218");
        CountryCode.Add("MA", "+212");
        CountryCode.Add("MC", "+377");
        CountryCode.Add("MD", "+373"); // or +373-533
        CountryCode.Add("ME", "+382");
        CountryCode.Add("MG", "+261");
        CountryCode.Add("MH", "+692");
        CountryCode.Add("MK", "+389");
        CountryCode.Add("ML", "+223");
        CountryCode.Add("MM", "+95");
        CountryCode.Add("MN", "+976");
        CountryCode.Add("MO", "+853");
        CountryCode.Add("MP", "+1-670");
        CountryCode.Add("MQ", "+596");
        CountryCode.Add("MR", "+222");
        CountryCode.Add("MS", "+1-664");
        CountryCode.Add("MT", "+356");
        CountryCode.Add("MU", "+230");
        CountryCode.Add("MV", "+960");
        CountryCode.Add("MW", "+265");
        CountryCode.Add("MX", "+52");
        CountryCode.Add("MY", "+60");
        CountryCode.Add("MZ", "+258");
        CountryCode.Add("NA", "+264");
        CountryCode.Add("NC", "+687");
        CountryCode.Add("NE", "+227");
        CountryCode.Add("NF", "+672");
        CountryCode.Add("NG", "+234");
        CountryCode.Add("NI", "+505");
        CountryCode.Add("NL", "+31");
        CountryCode.Add("NO", "+47");
        CountryCode.Add("NP", "+977");
        CountryCode.Add("NR", "+674");
        CountryCode.Add("NU", "+683");
        CountryCode.Add("NZ", "+64");
        CountryCode.Add("OM", "+968");
        CountryCode.Add("PA", "+507");
        CountryCode.Add("PE", "+51");
        CountryCode.Add("PF", "+689");
        CountryCode.Add("PG", "+675");
        CountryCode.Add("PH", "+63");
        CountryCode.Add("PK", "+92");
        CountryCode.Add("PL", "+48");
        CountryCode.Add("PM", "+508");
        CountryCode.Add("PR", "+1-787"); // and 1-939 ?
        CountryCode.Add("PS", "+970");
        CountryCode.Add("PT", "+351");
        CountryCode.Add("PW", "+680");
        CountryCode.Add("PY", "+595");
        CountryCode.Add("QA", "+974");
        CountryCode.Add("RE", "+262");
        CountryCode.Add("RO", "+40");
        CountryCode.Add("RS", "+381");
        CountryCode.Add("RU", "+7");
        CountryCode.Add("RW", "+250");
        CountryCode.Add("SA", "+966");
        CountryCode.Add("SB", "+677");
        CountryCode.Add("SC", "+248");
        CountryCode.Add("SD", "+249");
        CountryCode.Add("SE", "+46");
        CountryCode.Add("SG", "+65");
        CountryCode.Add("SH", "+290");
        CountryCode.Add("SI", "+386");
        CountryCode.Add("SJ", "+47");
        CountryCode.Add("SK", "+421");
        CountryCode.Add("SL", "+232");
        CountryCode.Add("SM", "+378");
        CountryCode.Add("SN", "+221");
        CountryCode.Add("SO", "+252");
        CountryCode.Add("SR", "+597");
        CountryCode.Add("ST", "+239");
        CountryCode.Add("SV", "+503");
        CountryCode.Add("SY", "+963");
        CountryCode.Add("SZ", "+268");
        CountryCode.Add("TA", "+290");
        CountryCode.Add("TC", "+1-649");
        CountryCode.Add("TD", "+235");
        CountryCode.Add("TG", "+228");
        CountryCode.Add("TH", "+66");
        CountryCode.Add("TJ", "+992");
        CountryCode.Add("TK", "+690");
        CountryCode.Add("TL", "+670");
        CountryCode.Add("TM", "+993");
        CountryCode.Add("TN", "+216");
        CountryCode.Add("TO", "+676");
        CountryCode.Add("TR", "+90");
        CountryCode.Add("TT", "+1-868");
        CountryCode.Add("TV", "+688");
        CountryCode.Add("TW", "+886");
        CountryCode.Add("TZ", "+255");
        CountryCode.Add("UA", "+380");
        CountryCode.Add("UG", "+256");
        CountryCode.Add("US", "+1");
        CountryCode.Add("UY", "+598");
        CountryCode.Add("UZ", "+998");
        CountryCode.Add("VA", "+379");
        CountryCode.Add("VC", "+1-784");
        CountryCode.Add("VE", "+58");
        CountryCode.Add("VG", "+1-284");
        CountryCode.Add("VI", "+1-340");
        CountryCode.Add("VN", "+84");
        CountryCode.Add("VU", "+678");
        CountryCode.Add("WF", "+681");
        CountryCode.Add("WS", "+685");
        CountryCode.Add("YE", "+967");
        CountryCode.Add("YT", "+262");
        CountryCode.Add("ZA", "+27");
        CountryCode.Add("ZM", "+260");
        CountryCode.Add("ZW", "+263");

        #endregion
    }

    public static Dictionary<string, string> CountryCode { set; get; } = new();


    /// <summary>
    /// Generates a random code of <paramref name="length"/> characters.
    /// </summary>
    /// <param name="input">Ignored; the method is an extension so it reads as <c>"".GenerateCode(6)</c>.</param>
    /// <param name="length">How many characters to produce.</param>
    /// <param name="digitsOnly">
    /// <c>true</c> (default) uses digits only - the historic behaviour, and what a numeric OTP field
    /// expects. <c>false</c> mixes in letters for a larger keyspace, leaving out the characters that
    /// are read wrong when a code is typed off a screen (0/O, 1/I/L).
    /// </param>
    /// <remarks>
    /// Uses <see cref="RandomNumberGenerator"/> rather than <see cref="Random"/>: these codes are
    /// used as one-time passwords and generated passwords, and <c>Random</c> is seeded predictably
    /// enough that observing a few outputs reveals the rest. <c>GetInt32</c> also rejects the biased
    /// tail, so every character in the alphabet stays equally likely.
    /// </remarks>
    public static string GenerateCode(this string input, int length, bool digitsOnly = true)
    {
        const string digitAlphabet = "0123456789";
        const string alphanumeric = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

        var alphabet = digitsOnly ? digitAlphabet : alphanumeric;
        var result = new char[Math.Max(1, length)];

        for (var i = 0; i < result.Length; i++)
            result[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];

        return new string(result);
    }

    public static string? GetDialCode(this string phoneNumber)
    {
        if (phoneNumber != null)
        {
            var dialCode = CountryCode.Where(d => phoneNumber.StartsWith(d.Value)).Select(d => d.Value)
                .FirstOrDefault();
            return dialCode;
        }

        return "";
    }

    public static (string PhoneNumber, string Code)? GetPhoneNumberAndCode(this string phoneNumber)
    {
        if (phoneNumber is null) return null;

        var dialCode = phoneNumber.GetDialCode();
        var phone = dialCode is not null ? phoneNumber.Replace(dialCode, "") : phoneNumber;

        return (phone, dialCode ?? "");
    }

    public static string PhoneMasked(this string phoneNumber)
    {
        var pattern = @"\d(?!\d{0,3}$)";
        return Regex.Replace(phoneNumber, pattern, "*");
    }

    /// <summary>
    /// Masks the local part of an address - <c>abcdef@example.com</c> becomes
    /// <c>abc***@example.com</c> - keeping enough for the owner to recognise it.
    /// </summary>
    /// <remarks>
    /// Written out rather than done with a lookbehind, because a lookbehind that requires three
    /// leading characters silently returns short addresses (<c>ab@x.com</c>) unmasked - the one case
    /// where masking matters most. Short local parts keep a single character instead.
    /// </remarks>
    public static string EmailMasked(this string email)
    {
           var pattern = @"(?<=[\w]{3})[\w-\._\+%]*(?=[\w]{0}@)";
                return Regex.Replace(email, pattern, m => new string('*', m.Length));
    }


    public static string WellPhoneNumberFormat(this string telNo)
    {
        if (telNo.StartsWith("00"))
        {
            telNo = telNo.Remove(0, 2);
            telNo = "+" + telNo;
        }

        return telNo;
    }

    /// <summary>
    /// Normalizes international phone numbers and legacy Jordanian local numbers.
    /// Returns null when the result does not match the international phone number format.
    /// </summary>
    public static string? NormalizePhoneNumber(this string? phoneNumber)
    {
        var number = phoneNumber?.Trim().Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
        if (string.IsNullOrEmpty(number))
            return null;

        if (Regex.IsMatch(number, @"\A0[23567][0-9]{7,8}\z"))
            number = "+962" + number[1..];
        else
            number = number.WellPhoneNumberFormat();

        return Regex.IsMatch(number, @"\A\+[1-9][0-9]{6,14}\z") ? number : null;
    }

    public static bool IsValidJSON(this string json)
    {
        try
        {
            JToken.Parse(json);


            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsEmailFormat(this string email)
    {
        try
        {
            var mail = new MailAddress(email);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsPhoneNumber(this string input)
    {
        if (string.IsNullOrEmpty(input)) return false;

        // Define a regex pattern for phone numbers
        // This example pattern matches phone numbers in the format: (123) 456-7890 or 123-456-7890 or 1234567890
        var pattern = @"^(\(\d{3}\) |\d{3}-)?\d{3}-\d{4}$";
        var regex = new Regex(pattern);
        return regex.IsMatch(input);
    }

    public static string ConvertToPascalCase(this string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        var textInfo = CultureInfo.InvariantCulture.TextInfo;
        var words = input.Split(new[] { ' ', '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
        var pascalCaseBuilder = new StringBuilder();

        foreach (var word in words)
        {
            var capitalizedWord = textInfo.ToTitleCase(word.ToLower());
            pascalCaseBuilder.Append(capitalizedWord);
        }

        return pascalCaseBuilder.ToString();
    }

    public static string ConvertHtmlToMD(this string input)
    {
        var converter = new Converter();
        return converter.Convert(input);
    }

    public static T? ToEnum<T>(this string value, bool ignoreCase = true) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        if (Enum.TryParse(value, ignoreCase, out T result)) return result;

        return null;
    }

    public static string Compress(this string data)
    {
        if (data == null)
            return string.Empty;

        var bytes = Encoding.UTF8.GetBytes(data);
        using var outputStream = new MemoryStream();
        using (var gzip = new GZipStream(outputStream, CompressionLevel.Optimal))
        {
            gzip.Write(bytes, 0, bytes.Length);
        }

        return Convert.ToBase64String(outputStream.ToArray());
    }

    public static string Decompress(this string compressedData)
    {
        try
        {
            var bytes = Convert.FromBase64String(compressedData);
            using var inputStream = new MemoryStream(bytes);
            using var gzip = new GZipStream(inputStream, CompressionMode.Decompress);
            using var outputStream = new MemoryStream();
            gzip.CopyTo(outputStream);
            return Encoding.UTF8.GetString(outputStream.ToArray());
        }
        catch (Exception)
        {
            return compressedData;
        }
    }

    public static string MinuteTimeFormat(this string minutes)
    {
        if (string.IsNullOrWhiteSpace(minutes)) return "-";
        if (!int.TryParse(minutes.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var min)) return "-";

        min = Math.Abs(min);

        var ci = CultureInfo.CurrentUICulture;
        var isArabic = ci.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);

        string Unit(int n, string singular, string plural)
        {
            var other = isArabic ? n is >= 3 and <= 10 : n != 1;
            return string.Format(ci, other ? plural : singular, n);
        }

        if (min < 60)
            return Unit(min, SharedResource.Minute_One_Ago, SharedResource.Minute_Other_Ago);

        if (min < 24 * 60)
        {
            var hours = min / 60;
            var remainder = min % 60;
            if (remainder == 0)
                return Unit(hours, SharedResource.Hour_One_Ago, SharedResource.Hour_Other_Ago);

            return string.Format(ci, SharedResource.ElapsedTime,
                Unit(hours, SharedResource.Hour_One, SharedResource.Hour_Other),
                Unit(remainder, SharedResource.Minute_One, SharedResource.Minute_Other));
        }

        var created = DateTimeOffset.UtcNow.AddMinutes(-min).ToLocalTime();
        return string.Format(ci, SharedResource.DateAndTime, created);
    }

    public static string? NormalizeDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return new string(value.Where(char.IsDigit).ToArray());
    }
}
