using System;
using System.Threading.Tasks;
using MasterMind_Client.Helpers;
using MasterMind_Client.ViewModels.Base;
using MasterMind_Client.ViewModels.Services;

namespace MasterMind_Client.ViewModels.Pages
{
    public class MainPageViewModel : ViewModelBase
    {
        public RelayCommand PlayCommand { get; }

        public RelayCommand ProfileCommand { get; }

        public RelayCommand FriendsCommand { get; }

        public RelayCommand ExitCommand { get; }

        public bool IsRegisteredPlayer { get; } = !CurrentPlayer.Instance.IsGuest;

        public RelayCommand LanguageCommand { get; }

        private readonly INavigationService navigationService;
        private readonly IDialogService dialogService;

        public MainPageViewModel(INavigationService navigationService, IDialogService dialogService)
        {
            this.navigationService = navigationService;
            this.dialogService = dialogService;
            PlayCommand = new RelayCommand(_ => NavigateTo("Pages/RoomsPages/RoomsPage.xaml"));
            ProfileCommand = new RelayCommand(_ => NavigateTo("Pages/ProfilePage.xaml"));
            FriendsCommand = new RelayCommand(_ => dialogService.ShowFriends());
            ExitCommand = new RelayCommand(_ => dialogService.ShowLogOut());
            LanguageCommand = new RelayCommand(_ => ChangeLanguage());
            _ = RegisterOnline();
        }

        private async Task RegisterOnline()
        {
            if (!await CurrentPlayer.Instance.RegisterOnlineAsync())
            {
                dialogService.ShowError(Properties.Resources.ErrorNotification_PlayerAlreadyLoggedIn);
                NavigateTo("Pages/LoginPage.xaml");
            }
        }

        private void NavigateTo(string uri)
        {
            navigationService.Navigate(new Uri(uri, UriKind.Relative));
        }

        private void ChangeLanguage()
        {
            UtilsUI.ToggleLanguage();
            navigationService.Refresh();
        }
    }
}
