namespace HeroTD.Core.Content;

/// <summary>Validation for content paths, which must be safe, forward-slash relative paths.</summary>
public static class ContentPath
{
    private const char Separator = '/';
    private const string CurrentSegment = ".";
    private const string ParentSegment = "..";

    /// <summary>Returns <c>null</c> if <paramref name="path"/> is a safe relative path, otherwise the reason it is not.</summary>
    public static string? GetUnsafeReason(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "path is empty";
        }

        if (char.IsWhiteSpace(path[0]) || char.IsWhiteSpace(path[^1]))
        {
            return "path has leading or trailing whitespace";
        }

        if (path.Contains('\\'))
        {
            return "path contains a backslash; use '/' as the separator";
        }

        if (path.Contains(':'))
        {
            return "path contains ':' (drive letters and URI schemes are not allowed)";
        }

        if (path[0] == Separator)
        {
            return "path is absolute";
        }

        foreach (var segment in path.Split(Separator))
        {
            switch (segment)
            {
                case "":
                    return "path contains an empty segment ('//' or a trailing '/')";
                case CurrentSegment:
                    return "path contains a '.' segment";
                case ParentSegment:
                    return "path contains a '..' segment";
            }
        }

        return null;
    }
}
