using MasterMind_Client.RoomService;
using MasterMind_Client.ServerEndpoints;
using MasterMind_Client.ViewModels.Base;
using MasterMind_Client.ViewModels.Services;
using MasterMind_Client.ViewModels.UserControls;
using log4net;
using System;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.Threading.Tasks;

namespace MasterMind_Client.ViewModels.Pages.RoomsPages
{
    public class RoomsPageViewModel : ViewModelBase
    {

        private readonly static ILog logger = LogManager.GetLogger(typeof(RoomsPageViewModel));

        public ObservableCollection<MatchRoomViewModel> Rooms { get; }
        public MatchRoomViewModel SelectedRoom
        {
            get => _selectedRoom;
            set => SetProperty(ref _selectedRoom, value);
        }
        public RelayCommand JoinCommand { get; }
        public RelayCommand CodeCommand { get; }
        public RelayCommand CreateCommand { get; }
        public RelayCommand BackCommand { get; }
        public RelayCommand RefreshCommand { get; }
        private MatchRoomViewModel _selectedRoom;
        private readonly INavigationService navigationService;
        private readonly IDialogService dialogService;

        public RoomsPageViewModel(INavigationService navigationService, IDialogService dialogService)
        {
            this.navigationService = navigationService;
            this.dialogService = dialogService;
            Rooms = new ObservableCollection<MatchRoomViewModel>();
            JoinCommand = new RelayCommand(_ => Join());
            CodeCommand = new RelayCommand(_ => OpenRoomCodeModal());
            CreateCommand = new RelayCommand(_ => NavigateTo("Pages/RoomsPages/CreateRoomPage.xaml"));
            BackCommand = new RelayCommand(_ => NavigateTo("Pages/MainPage.xaml"));
            RefreshCommand = new RelayCommand(_ => Refresh());
            _ = LoadRoomsAsync();
        }

        private void Refresh()
        {
            SelectedRoom = null;
            _ = LoadRoomsAsync();
        }

        private async Task LoadRoomsAsync()
        {
            RoomServiceClient client = ServiceClientFactory.CreateRoomClient();
            try
            {
                var rooms = await client.GetPublicRoomsAsync();
                Rooms.Clear();
                foreach (var room in rooms)
                {
                    Rooms.Add(new MatchRoomViewModel(room));
                }
            }
            catch (FaultException<ErrorMessage> faultException)
            {
                logger.WarnFormat(faultException.Detail.Message);
                dialogService.ShowServerError(faultException.Detail.Message);
            }
            catch (FaultException faultException)
            {
                logger.Error(faultException);
                dialogService.ShowServerError(faultException.Message);
            }
            catch (Exception exception) when (IsConnectionFailure(exception))
            {
                logger.Error(exception);
                dialogService.ShowError(Properties.Resources.ErrorNotification_ServerDisconnected);
            }
            finally
            {
                CloseClient(client);
            }
        }

        private void Join()
        {
            if (SelectedRoom == null)
            {
                return;
            }

            var room = SelectedRoom.Room;
            RoomServiceClient client = ServiceClientFactory.CreateRoomClient();
            try
            {
                var result = client.JoinRoom(room, CurrentPlayer.Instance.Username);
                if (result.Equals("Success"))
                {
                    var uri = new Uri($"Pages/RoomsPages/RoomPage.xaml?roomId={room.RoomId}", UriKind.Relative);
                    navigationService.Navigate(uri);
                }
                else
                {
                    dialogService.ShowError(GetJoinErrorMessage(result));
                }
            }
            catch (FaultException<ErrorMessage> faultException)
            {
                logger.WarnFormat(faultException.Detail.Message);
                dialogService.ShowServerError(faultException.Detail.Message);
            }
            catch (FaultException faultException)
            {
                logger.Error(faultException);
                dialogService.ShowServerError(faultException.Message);
            }
            catch (Exception exception) when (IsConnectionFailure(exception))
            {
                logger.Error(exception);
                dialogService.ShowError(Properties.Resources.ErrorNotification_ServerDisconnected);
            }
            finally
            {
                CloseClient(client);
            }
        }

        private static bool IsConnectionFailure(Exception exception)
        {
            return exception is CommunicationException || exception is TimeoutException;
        }

        private static void CloseClient(RoomServiceClient client)
        {
            try
            {
                if (client.State == CommunicationState.Faulted)
                {
                    client.Abort();
                }
                else
                {
                    client.Close();
                }
            }
            catch (Exception exception) when (IsConnectionFailure(exception))
            {
                logger.Warn("The room client could not close cleanly; aborting it.", exception);
                client.Abort();
            }
        }

        private void OpenRoomCodeModal()
        {
            dialogService.ShowPrivateRoomCode(room => NavigateToRoom(room));
        }

        private void NavigateToRoom(Room room)
        {
            var uri = new Uri($"Pages/RoomsPages/RoomPage.xaml?roomId={room.RoomId}", UriKind.Relative);
            navigationService.Navigate(uri);
        }

        private static string GetJoinErrorMessage(string result)
        {
            string errorMessage;
            if (result.Equals("RoomIsFull"))
            {
                errorMessage = Properties.Resources.ErrorNotification_RoomFull;
            }
            else if (result.Equals("PlayerBlocked"))
            {
                errorMessage = Properties.Resources.ErrorNotification_PlayerBlocked;
            }
            else
            {
                errorMessage = Properties.Resources.ErrorNotification_ErrorJoiningMatchRoom;
            }

            return errorMessage;
        }

        private void NavigateTo(string uri)
        {
            navigationService.Navigate(new Uri(uri, UriKind.Relative));
        }
    }
}
