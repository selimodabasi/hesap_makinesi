using System.Windows;

namespace Hesap_Makinesi
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ThemeManager.ApplyTheme(this, ThemeManager.Theme.Dark);
        }
    }
}
