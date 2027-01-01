using Microsoft.Extensions.Logging;

namespace Wiknap.Email.DependencyInjection;

// E-mail addresses are personal data, so no message here carries one.
public static partial class LoggerExtensions
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Sending email")]
    public static partial void SendingEmail(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email sent")]
    public static partial void EmailSent(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Searching for email")]
    public static partial void SearchingEmail(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email found")]
    public static partial void EmailFound(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email not found")]
    public static partial void EmailNotFound(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email is excluded")]
    public static partial void EmailExcluded(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Searching for emails")]
    public static partial void SearchingEmails(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email found - count {count}")]
    public static partial void EmailsFound(this ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Emails not found")]
    public static partial void EmailsNotFound(this ILogger logger);
}
