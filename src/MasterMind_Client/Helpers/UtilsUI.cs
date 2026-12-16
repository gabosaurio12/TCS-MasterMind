using System.Globalization;
using System.Windows.Media;
using System.Windows.Navigation;

namespace MasterMind_Client.Helpers
{
    public static class UtilsUI
    {
        public static readonly SolidColorBrush OnlineGreen =
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3FBF4F"));
        public static readonly SolidColorBrush OfflineGray = 
            new SolidColorBrush((Color) ColorConverter.ConvertFromString("#929292"));

        public static Brush GetOnlineBrush(bool isOnline)
        {
            return isOnline ? OnlineGreen : OfflineGray;
        }

        public static void ToggleLanguage()
        {
            string usLanguage = "en-US";
            string mxLanguage = "es-MX";
            var currentCulture = System.Threading.Thread.CurrentThread.CurrentUICulture.Name;

            CultureInfo newCulture;
            if (currentCulture == mxLanguage)
            {
                newCulture = new CultureInfo(usLanguage);
            }
            else
            {
                newCulture = new CultureInfo(mxLanguage);
            }

            System.Threading.Thread.CurrentThread.CurrentUICulture = newCulture;
            CultureInfo.DefaultThreadCurrentUICulture = newCulture;
        }

        public static void ChangeLanguage(NavigationService navigation)
        {
            ToggleLanguage();
            navigation.Refresh();
        }
    }
}
