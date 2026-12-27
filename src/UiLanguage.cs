using System;
using System.Globalization;
using System.IO;

// Shared by the .NET app and the .NET Framework Fn configurator.
internal static class UiLanguage
{
    internal static readonly bool Italian = ReadChoice();
    internal static string T(string it, string en) { return Italian ? it : en; }

    static bool ReadChoice()
    {
        var folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        if (folder.Name.Equals("Hardware", StringComparison.OrdinalIgnoreCase) && folder.Parent != null)
            folder = folder.Parent;
        try
        {
            string code = File.ReadAllText(Path.Combine(folder.FullName, "language.txt")).Trim();
            if (code == "it" || code == "en") return code == "it";
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it";
    }
}
