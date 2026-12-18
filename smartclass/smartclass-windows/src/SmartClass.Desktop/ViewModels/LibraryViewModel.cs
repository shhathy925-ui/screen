using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartClass.Core.Localization;
using SmartClass.Core.Models;
using SmartClass.Desktop.Services;
using SmartClass.Storage.Repositories;

namespace SmartClass.Desktop.ViewModels;

public sealed class LessonDisplayItem
{
    public LessonSummary Summary { get; init; } = new();
    public string PagesCountDisplay { get; init; } = string.Empty;
    public string UpdatedDisplay { get; init; } = string.Empty;
}

public sealed class SessionDisplayItem
{
    public SessionRecord Record { get; init; } = new();
    public string EndReasonDisplay { get; init; } = string.Empty;
}

public sealed partial class LibraryViewModel : ObservableObject
{
    private readonly ILessonRepository _lessonRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly IDialogService _dialogService;

    public WpfLocalizationService Loc { get; }

    public ObservableCollection<LessonDisplayItem> Lessons { get; } = new();
    public ObservableCollection<SessionDisplayItem> RecentSessions { get; } = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    public bool IsLessonsEmpty => Lessons.Count == 0;
    public bool IsSessionsEmpty => RecentSessions.Count == 0;

    public event EventHandler<Lesson>? LessonOpenRequested;

    public LibraryViewModel(
        ILessonRepository lessonRepository,
        ISessionRepository sessionRepository,
        IDialogService dialogService,
        WpfLocalizationService localization)
    {
        _lessonRepository = lessonRepository;
        _sessionRepository = sessionRepository;
        _dialogService = dialogService;
        Loc = localization;

        Loc.LanguageChanged += (_, _) => Refresh();
        Refresh();
    }

    partial void OnSearchQueryChanged(string value)
    {
        RefreshLessons();
    }

    [RelayCommand]
    public void Refresh()
    {
        RefreshLessons();
        RefreshSessions();
    }

    [RelayCommand]
    private void OpenLesson(LessonDisplayItem? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            var lesson = _lessonRepository.GetLessonById(item.Summary.Id);
            if (lesson is null)
            {
                _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.LessonLoadFailed"]);
                return;
            }

            LessonOpenRequested?.Invoke(this, lesson);
        }
        catch
        {
            _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.LessonLoadFailed"]);
        }
    }

    [RelayCommand]
    private void DeleteLesson(LessonDisplayItem? item)
    {
        if (item is null)
        {
            return;
        }

        bool confirmed = _dialogService.ShowConfirmation(
            Loc["Library.ConfirmDeleteTitle"],
            Loc.Format("Library.ConfirmDeleteMessage", item.Summary.Title));

        if (!confirmed)
        {
            return;
        }

        _lessonRepository.DeleteLesson(item.Summary.Id);
        RefreshLessons();
    }

    private void RefreshLessons()
    {
        Lessons.Clear();
        foreach (var summary in _lessonRepository.ListLessons(SearchQuery))
        {
            Lessons.Add(new LessonDisplayItem
            {
                Summary = summary,
                PagesCountDisplay = Loc.Format("Library.PagesCount", summary.PageCount),
                UpdatedDisplay = Loc.Format("Library.LastUpdated", summary.UpdatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))
            });
        }
        OnPropertyChanged(nameof(IsLessonsEmpty));
    }

    private void RefreshSessions()
    {
        RecentSessions.Clear();
        foreach (var session in _sessionRepository.GetRecentSessions(25))
        {
            RecentSessions.Add(new SessionDisplayItem
            {
                Record = session,
                EndReasonDisplay = LocalizationCatalog.GetSessionEndReasonString(Loc.CurrentLanguage, session.EndReason)
            });
        }
        OnPropertyChanged(nameof(IsSessionsEmpty));
    }
}
