using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Detects and filters sensitive data like phone numbers, Wi-Fi passwords, etc.
/// </summary>
public static class SensitiveDataFilter
{
    private static readonly Regex PhoneNumberPattern = new(@"\b\d{3}[\.-\s]?\d{3}[\.-\s]?\d{4}\b");
    private static readonly Regex EmailPattern = new(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b");

    /// <summary>
    /// Checks if the given text contains sensitive data
    /// </summary>
    public static SensitiveDataInfo? DetectSensitiveData(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        text = text.Trim();

        if (PhoneNumberPattern.IsMatch(text))
        {
            return new SensitiveDataInfo
            {
                Type = "PhoneNumber",
                Pattern = "Phone number detected",
                Confidence = 0.95
            };
        }

        if (EmailPattern.IsMatch(text))
        {
            return new SensitiveDataInfo
            {
                Type = "EmailAddress",
                Pattern = "Email address detected",
                Confidence = 0.80
            };
        }

        var lowerText = text.ToLower();
        if (lowerText.Contains("wifi") && (lowerText.Contains("password") || lowerText.Contains("pwd") || lowerText.Contains("pass")))
        {
            return new SensitiveDataInfo
            {
                Type = "WifiPassword",
                Pattern = "Wi-Fi password keyword detected",
                Confidence = 0.85
            };
        }

        if (lowerText.Contains("wireless") && lowerText.Contains("password"))
        {
            return new SensitiveDataInfo
            {
                Type = "WifiPassword",
                Pattern = "Wireless password detected",
                Confidence = 0.85
            };
        }

        if (lowerText.Contains("network") && lowerText.Contains("password"))
        {
            return new SensitiveDataInfo
            {
                Type = "WifiPassword",
                Pattern = "Network password detected",
                Confidence = 0.85
            };
        }

        return null;
    }

    /// <summary>
    /// Filters out sensitive data from text
    /// </summary>
    public static string FilterSensitiveData(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        text = PhoneNumberPattern.Replace(text, "[PHONE NUMBER]");
        return text.Trim();
    }

    /// <summary>
    /// Checks if a line should be filtered (logistics, Wi-Fi info, etc.)
    /// </summary>
    public static bool IsLogisticsLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var lower = text.ToLower();

        var logisticsKeywords = new[]
        {
            "wifi", "wi-fi", "wireless", "network",
            "password", "pwd", "pass",
            "break", "lunch", "coffee", "tea",
            "restroom", "bathroom", "lavatory",
            "emergency", "evacuation", "exit",
            "housekeeping", "announcement", "note",
            "please", "kindly", "welcome", "thank you",
            "intro", "introduction", "moderator", "chair"
        };

        return logisticsKeywords.Any(keyword => lower.Contains(keyword));
    }
}

/// <summary>
/// Information about detected sensitive data
/// </summary>
public class SensitiveDataInfo
{
    public string Type { get; set; } = string.Empty;
    public string Pattern { get; set; } = string.Empty;
    public double Confidence { get; set; }
}
