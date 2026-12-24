using System;
using System.IO;
using System.Linq;
using System.Windows;
using MaterialDesignThemes.Wpf;

namespace QuanlyCongviecNhom.Services
{
    public static class ThemeService
    {
        private static readonly string ThemeConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Flowdesk", "theme.txt");

        public static bool IsDarkMode { get; private set; }

        public static void ApplySavedTheme()
        {
            bool savedDark = false;
            try
            {
                if (File.Exists(ThemeConfigPath))
                    savedDark = File.ReadAllText(ThemeConfigPath).Trim() == "Dark";
            }
            catch { }

            ApplyTheme(savedDark);
        }

        public static void ApplyTheme(bool isDark)
        {
            IsDarkMode = isDark;

            // 1. Đổi BaseTheme của MaterialDesign (5.x)
            var paletteHelper = new PaletteHelper();
            Theme theme = paletteHelper.GetTheme();
            theme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
            paletteHelper.SetTheme(theme);

            // 2. Đổi Colors.xaml <-> ColorsDark.xaml trong Application.Resources
            if (Application.Current != null)
            {
                var merged = Application.Current.Resources.MergedDictionaries;
                var existingColorDict = merged.FirstOrDefault(d =>
                    d.Source != null &&
                    (d.Source.OriginalString.EndsWith("Resources/Colors.xaml", StringComparison.OrdinalIgnoreCase) ||
                     d.Source.OriginalString.EndsWith("Resources/ColorsDark.xaml", StringComparison.OrdinalIgnoreCase)));

                string targetPath = isDark ? "Resources/ColorsDark.xaml" : "Resources/Colors.xaml";
                var newDict = new ResourceDictionary { Source = new Uri(targetPath, UriKind.Relative) };

                if (existingColorDict != null)
                {
                    int index = merged.IndexOf(existingColorDict);
                    merged[index] = newDict;
                }
                else
                {
                    merged.Add(newDict);
                }
            }

            // 3. Lưu lại lựa chọn
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemeConfigPath)!);
                File.WriteAllText(ThemeConfigPath, isDark ? "Dark" : "Light");
            }
            catch { }
        }
    }
}