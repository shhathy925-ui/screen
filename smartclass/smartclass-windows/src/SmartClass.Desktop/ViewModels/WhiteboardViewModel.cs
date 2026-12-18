using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartClass.Core.Canvas;
using SmartClass.Core.Models;
using SmartClass.Desktop.Services;
using SmartClass.Pdf.Services;
using SmartClass.Storage.Database;
using SmartClass.Storage.Repositories;

namespace SmartClass.Desktop.ViewModels;

public sealed partial class WhiteboardViewModel : ObservableObject
{
    private readonly ILessonRepository _lessonRepository;
    private readonly IPdfDocumentService _pdfService;
    private readonly SmartClassDatabase _database;
    private readonly IDialogService _dialogService;
    private readonly ThemeManager _themeManager;

    private readonly Dictionary<string, WhiteboardHistory> _pageHistories = new(StringComparer.Ordinal);

    public WpfLocalizationService Loc { get; }

    [ObservableProperty]
    private WhiteboardHistory _activeHistory = new();

    public IReadOnlyList<string> ColorPalette { get; } =
    [
        "#38BDF8", // SMARTCLASS Light Blue
        "#FFFFFF", // Crisp White
        "#0B192C", // Deep Navy
        "#FACC15", // Yellow Highlighter / Pen
        "#22C55E", // Emerald Green
        "#F97316", // Orange
        "#EF4444", // Red
        "#C084FC"  // Violet
    ];

    [ObservableProperty]
    private Lesson _currentLesson;

    [ObservableProperty]
    private int _currentPageIndex;

    [ObservableProperty]
    private LessonPage? _currentPage;

    [ObservableProperty]
    private string _lessonTitle = string.Empty;

    [ObservableProperty]
    private string _lessonSubject = string.Empty;

    [ObservableProperty]
    private DrawingToolType _activeTool = DrawingToolType.Pen;

    [ObservableProperty]
    private string _activeColorHex = "#38BDF8";

    [ObservableProperty]
    private double _strokeThicknessPx = 4.0;

    [ObservableProperty]
    private int _redrawVersion;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public bool CanUndo => ActiveHistory.CanUndo;
    public bool CanRedo => ActiveHistory.CanRedo;
    public bool CanGoPrevious => CurrentPageIndex > 0;
    public bool CanGoNext => CurrentLesson.Pages.Count > 0 && CurrentPageIndex < CurrentLesson.Pages.Count - 1;
    public bool CanDeletePage => CurrentLesson.Pages.Count > 1;
    public string PageIndicatorText => Loc.Format("Whiteboard.PageIndicator", CurrentPageIndex + 1, Math.Max(1, CurrentLesson.Pages.Count));

    public event EventHandler? LessonSaved;

    public WhiteboardViewModel(
        ILessonRepository lessonRepository,
        IPdfDocumentService pdfService,
        SmartClassDatabase database,
        IDialogService dialogService,
        WpfLocalizationService localization,
        ThemeManager themeManager)
    {
        _lessonRepository = lessonRepository;
        _pdfService = pdfService;
        _database = database;
        _dialogService = dialogService;
        Loc = localization;
        _themeManager = themeManager;

        _currentLesson = CreateDefaultLesson();
        _lessonTitle = _currentLesson.Title;
        _lessonSubject = _currentLesson.Subject;
        _currentPage = _currentLesson.Pages[0];
        AttachHistoryForPage(_currentPage);

        Loc.LanguageChanged += (_, _) => OnPropertyChanged(nameof(PageIndicatorText));
    }

    public void LoadLesson(Lesson lesson)
    {
        ArgumentNullException.ThrowIfNull(lesson);
        if (lesson.Pages.Count == 0)
        {
            lesson.Pages.Add(new LessonPage
            {
                PageIndex = 0,
                BackgroundColorHex = GetDefaultPageBackgroundHex()
            });
        }

        _pageHistories.Clear();
        CurrentLesson = lesson;
        LessonTitle = lesson.Title;
        LessonSubject = lesson.Subject;
        SetCurrentPage(0);
        StatusMessage = string.Empty;
    }

    public void NotifySurfaceModified()
    {
        NotifyCanvasAndHistoryChanged();
    }

    [RelayCommand]
    private void SelectTool(DrawingToolType tool)
    {
        ActiveTool = tool;
    }

    [RelayCommand]
    private void SelectColor(string colorHex)
    {
        if (!string.IsNullOrWhiteSpace(colorHex))
        {
            ActiveColorHex = colorHex;
        }
    }

    [RelayCommand]
    private void Undo()
    {
        if (ActiveHistory.Undo())
        {
            RedrawVersion++;
        }
    }

    [RelayCommand]
    private void Redo()
    {
        if (ActiveHistory.Redo())
        {
            RedrawVersion++;
        }
    }

    [RelayCommand]
    private void ClearPage()
    {
        if (CurrentPage is null)
        {
            return;
        }

        if (CurrentPage.Strokes.Count == 0 && CurrentPage.Shapes.Count == 0)
        {
            return;
        }

        bool confirmed = _dialogService.ShowConfirmation(
            Loc["Whiteboard.ConfirmClearTitle"],
            Loc["Whiteboard.ConfirmClearMessage"]);

        if (!confirmed)
        {
            return;
        }

        ActiveHistory.ExecuteCommand(new ClearPageAnnotationsCommand(CurrentPage));
        RedrawVersion++;
    }

    [RelayCommand]
    private void NewLesson()
    {
        var fresh = CreateDefaultLesson();
        LoadLesson(fresh);
    }

    [RelayCommand]
    private void AddPage()
    {
        var newPage = new LessonPage
        {
            PageIndex = CurrentLesson.Pages.Count,
            BackgroundColorHex = GetDefaultPageBackgroundHex()
        };
        CurrentLesson.Pages.Add(newPage);
        SetCurrentPage(CurrentLesson.Pages.Count - 1);
    }

    [RelayCommand]
    private void DeleteCurrentPage()
    {
        if (!CanDeletePage)
        {
            return;
        }

        bool confirmed = _dialogService.ShowConfirmation(
            Loc["Whiteboard.ConfirmDeletePageTitle"],
            Loc["Whiteboard.ConfirmDeletePageMessage"]);

        if (!confirmed)
        {
            return;
        }

        string removedId = CurrentLesson.Pages[CurrentPageIndex].Id;
        _pageHistories.Remove(removedId);
        CurrentLesson.Pages.RemoveAt(CurrentPageIndex);
        for (int i = 0; i < CurrentLesson.Pages.Count; i++)
        {
            CurrentLesson.Pages[i].PageIndex = i;
        }

        SetCurrentPage(Math.Min(CurrentPageIndex, CurrentLesson.Pages.Count - 1));
    }

    [RelayCommand]
    private void PreviousPage()
    {
        if (CanGoPrevious)
        {
            SetCurrentPage(CurrentPageIndex - 1);
        }
    }

    [RelayCommand]
    private void NextPage()
    {
        if (CanGoNext)
        {
            SetCurrentPage(CurrentPageIndex + 1);
        }
    }

    [RelayCommand]
    private async Task OpenPdfAsync()
    {
        string? filePath = _dialogService.ShowOpenFileDialog(
            Loc["Dialog.PdfFilter"],
            Loc["Whiteboard.OpenPdf"]);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        try
        {
            IsBusy = true;
            string outputDir = Path.Combine(_database.AssetsDirectory, CurrentLesson.Id);
            var pages = await _pdfService.ImportPdfPagesAsync(filePath, outputDir);
            if (pages.Count == 0)
            {
                _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.PdfOpenFailed"]);
                return;
            }

            // If current lesson only has a single untouched blank page, replace it; otherwise append
            bool singleUntouchedPage = CurrentLesson.Pages.Count == 1
                && CurrentLesson.Pages[0].Strokes.Count == 0
                && CurrentLesson.Pages[0].Shapes.Count == 0
                && CurrentLesson.Pages[0].Images.Count == 0
                && string.IsNullOrWhiteSpace(CurrentLesson.Pages[0].BackgroundImagePath);

            if (singleUntouchedPage)
            {
                CurrentLesson.Pages.Clear();
                if (string.IsNullOrWhiteSpace(LessonTitle) || LessonTitle == Loc["Whiteboard.UntitledLesson"])
                {
                    LessonTitle = Path.GetFileNameWithoutExtension(filePath);
                }
            }

            int startIndex = CurrentLesson.Pages.Count;
            foreach (var p in pages)
            {
                p.PageIndex = CurrentLesson.Pages.Count;
                CurrentLesson.Pages.Add(p);
            }

            SetCurrentPage(startIndex);
            StatusMessage = Loc.Format("Whiteboard.PdfImportedSuccess", pages.Count);
        }
        catch
        {
            _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.PdfOpenFailed"]);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void InsertImage()
    {
        if (CurrentPage is null)
        {
            return;
        }

        string? filePath = _dialogService.ShowOpenFileDialog(
            Loc["Dialog.ImageFilter"],
            Loc["Whiteboard.InsertImage"]);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        try
        {
            string storedPath = _database.CopyAssetIntoLessonFolder(CurrentLesson.Id, filePath);
            var imgItem = new CanvasImageItem
            {
                LocalFilePath = storedPath,
                X = 0.2,
                Y = 0.15,
                Width = 0.55,
                Height = 0.55
            };

            ActiveHistory.ExecuteCommand(new AddImageCommand(CurrentPage, imgItem));
            RedrawVersion++;
            StatusMessage = Loc["Whiteboard.ImageInsertedSuccess"];
        }
        catch
        {
            _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.ImageInsertFailed"]);
        }
    }

    [RelayCommand]
    private void SaveLesson()
    {
        try
        {
            CurrentLesson.Title = string.IsNullOrWhiteSpace(LessonTitle)
                ? Loc["Whiteboard.UntitledLesson"]
                : LessonTitle.Trim();
            CurrentLesson.Subject = LessonSubject.Trim();
            LessonTitle = CurrentLesson.Title;

            _lessonRepository.SaveLesson(CurrentLesson);
            StatusMessage = Loc["Whiteboard.SavedSuccess"];
            LessonSaved?.Invoke(this, EventArgs.Empty);
        }
        catch
        {
            _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.LessonSaveFailed"]);
        }
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        string safeFileName = string.IsNullOrWhiteSpace(LessonTitle) ? "SMARTCLASS_Lesson" : LessonTitle.Trim();
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            safeFileName = safeFileName.Replace(invalid, '_');
        }

        string? destination = _dialogService.ShowSaveFileDialog(
            Loc["Dialog.PdfFilter"],
            $"{safeFileName}.pdf",
            Loc["Whiteboard.ExportPdf"]);

        if (string.IsNullOrWhiteSpace(destination))
        {
            return;
        }

        try
        {
            IsBusy = true;
            CurrentLesson.Title = string.IsNullOrWhiteSpace(LessonTitle)
                ? Loc["Whiteboard.UntitledLesson"]
                : LessonTitle.Trim();
            CurrentLesson.Subject = LessonSubject.Trim();

            await _pdfService.ExportLessonToPdfAsync(CurrentLesson, destination);
            StatusMessage = Loc["Whiteboard.ExportedSuccess"];
        }
        catch
        {
            _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Error.PdfExportFailed"]);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetCurrentPage(int index)
    {
        if (CurrentLesson.Pages.Count == 0)
        {
            CurrentPage = null;
            CurrentPageIndex = 0;
            ActiveHistory = new WhiteboardHistory();
        }
        else
        {
            CurrentPageIndex = Math.Clamp(index, 0, CurrentLesson.Pages.Count - 1);
            CurrentPage = CurrentLesson.Pages[CurrentPageIndex];
            AttachHistoryForPage(CurrentPage);
        }

        NotifyCanvasAndHistoryChanged();
        NotifyPageNavChanged();
    }

    private void AttachHistoryForPage(LessonPage page)
    {
        if (!_pageHistories.TryGetValue(page.Id, out var history))
        {
            history = new WhiteboardHistory();
            history.HistoryChanged += (_, _) => NotifyCanvasAndHistoryChanged();
            _pageHistories[page.Id] = history;
        }

        ActiveHistory = history;
    }

    private void NotifyCanvasAndHistoryChanged()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        RedrawVersion++;
    }

    private void NotifyPageNavChanged()
    {
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(CanDeletePage));
        OnPropertyChanged(nameof(PageIndicatorText));
    }

    private Lesson CreateDefaultLesson() =>
        Lesson.CreateBlank(Loc["Whiteboard.UntitledLesson"], GetDefaultPageBackgroundHex());

    private string GetDefaultPageBackgroundHex() =>
        _themeManager.CurrentTheme == AppThemeMode.Dark ? "#0F1E36" : "#FFFFFF";
}
