using MasterMind_Client.AvatarManagement;
using MasterMind_Client.ServerEndpoints;
using log4net;
using log4net.Config;
using log4net.Repository.Hierarchy;
using MasterMind_Client.PlayerService;
using MasterMind_Client.ViewModels.Services;
using System.Globalization;
using System.ServiceModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using MasterMind_Client.Helpers;
using System;

namespace MasterMind_Client
{
    /// <summary>
    /// Interaction logic for App.xaml.
    /// </summary>
    public partial class App : Application
    {
        private const string UiTestDeletePlayerArgument = "--ui-test-delete-player";
        private const string UiTestSignupUsernamePrefix = "uitest_";
        private const string UiTestLoginUsername = "TestUser";
        private const string SuccessfulPlayerDeletion = "Success";
        private const int UiTestDeleteArgumentCount = 2;
        private const int MissingPlayerId = 0;
        private const int SuccessfulExitCode = 0;
        private const int FailedExitCode = 1;
        private static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            CultureInfo cultureToUse = DetermineStartupCulture();

            System.Threading.Thread.CurrentThread.CurrentUICulture = cultureToUse;
            CultureInfo.DefaultThreadCurrentUICulture = cultureToUse;

            XmlConfigurator.Configure();
            AvatarCache.DeleteOrphanSessions();

#if DEBUG
            if (TryDeleteUiTestPlayer(e.Args))
            {
                return;
            }
#endif

            AppServices.NavigationService = new NavigationServiceAdapter();
            AppServices.DialogService = new DialogService();
            AppServices.MusicService = new MusicService();
            AppServices.MusicService.Play();
            AppServices.SoundEffectService = new SoundEffectService();
            EventManager.RegisterClassHandler(typeof(ButtonBase), ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));

            var mainWindow = new MainWindow();

            if (!IsUiTestLaunch(e.Args) && MasterMind_Client.Properties.Settings.Default.RememberLogin &&
                 !string.IsNullOrEmpty(MasterMind_Client.Properties.Settings.Default.SavedUsername))
            {
                try
                {
                    var savedPlayer = ServiceClientFactory.CreatePlayerClient().GetPlayerByUsername(
                    MasterMind_Client.Properties.Settings.Default.SavedUsername);

                    if (savedPlayer != null)
                    {
                        CurrentPlayer.Instance.SetCurrentPlayer(savedPlayer);
                        mainWindow.Source = new System.Uri("Pages/MainPage.xaml", System.UriKind.Relative);
                    }
                }
                catch (FaultException<ErrorMessage> faultException)
                {
                    logger.WarnFormat(faultException.Detail.Message);
                    MessageBox.Show(faultException.Detail.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (FaultException faultException)
                {
                    logger.Error(faultException);
                    MessageBox.Show("An unexpected error occurred.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (CommunicationException communicationException)
                {
                    logger.Error(communicationException);
                    MessageBox.Show("An unexpected error occurred.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }

            }

            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            AppServices.MusicService?.Stop();
            CurrentPlayer.Instance.RegisterOffline();
            AvatarCache.ClearSession();
            base.OnExit(e);
        }

        private static void OnButtonClick(object sender, RoutedEventArgs e)
        {
            if (!SoundEffects.GetIsSilent((DependencyObject)sender))
            {
                AppServices.SoundEffectService.Play(SoundEffect.ButtonClick);
            }
        }

        private static bool IsUiTestLaunch(string[] arguments)
        {
            return Array.Exists(arguments, argument =>
                string.Equals(argument, "--ui-test", StringComparison.OrdinalIgnoreCase)
                || string.Equals(argument, UiTestDeletePlayerArgument, StringComparison.OrdinalIgnoreCase));
        }

#if DEBUG
        private static bool TryDeleteUiTestPlayer(string[] arguments)
        {
            if (arguments.Length == 0 || !string.Equals(
                    arguments[0], UiTestDeletePlayerArgument, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            int exitCode = DeleteUiTestPlayer(arguments);
            Current.Shutdown(exitCode);
            return true;
        }

        private static int DeleteUiTestPlayer(string[] arguments)
        {
            if (arguments.Length != UiTestDeleteArgumentCount || !IsUiTestAccount(arguments[1]))
            {
                logger.Error("UI test account cleanup requires a 'uitest_' or 'TestUser' username.");
                return FailedExitCode;
            }

            try
            {
                return DeletePlayerByUsername(arguments[1]);
            }
            catch (FaultException<PlayerService.ErrorMessage> faultException)
            {
                logger.Error("The server rejected UI test account cleanup.", faultException);
            }
            catch (FaultException faultException)
            {
                logger.Error("Server fault during UI test account cleanup.", faultException);
            }
            catch (CommunicationException communicationException)
            {
                logger.Error("Communication failure during UI test account cleanup.", communicationException);
            }
            catch (TimeoutException timeoutException)
            {
                logger.Error("Timed out during UI test account cleanup.", timeoutException);
            }

            return FailedExitCode;
        }

        private static bool IsUiTestAccount(string username)
        {
            return username.StartsWith(UiTestSignupUsernamePrefix, StringComparison.Ordinal)
                || string.Equals(username, UiTestLoginUsername, StringComparison.Ordinal);
        }

        private static int DeletePlayerByUsername(string username)
        {
            using (var client = ServiceClientFactory.CreatePlayerClient())
            {
                var player = client.GetPlayerByUsername(username);
                if (player == null || player.PlayerId == MissingPlayerId)
                {
                    return SuccessfulExitCode;
                }

                string result = client.DeletePlayer(player.PlayerId);
                if (result != SuccessfulPlayerDeletion)
                {
                    logger.ErrorFormat("The server did not delete UI test account {0}: {1}", username, result);
                    return FailedExitCode;
                }

                return SuccessfulExitCode;
            }
        }
#endif

        private static CultureInfo DetermineStartupCulture()
        {
            var systemCulture = CultureInfo.CurrentUICulture;

            if (systemCulture.TwoLetterISOLanguageName == "es")
            {
                return new CultureInfo("es-MX");
            }
            else
            {
                return new CultureInfo("en-US");
            }
        }
    }
}
