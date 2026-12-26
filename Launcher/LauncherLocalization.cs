namespace Launcher
{
    internal enum LauncherLanguage
    {
        Chinese,
        English,
        German,
    }

    internal static class LauncherLocalization
    {
        private static LauncherLanguage language = LauncherLanguage.Chinese;

        internal static LauncherLanguage Language
        {
            get => language;
            set => language = value;
        }

        internal static void ToggleLanguage()
        {
            language = language switch
            {
                LauncherLanguage.Chinese => LauncherLanguage.English,
                LauncherLanguage.English => LauncherLanguage.German,
                _ => LauncherLanguage.Chinese,
            };
        }

        internal static string LanguageToggleLabel => language switch
        {
            LauncherLanguage.Chinese => "English",
            LauncherLanguage.English => "Deutsch",
            _ => "简体中文",
        };

        internal static string L(string english, string german, string? chinese = null) => language switch
        {
            LauncherLanguage.Chinese => chinese ?? english,
            LauncherLanguage.German => german,
            _ => english,
        };
    }
}
