#nullable enable

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusForge.App.Data;
using FocusForge.App.Models;

namespace FocusForge.App.ViewModels;

/// <summary>
/// ViewModel for the daily planner page. Manages time blocks for a
/// selected date with overlap detection.
/// </summary>
public partial class PlannerViewModel : ObservableObject
{
    private readonly TimeBlockRepository _timeBlockRepo;

    public PlannerViewModel(TimeBlockRepository timeBlockRepo)
    {
        _timeBlockRepo = timeBlockRepo ?? throw new ArgumentNullException(nameof(timeBlockRepo));

        SelectedDate = DateOnly.FromDateTime(DateTime.Now);
        LoadBlocks();
    }

    // ── Observable properties ───────────────────────────────────────────

    public ObservableCollection<TimeBlock> TodayBlocks { get; } = new();

    [ObservableProperty]
    private DateOnly selectedDate;

    [ObservableProperty]
    private TimeBlock? selectedBlock;

    // Editing fields
    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private TimeSpan startTime;

    [ObservableProperty]
    private TimeSpan endTime = TimeSpan.FromHours(1);

    [ObservableProperty]
    private TimeBlockCategory category;

    [ObservableProperty]
    private string? notes;

    [ObservableProperty]
    private int? notifyMinutesBefore;

    [ObservableProperty]
    private bool notifyAtStart;

    [ObservableProperty]
    private bool webhookEnabled;

    [ObservableProperty]
    private string? overlapWarning;

    // ── Property-change hooks ───────────────────────────────────────────

    partial void OnSelectedDateChanged(DateOnly value)
    {
        LoadBlocks();
    }

    partial void OnStartTimeChanged(TimeSpan value) => CheckOverlaps();
    partial void OnEndTimeChanged(TimeSpan value) => CheckOverlaps();

    partial void OnSelectedBlockChanged(TimeBlock? value)
    {
        if (value is null) return;
        SelectBlockCommand.Execute(value);
    }

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand]
    private void AddBlock()
    {
        if (string.IsNullOrWhiteSpace(Title)) return;
        if (EndTime <= StartTime) return;

        var block = new TimeBlock
        {
            Title = Title.Trim(),
            StartTime = StartTime,
            EndTime = EndTime,
            Category = Category,
            Notes = Notes,
            NotifyMinutesBefore = NotifyMinutesBefore,
            NotifyAtStart = NotifyAtStart,
            WebhookEnabled = WebhookEnabled,
            Date = SelectedDate,
            CreatedAt = DateTime.UtcNow,
        };

        var overlaps = _timeBlockRepo.CheckOverlaps(block);
        if (overlaps.Count > 0)
        {
            OverlapWarning = $"Overlaps with: {string.Join(", ", overlaps.Select(o => o.Title))}";
            // Still allow adding -- the warning is informational
        }

        _timeBlockRepo.AddBlock(block);
        ClearEditingFields();
        LoadBlocks();
    }

    [RelayCommand]
    private void UpdateBlock()
    {
        if (SelectedBlock is null) return;
        if (string.IsNullOrWhiteSpace(Title)) return;
        if (EndTime <= StartTime) return;

        SelectedBlock.Title = Title.Trim();
        SelectedBlock.StartTime = StartTime;
        SelectedBlock.EndTime = EndTime;
        SelectedBlock.Category = Category;
        SelectedBlock.Notes = Notes;
        SelectedBlock.NotifyMinutesBefore = NotifyMinutesBefore;
        SelectedBlock.NotifyAtStart = NotifyAtStart;
        SelectedBlock.WebhookEnabled = WebhookEnabled;

        var overlaps = _timeBlockRepo.CheckOverlaps(SelectedBlock);
        if (overlaps.Count > 0)
        {
            OverlapWarning = $"Overlaps with: {string.Join(", ", overlaps.Select(o => o.Title))}";
        }
        else
        {
            OverlapWarning = null;
        }

        _timeBlockRepo.UpdateBlock(SelectedBlock);
        LoadBlocks();
    }

    [RelayCommand]
    private void DeleteBlock()
    {
        if (SelectedBlock is null) return;

        _timeBlockRepo.DeleteBlock(SelectedBlock.Id);
        SelectedBlock = null;
        ClearEditingFields();
        LoadBlocks();
    }

    [RelayCommand]
    private void SelectBlock(TimeBlock? block)
    {
        if (block is null) return;

        Title = block.Title;
        StartTime = block.StartTime;
        EndTime = block.EndTime;
        Category = block.Category;
        Notes = block.Notes;
        NotifyMinutesBefore = block.NotifyMinutesBefore;
        NotifyAtStart = block.NotifyAtStart;
        WebhookEnabled = block.WebhookEnabled;
        OverlapWarning = null;
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void LoadBlocks()
    {
        TodayBlocks.Clear();
        foreach (var block in _timeBlockRepo.GetBlocksForDate(SelectedDate))
            TodayBlocks.Add(block);
    }

    private void CheckOverlaps()
    {
        if (EndTime <= StartTime)
        {
            OverlapWarning = null;
            return;
        }

        var candidate = new TimeBlock
        {
            Id = SelectedBlock?.Id ?? 0,
            StartTime = StartTime,
            EndTime = EndTime,
            Date = SelectedDate,
        };

        var overlaps = _timeBlockRepo.CheckOverlaps(candidate);
        OverlapWarning = overlaps.Count > 0
            ? $"Overlaps with: {string.Join(", ", overlaps.Select(o => o.Title))}"
            : null;
    }

    private void ClearEditingFields()
    {
        Title = string.Empty;
        StartTime = TimeSpan.Zero;
        EndTime = TimeSpan.FromHours(1);
        Category = TimeBlockCategory.Study;
        Notes = null;
        NotifyMinutesBefore = null;
        NotifyAtStart = false;
        WebhookEnabled = false;
        OverlapWarning = null;
    }
}
