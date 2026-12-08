using System;

/// <summary>
/// Metadata describing a discovered language file in the runtime `languages/` folder.
/// </summary>
[Serializable]
public class LanguageInfo
{
    public string Code;
    public string DisplayName;
    public string NativeName;
    public string Author;
    public string FilePath;

    public override string ToString()
    {
        if (!string.IsNullOrWhiteSpace(NativeName) &&
            !string.IsNullOrWhiteSpace(DisplayName) &&
            !string.Equals(NativeName, DisplayName, StringComparison.OrdinalIgnoreCase))
        {
            return $"{NativeName} ({DisplayName})";
        }

        return !string.IsNullOrWhiteSpace(NativeName) ? NativeName : (!string.IsNullOrWhiteSpace(DisplayName) ? DisplayName : Code);
    }
}
