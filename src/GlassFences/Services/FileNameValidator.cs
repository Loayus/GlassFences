namespace GlassFences.Services;

/// <summary>Checks names typed by the user against the Windows file naming rules.</summary>
internal static class FileNameValidator
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>Returns a French error message for an invalid file name, or null when it is valid.</summary>
    public static string? Validate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Le nom ne peut pas être vide.";
        }

        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return "Un nom ne peut pas contenir les caractères suivants : \\ / : * ? \" < > |";
        }

        if (name.EndsWith('.') || name.EndsWith(' '))
        {
            return "Un nom ne peut pas se terminer par un point ou une espace.";
        }

        if (ReservedNames.Contains(Path.GetFileNameWithoutExtension(name)))
        {
            return "Ce nom est réservé par Windows.";
        }

        return null;
    }
}
