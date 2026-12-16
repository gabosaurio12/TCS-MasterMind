using log4net;
using MasterMind_Client.Helpers;
using MasterMind_Client.MatchService;
using MasterMind_Client.ViewModels.Base;
using MasterMind_Client.ViewModels.Pages.MatchPages.MatchHelpers;
using MasterMind_Client.ViewModels.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace MasterMind_Client.ViewModels.Pages.MatchPages.MatchTries
{
    public class MatchTriesViewModel : ViewModelBase, MatchConnectionGuard.IListener
    {
        private const string RoomsPageRoute = "Pages/RoomsPages/RoomsPage.xaml";
        private const string MainPageRoute = "Pages/MainPage.xaml";
        private const string TriesExhaustedResult = "TriesExhausted";

        private static readonly ILog logger = LogManager.GetLogger(typeof(MatchTriesViewModel));

        private readonly int roomId;
        private readonly INavigationService navigationService;
        private readonly IDialogService dialogService;
        private readonly MatchCallbackHandler callbackHandler = new MatchCallbackHandler();
        private readonly MatchConnectionGuard connection;

        private int remainingTries;
        private int maxTries;
        private int currentRowIndex;
        private bool isSending;
        private bool isFinished;
        private bool isRoundClosed;
        private bool isSubscribed;
        private bool disposed;
        private bool isWaitingForOpponent;
        private bool isMenuOpen;
        private bool isReconnecting;
        private bool hadConnectionInterruption;
        private RoundResult pendingResult;
        private IReadOnlyList<PinColour> lastCode;
        private PaletteColourViewModel selectedColour;

        public int RemainingTries
        {
            get => remainingTries;
            private set => SetProperty(ref remainingTries, value);
        }

        public bool IsWaitingForOpponent
        {
            get => isWaitingForOpponent;
            private set => SetProperty(ref isWaitingForOpponent, value);
        }

        public bool IsReconnecting
        {
            get => isReconnecting;
            private set => SetProperty(ref isReconnecting, value);
        }

        public bool IsMenuOpen
        {
            get => isMenuOpen;
            private set => SetProperty(ref isMenuOpen, value);
        }

        public MatchScoreViewModel Score { get; } = new MatchScoreViewModel();

        public ObservableCollection<MatchRowViewModel> TriesRows { get; } =
            new ObservableCollection<MatchRowViewModel>();

        public ObservableCollection<PaletteColourViewModel> PaletteColours { get; } =
            new ObservableCollection<PaletteColourViewModel>();

        public ICommand SelectColourCommand { get; }

        public ICommand TryCommand { get; }

        public ICommand OpenMenuCommand { get; }

        public MatchTriesViewModel(Uri uri, INavigationService navigationService, IDialogService dialogService)
        {
            this.navigationService = navigationService;
            this.dialogService = dialogService;
            roomId = RouteQuery.GetInt(uri, "roomId");
            connection = new MatchConnectionGuard(callbackHandler, CurrentPlayer.Instance.Username, this);

            callbackHandler.OpponentFinished += OnOpponentFinished;
            callbackHandler.RoundResolved += OnRoundResolved;
            callbackHandler.OpponentAbandoned += OnOpponentAbandoned;
            callbackHandler.OpponentConnectionLost += OnOpponentConnectionLost;

            CreateBoard();
            CreatePalette();
            SelectColourCommand = new RelayCommand(parameter => SelectColour(parameter as PaletteColourViewModel));
            TryCommand = new RelayCommand(async _ => await SubmitTryAsync(), _ => CanSubmitTry());
            OpenMenuCommand = new RelayCommand(_ => OpenMenu());
        }

        public async Task InitializeAsync()
        {
            if (roomId == 0)
            {
                NavigateTo(RoomsPageRoute);
                return;
            }

            if (await SubscribeAsync())
            {
                await LoadRemainingTriesAsync();
            }
        }

        public void Dispose()
        {
            disposed = true;
            callbackHandler.OpponentFinished -= OnOpponentFinished;
            callbackHandler.RoundResolved -= OnRoundResolved;
            callbackHandler.OpponentAbandoned -= OnOpponentAbandoned;
            callbackHandler.OpponentConnectionLost -= OnOpponentConnectionLost;
            connection.DisposeResourcesAfter(UnsubscribeAsync());
        }

        private MatchRowViewModel CurrentRow => TriesRows[currentRowIndex];

        public void OnReconnectingChanged(bool isReconnecting)
        {
            IsReconnecting = isReconnecting;
            if (isReconnecting)
            {
                hadConnectionInterruption = true;
            }
        }

        public async Task OnReconnected(MatchSession session)
        {
            isSubscribed = true;
            logger.InfoFormat(
                "The match reconnected. Active: {0}; match over: {1}.",
                session.Snapshot.IsActive,
                session.Snapshot.IsMatchOver);
            if (session.Snapshot.IsMatchOver)
            {
                LeaveAfterMatchOver(session.Snapshot);
                return;
            }

            if (!session.Snapshot.IsActive)
            {
                LeaveAfterConnectionLost(NavigateToRoomsPage);
                return;
            }

            Score.Update(session.Snapshot.Scores, CurrentPlayer.Instance.Username);
            if (maxTries == 0)
            {
                await LoadRemainingTriesAsync();
            }
        }

        public void OnConnectionLost()
        {
            CloseRound();
            dialogService.ShowError(Properties.Resources.Match_ReconnectStatusUnknown);
            NavigateToMainPage();
        }

        private void LeaveAfterMatchOver(MatchSnapshot snapshot)
        {
            CloseRound();
            if (!CurrentPlayer.Instance.IsGuest)
            {
                PersonalRecordStatus status = MatchScoreViewModel.GetPersonalRecordStatus(
                    snapshot.Scores, CurrentPlayer.Instance.Username);
                dialogService.ShowMatchRecordStatus(status);
            }

            NavigateToRoomsPage();
        }

        private void LeaveAfterConnectionLost(Action destination)
        {
            CloseRound();
            dialogService.ShowError(Properties.Resources.Match_ReconnectStatusUnknown);
            destination();
        }

        private void NavigateToMainPage()
        {
            NavigateTo(MainPageRoute);
        }

        private void NavigateToRoomsPage()
        {
            NavigateTo(RoomsPageRoute);
        }

        private void CreateBoard()
        {
            for (int index = 0; index < MatchRules.BoardRowCount; index++)
            {
                TriesRows.Add(new MatchRowViewModel(PlacePin));
            }
        }

        private void CreatePalette()
        {
            foreach (PinColour colour in Enum.GetValues(typeof(PinColour)))
            {
                PaletteColours.Add(new PaletteColourViewModel(colour));
            }

            SelectColour(PaletteColours.First());
        }

        private void OpenMenu()
        {
            if (disposed || IsMenuOpen)
            {
                return;
            }

            IsMenuOpen = dialogService.ShowMatchMenu(ExitMatchAsync, CloseMenu);
        }

        private void CloseMenu()
        {
            IsMenuOpen = false;
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ExitMatchAsync()
        {
            CloseRound();
            await UnsubscribeAsync();
            await new RoomEscapeNotifier(dialogService).NotifyAsync(roomId);
            NavigateTo(RoomsPageRoute);
        }

        private void SelectColour(PaletteColourViewModel colour)
        {
            if (colour != null && !IsMenuOpen)
            {
                foreach (var entry in PaletteColours)
                {
                    entry.IsSelected = entry == colour;
                }

                selectedColour = colour;
            }
        }

        private void PlacePin(MatchPinSlotViewModel slot)
        {
            if (isFinished || IsMenuOpen || !CurrentRow.PinSlots.Contains(slot))
            {
                return;
            }

            AppServices.SoundEffectService.Play(SoundEffect.PinSelect);
            slot.Colour = selectedColour.Colour;
            CommandManager.InvalidateRequerySuggested();
        }

        private bool CanSubmitTry()
        {
            return RemainingTries > 0 && !isSending && !isFinished && !IsMenuOpen && !IsReconnecting
                && CurrentRow.IsComplete;
        }

        private async Task<bool> SubscribeAsync()
        {
            try
            {
                await connection.Client.SubscribeAsync(CurrentPlayer.Instance.Username);
                isSubscribed = true;
            }
            catch (FaultException<MatchService.ErrorMessage> faultException)
            {
                logger.WarnFormat("{0}", faultException.Detail.Message);
                LeaveAfterError(faultException.Detail.Message);
            }
            catch (FaultException faultException)
            {
                logger.Error(faultException);
                LeaveAfterError(faultException.Message);
            }
            catch (Exception communicationException)
                when (MatchConnectionGuard.IsConnectionFailure(communicationException))
            {
                logger.Error(communicationException);
                connection.NotifyConnectionFailure(communicationException);
            }

            return isSubscribed;
        }

        private Task UnsubscribeAsync()
        {
            if (!isSubscribed)
            {
                return Task.CompletedTask;
            }

            isSubscribed = false;
            return connection.UnsubscribeAsync(CurrentPlayer.Instance.Username);
        }

        private async Task LoadRemainingTriesAsync()
        {
            try
            {
                maxTries = await connection.Client.GetMaxTriesAsync(CurrentPlayer.Instance.Username);
                RemainingTries = maxTries;
            }
            catch (FaultException<ErrorMessage> faultException)
            {
                logger.WarnFormat("{0}", faultException.Detail.Message);
                LeaveAfterError(faultException.Detail.Message);
            }
            catch (FaultException faultException)
            {
                logger.Error(faultException);
                LeaveAfterError(faultException.Message);
            }
            catch (Exception communicationException)
                when (MatchConnectionGuard.IsConnectionFailure(communicationException))
            {
                logger.Error(communicationException);
                connection.NotifyConnectionFailure(communicationException);
            }
        }

        private async Task SubmitTryAsync()
        {
            isSending = true;

            try
            {
                await RequestTryAsync(CurrentRow.GetCode());
            }
            finally
            {
                isSending = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private async Task RequestTryAsync(IReadOnlyList<PinColour> code)
        {
            try
            {
                var clues = await connection.Client.ValidateTryAsync(
                    CurrentPlayer.Instance.Username, MatchColourMapper.ToCodeTry(code));
                HandleClues(clues, code);
            }
            catch (FaultException<MatchService.ErrorMessage> faultException)
            {
                logger.WarnFormat("{0}", faultException.Detail.Message);
                HandleFault(faultException.Detail.Message);
            }
            catch (FaultException faultException)
            {
                logger.Error(faultException);
                dialogService.ShowServerError(faultException.Message);
            }
            catch (Exception communicationException)
                when (MatchConnectionGuard.IsConnectionFailure(communicationException))
            {
                logger.Error(communicationException);
                connection.NotifyConnectionFailure(communicationException);
            }
        }

        private void HandleClues(Clues clues, IReadOnlyList<PinColour> code)
        {
            CurrentRow.ApplyClues(clues.CluesResult);
            var effect = clues.IsCorrect ? SoundEffect.CodeTryCorrect : SoundEffect.CodeTryResult;
            AppServices.SoundEffectService.Play(effect);

            if (clues.IsCorrect)
            {
                FinishWon(code);
                return;
            }

            RemainingTries--;
            if (RemainingTries == 0)
            {
                FinishLost();
                return;
            }

            AdvanceRow();
        }

        private void HandleFault(string errorDetail)
        {
            if (errorDetail == TriesExhaustedResult)
            {
                FinishLost();
                return;
            }

            dialogService.ShowServerError(errorDetail);
        }

        private void AdvanceRow()
        {
            if (currentRowIndex < TriesRows.Count - 1)
            {
                currentRowIndex++;
                return;
            }

            TriesRows[0].CopyFrom(CurrentRow);
            foreach (var row in TriesRows.Skip(1))
            {
                row.Clear();
            }

            currentRowIndex = 1;
        }

        private void FinishWon(IReadOnlyList<PinColour> code)
        {
            lastCode = code;
            FinishLocally();
        }

        private void FinishLost()
        {
            FinishLocally();
        }

        private void FinishLocally()
        {
            isFinished = true;
            if (isRoundClosed)
            {
                return;
            }

            if (pendingResult != null)
            {
                ShowResult(pendingResult);
                return;
            }

            IsWaitingForOpponent = true;
        }

        private static void OnOpponentFinished(object sender, OpponentProgress progress)
        {
            logger.InfoFormat("Opponent {0} finished (solved: {1}, tries: {2})",
                progress.Username, progress.Solved, progress.TriesUsed);
        }

        private void OnRoundResolved(object sender, RoundResult result)
        {
            if (disposed || isRoundClosed)
            {
                return;
            }

            if (!isFinished)
            {
                pendingResult = result;
                return;
            }

            ShowResult(result);
        }

        private void OnOpponentAbandoned(object sender, string username)
        {
            EndRoundForOpponent(Properties.Resources.MatchTries_OpponentAbandoned);
        }

        private void OnOpponentConnectionLost(object sender, string username)
        {
            EndRoundForOpponent(Properties.Resources.MatchTries_OpponentConnectionLost);
        }

        private void EndRoundForOpponent(string message)
        {
            if (disposed || isRoundClosed)
            {
                return;
            }

            CloseRound();
            dialogService.CloseMatchMenu();
            dialogService.ShowSuccess(message, ReturnToRoom);
        }

        private void CloseRound()
        {
            isRoundClosed = true;
            isFinished = true;
            IsWaitingForOpponent = false;
        }

        private void ShowResult(RoundResult result)
        {
            CloseRound();
            string ownUsername = CurrentPlayer.Instance.Username;
            Score.Update(result.Scores, ownUsername);
            Action continued;
            if (result.IsMatchOver)
            {
                continued = () => ContinueAfterMatchOver(result);
            }
            else
            {
                continued = StartNextRound;
            }

            if (string.Equals(result.WinnerUsername, ownUsername, StringComparison.OrdinalIgnoreCase))
            {
                dialogService.ShowYouWon(lastCode, continued);
                return;
            }

            dialogService.ShowGameOver(BuildLossTitle(result), continued);
        }

        private void ContinueAfterMatchOver(RoundResult result)
        {
            if (!CurrentPlayer.Instance.IsGuest)
            {
                PersonalRecordStatus status = MatchScoreViewModel.GetPersonalRecordStatus(
                    result.Scores, CurrentPlayer.Instance.Username);
                if (hadConnectionInterruption || status == PersonalRecordStatus.SaveFailed)
                {
                    dialogService.ShowMatchRecordStatus(status);
                }
            }

            ReturnToRoom();
        }

        private static string BuildLossTitle(RoundResult result)
        {
            if (string.IsNullOrEmpty(result.WinnerUsername))
            {
                return Properties.Resources.MatchTries_RoundTie;
            }

            return result.IsMatchOver
                ? Properties.Resources.MatchTries_MatchLost
                : Properties.Resources.MatchTries_RoundLost;
        }

        private void StartNextRound()
        {
            if (!disposed)
            {
                foreach (var row in TriesRows)
                {
                    row.Clear();
                }

                currentRowIndex = 0;
                pendingResult = null;
                lastCode = null;
                isRoundClosed = false;
                isFinished = false;
                RemainingTries = maxTries;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ReturnToRoom()
        {
            NavigateTo($"Pages/RoomsPages/RoomPage.xaml?roomId={roomId}");
        }

        private void LeaveAfterError(string errorDetail)
        {
            dialogService.ShowServerError(errorDetail);
            NavigateTo(RoomsPageRoute);
        }

        private void NavigateTo(string route)
        {
            navigationService.Navigate(new Uri(route, UriKind.Relative));
        }
    }
}
