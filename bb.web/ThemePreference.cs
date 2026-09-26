namespace bb.web;

public static class ThemePreference
{
    public const string CookieName = "bb-theme";
    public const string Light = "light";
    public const string Dark = "dark";

    public static string Normalize(string? value) =>
        string.Equals(value, Dark, StringComparison.OrdinalIgnoreCase) ? Dark : Light;
}
