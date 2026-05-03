#nullable enable

using System.Diagnostics;
using System.Windows.Threading;
using FocusForge.App.Data;
using FocusForge.App.Models;
using FocusForge.App.Webhooks;

namespace FocusForge.App.Services;

public sealed class PlannerReminderService : IDisposable
{
    private readonly TimeBlockRepository _timeBlockRepository;
    private readonly NotificationService _notificationService;
    private readonly Func<WebhookService?> _webhookFactory;
    private readonly DispatcherTimer _timer;
    private readonly HashSet<string> _fired = new();
    private DateOnly _lastPruneDate;

    public PlannerReminderService(
        TimeBlockRepository timeBlockRepository,
        NotificationService notificationService,
        Func<WebhookService?> webhookFactory)
    {
        _timeBlockRepository = timeBlockRepository;
        _notificationService = notificationService;
        _webhookFactory = webhookFactory;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += (_, _) => CheckReminders();
        _lastPruneDate = DateOnly.FromDateTime(DateTime.Now);
    }

    public void Start()
    {
        CheckReminders();
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    public void Dispose()
    {
        _timer.Stop();
    }

    private void CheckReminders()
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        // Prune old entries once per day to avoid unbounded growth
        if (today > _lastPruneDate)
        {
            _fired.Clear();
            _lastPruneDate = today;
        }

        List<TimeBlock> blocks;
        try
        {
            blocks = _timeBlockRepository.GetBlocksForDate(today);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"PlannerReminderService: Failed to load blocks: {ex.Message}");
            return;
        }

        foreach (var block in blocks)
        {
            var start = today.ToDateTime(TimeOnly.FromTimeSpan(block.StartTime));
            if (block.NotifyMinutesBefore is > 0)
            {
                var reminderAt = start.AddMinutes(-block.NotifyMinutesBefore.Value);
                if (now >= reminderAt && now < reminderAt.AddSeconds(45))
                {
                    FireAsync(block, "planner.block_starting_soon", $"{block.Title} starts at {block.StartTime:hh\\:mm}.");
                }
            }

            if (block.NotifyAtStart && now >= start && now < start.AddSeconds(45))
            {
                FireAsync(block, "planner.block_started", $"{block.Title} starts now.");
            }
        }
    }

    /// <summary>
    /// Fires notification and optional webhook. Uses async void safely by catching all exceptions.
    /// </summary>
    private async void FireAsync(TimeBlock block, string eventName, string message)
    {
        var key = $"{block.Id}:{eventName}:{block.Date}";
        if (!_fired.Add(key))
            return;

        try
        {
            _notificationService.ShowNotification("FocusForge Planner", message);

            if (!block.WebhookEnabled)
                return;

            var webhook = _webhookFactory();
            if (webhook is null)
                return;

            await webhook.SendAsync(new WebhookEvent
            {
                Event = eventName,
                TimestampUtc = DateTime.UtcNow,
                TimerName = block.Title,
                Message = message,
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"PlannerReminderService.Fire failed: {ex.Message}");
        }
    }
}
