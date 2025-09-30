using System.Windows;
using System.Windows.Media;

namespace Hesap_Makinesi
{
    public static class ThemeManager
    {
        public enum Theme { Light, Dark }

        public static void ApplyTheme(Application app, Theme theme)
        {
            if (app == null) return;
            if (theme == Theme.Light)
            {
                app.Resources["BackgroundBrush"] = new SolidColorBrush(Colors.White);
                app.Resources["ForegroundBrush"] = new SolidColorBrush(Colors.Black);
                app.Resources["CardBrush"] = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                app.Resources["AccentBrush"] = new SolidColorBrush(Color.FromRgb(212, 175, 55));
            }
            else
            {
                app.Resources["BackgroundBrush"] = new SolidColorBrush(Color.FromRgb(14, 15, 17));
                app.Resources["ForegroundBrush"] = new SolidColorBrush(Color.FromRgb(241, 241, 241));
                app.Resources["CardBrush"] = new SolidColorBrush(Color.FromRgb(21, 22, 25));
                app.Resources["AccentBrush"] = new SolidColorBrush(Color.FromRgb(212, 175, 55));
            }
        }
    }
}
