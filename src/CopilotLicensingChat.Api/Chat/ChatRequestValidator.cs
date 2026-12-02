using System.Text.RegularExpressions;

namespace CopilotLicensingChat.Api.Chat;

/// <summary>Checks a chat request before any model or vector store call is made.</summary>
public static partial class ChatRequestValidator
{
    public const int MaxMessageLength = 4000;

    /// <summary>Returns an error message, or null when the request is valid.</summary>
    public static string? Validate(string? sessionId, string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "message is required";
        }

        if (message.Length > MaxMessageLength)
        {
            return $"message is too long (maximum {MaxMessageLength} characters)";
        }

        if (!string.IsNullOrWhiteSpace(sessionId) && !SessionIdPattern().IsMatch(sessionId.Trim()))
        {
            return "sessionId may only contain letters, digits, '-' and '_' (up to 64 characters)";
        }

        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex SessionIdPattern();
}
