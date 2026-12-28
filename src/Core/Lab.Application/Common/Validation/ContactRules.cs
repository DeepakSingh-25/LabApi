using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Lab.Application.Common.Validation
{
    // Mobile aur email ke niyam — wahi jo signup (RegisterCommand) mein hain
    public static partial class ContactRules
    {
        [GeneratedRegex("^[6-9][0-9]{9}\\z")]
        private static partial Regex MobileRegex();

        public static bool IsMobile(string value) => MobileRegex().IsMatch(value);

        // Strict: ek hi address, koi separator / whitespace / display-name nahi
        public static bool IsEmail(string value) =>
            MailAddress.TryCreate(value, out var mail) && mail.Address == value
            && value.IndexOfAny([',', ';', '<', '>', '"']) < 0 && !value.Any(char.IsWhiteSpace);
    }
}
