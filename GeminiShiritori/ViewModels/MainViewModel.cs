using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Storage;
using GeminiShiritori.Commands;
using GeminiShiritori.Gemini;
using GeminiShiritori.Models;

namespace GeminiShiritori.ViewModels;

public enum AppPage { Title, Rules, Game, Scores }

/// <summary>Shared MAUI view-model for navigation, game state, Gemini and score history.</summary>
public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private IGeminiService? _geminiService;
    private Shiritori? _game;
    private AppPage _currentPage = AppPage.Title;
    private string _playerInput = string.Empty;
    private string _lastResponse = "Welcome! Enter a word to begin.";
    private string _statusMessage = string.Empty;
    private string _apiKeyInput = string.Empty;
    private string _apiKeyStatus = "Add your Gemini API key to enable the game.";
    private bool _isBusy;
    private bool _hasRecordedCurrentGame;

    public ObservableCollection<Turn> Turns { get; } = new();
    public ObservableCollection<GameScore> Scores { get; } = new();

    public MainViewModel()
    {
        PlayCommand = new RelayCommand(_ => StartGame());
        LearnRulesCommand = new RelayCommand(_ => CurrentPage = AppPage.Rules);
        ShowScoresCommand = new RelayCommand(_ => CurrentPage = AppPage.Scores);
        BackToTitleCommand = new RelayCommand(_ => CurrentPage = AppPage.Title);
        SendCommand = new RelayCommand(async _ => await SendAsync(), _ => CanSend);
        NewGameCommand = new RelayCommand(_ => StartGame());
        SaveApiKeyCommand = new RelayCommand(async _ => await SaveApiKeyAsync(), _ => !string.IsNullOrWhiteSpace(ApiKeyInput));
        _ = LoadSavedApiKeyAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AppPage CurrentPage
    {
        get => _currentPage;
        set { if (_currentPage == value) return; _currentPage = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsTitleVisible)); OnPropertyChanged(nameof(IsRulesVisible)); OnPropertyChanged(nameof(IsGameVisible)); OnPropertyChanged(nameof(IsScoresVisible)); }
    }
    public bool IsTitleVisible => CurrentPage == AppPage.Title;
    public bool IsRulesVisible => CurrentPage == AppPage.Rules;
    public bool IsGameVisible => CurrentPage == AppPage.Game;
    public bool IsScoresVisible => CurrentPage == AppPage.Scores;
    public string PlayerInput { get => _playerInput; set { if (SetField(ref _playerInput, value)) RaiseCommandStates(); } }
    public string ApiKeyInput { get => _apiKeyInput; set { if (SetField(ref _apiKeyInput, value)) (SaveApiKeyCommand as RelayCommand)?.RaiseCanExecuteChanged(); } }
    public string ApiKeyStatus { get => _apiKeyStatus; private set => SetField(ref _apiKeyStatus, value); }
    public string LastResponse { get => _lastResponse; private set => SetField(ref _lastResponse, value); }
    public string StatusMessage { get => _statusMessage; private set => SetField(ref _statusMessage, value); }
    public bool IsBusy { get => _isBusy; private set { if (SetField(ref _isBusy, value)) { OnPropertyChanged(nameof(IsInputEnabled)); RaiseCommandStates(); } } }
    public string RequiredLetterText => _game?.RequiredLetter is char letter ? $"Your next word must start with: {char.ToUpperInvariant(letter)}" : "Your first word can start with any letter.";
    public string GameStateText => _game?.State switch { GameState.PlayerWon => "You won! Gemini couldn't find another valid word.", GameState.GeminiWon => "Game over — Gemini wins this round.", _ => "Your turn" };
    public bool IsGameOver => _game is not null && _game.State != GameState.InProgress;
    public bool IsInputEnabled => !IsBusy && !IsGameOver && _geminiService is not null;
    public bool CanSend => !IsBusy && !string.IsNullOrWhiteSpace(PlayerInput) && _game?.State == GameState.InProgress && _geminiService is not null;

    public ICommand PlayCommand { get; }
    public ICommand LearnRulesCommand { get; }
    public ICommand ShowScoresCommand { get; }
    public ICommand BackToTitleCommand { get; }
    public ICommand SendCommand { get; }
    public ICommand NewGameCommand { get; }
    public ICommand SaveApiKeyCommand { get; }

    private async Task LoadSavedApiKeyAsync()
    {
        try
        {
            string? key = await SecureStorage.Default.GetAsync("gemini_api_key");
            if (!string.IsNullOrWhiteSpace(key))
            {
                _geminiService = new GeminiService(key, "gemini-3.6-flash");
                ApiKeyStatus = "Gemini API key loaded from secure storage.";
                OnGamePropertiesChanged();
            }
        }
        catch (Exception ex) { ApiKeyStatus = $"Could not read the saved key: {ex.Message}"; }
    }

    private async Task SaveApiKeyAsync()
    {
        string key = ApiKeyInput.Trim();
        if (string.IsNullOrWhiteSpace(key)) return;
        try
        {
            await SecureStorage.Default.SetAsync("gemini_api_key", key);
            if (_geminiService is IDisposable oldService) oldService.Dispose();
            _geminiService = new GeminiService(key, "gemini-3.6-flash");
            ApiKeyInput = string.Empty;
            ApiKeyStatus = "API key saved securely. You can start playing!";
            StatusMessage = string.Empty;
            OnGamePropertiesChanged();
        }
        catch (Exception ex) { ApiKeyStatus = $"Could not save the API key: {ex.Message}"; }
    }

    private void StartGame()
    {
        Turns.Clear();
        PlayerInput = string.Empty;
        _hasRecordedCurrentGame = false;
        if (_geminiService is null)
        {
            _game = null;
            LastResponse = "Gemini is not configured yet.";
            StatusMessage = "Return to the title screen and save your Gemini API key.";
        }
        else
        {
            _game = new Shiritori(_geminiService);
            LastResponse = "Gemini is ready. Your turn!";
            StatusMessage = string.Empty;
        }
        OnGamePropertiesChanged();
        CurrentPage = AppPage.Game;
    }

    private async Task SendAsync()
    {
        if (_game is null || _geminiService is null) { StatusMessage = "Save your Gemini API key on the title screen first."; return; }
        if (_game.State != GameState.InProgress || string.IsNullOrWhiteSpace(PlayerInput)) return;
        string submittedWord = PlayerInput.Trim();
        PlayerInput = string.Empty;
        StatusMessage = "Asking Gemini…";
        IsBusy = true;
        try
        {
            MoveResult result = await _game.PlayAsync(submittedWord);
            switch (result.Outcome)
            {
                case MoveOutcome.NotWellFormed: LastResponse = "Please enter one English word using letters only."; break;
                case MoveOutcome.NotAWord: LastResponse = $"Gemini couldn't recognize ‘{submittedWord}’ as an English word. You lose this round."; break;
                case MoveOutcome.WrongLetter: LastResponse = "That word doesn't begin with the required letter. Gemini wins this round."; break;
                case MoveOutcome.AlreadyUsed: LastResponse = "That word has already been used. Gemini wins this round."; break;
                case MoveOutcome.PlayerWins:
                    if (result.PlayerTurn is not null) Turns.Add(result.PlayerTurn);
                    LastResponse = "Gemini couldn't find a valid word. You win!"; break;
                case MoveOutcome.Accepted:
                    if (result.PlayerTurn is not null) Turns.Add(result.PlayerTurn);
                    if (result.GeminiTurn is not null) { Turns.Add(result.GeminiTurn); LastResponse = $"Gemini: {result.GeminiTurn.Word}\n{result.GeminiTurn.Explanation ?? "(No explanation provided.)"}"; }
                    break;
            }
            if (_game.State != GameState.InProgress) RecordScoreOnce();
            else if (result.Outcome == MoveOutcome.Accepted && result.PlayerTurn?.WasCorrected == true) StatusMessage = $"Spelling adjusted: ‘{result.PlayerTurn.OriginalWord}’ → ‘{result.PlayerTurn.Word}’.";
            else StatusMessage = string.Empty;
        }
        catch (HttpRequestException) { StatusMessage = "Couldn't connect to Gemini. Check your internet connection."; }
        catch (TaskCanceledException) { StatusMessage = "Gemini took too long to respond. Please try again."; }
        catch (FormatException) { StatusMessage = "Gemini returned a response the game couldn't read. Please try again."; }
        catch (Exception ex) { StatusMessage = $"Something went wrong: {ex.Message}"; }
        finally { IsBusy = false; OnGamePropertiesChanged(); }
    }

    private void RecordScoreOnce()
    {
        if (_game is null || _hasRecordedCurrentGame) return;
        Scores.Add(new GameScore { GameNumber = Scores.Count + 1, WordsSubmitted = _game.History.Turns.Count(t => t.Player == Player.Human), Result = _game.State == GameState.PlayerWon ? "Win" : "Loss" });
        _hasRecordedCurrentGame = true;
    }

    private void OnGamePropertiesChanged()
    {
        OnPropertyChanged(nameof(RequiredLetterText)); OnPropertyChanged(nameof(GameStateText)); OnPropertyChanged(nameof(IsGameOver)); OnPropertyChanged(nameof(IsInputEnabled)); RaiseCommandStates();
    }
    private void RaiseCommandStates() => (SendCommand as RelayCommand)?.RaiseCanExecuteChanged();
    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null) { if (EqualityComparer<T>.Default.Equals(field, value)) return false; field = value; OnPropertyChanged(name); return true; }
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    public void Dispose() { if (_geminiService is IDisposable disposable) disposable.Dispose(); }
}
