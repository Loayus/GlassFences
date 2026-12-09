namespace GlassFences.Services;

/// <summary>Default titles of new fences and names of the folders created for them.</summary>
internal static class FenceNaming
{
    public const string DefaultTitle = "Nouvelle fence";
    private const string FallbackFolderName = "Fence";

    /// <summary>Returns "Nouvelle fence", or "Nouvelle fence 2", "3"... when the title is already used.</summary>
    public static string GetUniqueTitle(IEnumerable<string> existingTitles)
    {
        var titles = new HashSet<string>(existingTitles, StringComparer.CurrentCultureIgnoreCase);
        if (!titles.Contains(DefaultTitle))
        {
            return DefaultTitle;
        }

        int index = 2;
        while (titles.Contains($"{DefaultTitle} {index}"))
        {
            index++;
        }

        return $"{DefaultTitle} {index}";
    }

    /// <summary>Turns a fence title into a valid folder name.</summary>
    public static string ToFolderName(string title)
    {
        var characters = title.Trim().Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '_' : character).ToArray();
        string name = new string(characters).TrimEnd('.', ' ');
        return FileNameValidator.Validate(name) is null ? name : FallbackFolderName;
    }

    /// <summary>Returns <paramref name="name"/>, or "name (2)", "name (3)"... when it is already taken in <paramref name="parent"/>.</summary>
    public static string GetAvailablePath(string parent, string name, Func<string, bool> exists)
    {
        string candidate = Path.Combine(parent, name);
        for (int index = 2; exists(candidate); index++)
        {
            candidate = Path.Combine(parent, $"{name} ({index})");
        }

        return candidate;
    }
}
