using MentorDesk.Domain.Enums;
using MentorDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace MentorDesk.Api.Bot;

public sealed class ReminderOptions
{
    public TimeOnly Time { get; set; } = new(10, 0);
    public string TimeZone { get; set; } = "Europe/Moscow";
}

public sealed class DailyReminderService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptions<ReminderOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DailyReminderService> _logger;

    private DateOnly? _lastSentDate;

    public DailyReminderService(
        IServiceProvider serviceProvider,
        IOptions<ReminderOptions> options,
        TimeProvider timeProvider,
        ILogger<DailyReminderService> logger)
    {
        _serviceProvider = serviceProvider;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(_options.Value.TimeZone);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), tz);
            var today = DateOnly.FromDateTime(now.DateTime);

            var target = new DateTimeOffset(today.Year, today.Month, today.Day,
                _options.Value.Time.Hour, _options.Value.Time.Minute, 0, tz.GetUtcOffset(now));

            if (now < target)
            {
                var delay = target - now;
                try { await Task.Delay(delay, stoppingToken); }
                catch (OperationCanceledException) { break; }
                continue;
            }

            if (_lastSentDate == today)
            {
                var tomorrow = target.AddDays(1);
                try { await Task.Delay(tomorrow - _timeProvider.GetUtcNow(), stoppingToken); }
                catch (OperationCanceledException) { break; }
                continue;
            }

            try
            {
                await SendRemindersAsync(now, stoppingToken);
                _lastSentDate = today;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки напоминаний");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private async Task SendRemindersAsync(DateTimeOffset now, CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bot = scope.ServiceProvider.GetRequiredService<ITelegramBotClient>();

        var students = await db.Students
            .AsNoTracking()
            .Where(s => s.Status == StudentStatus.Active && s.TelegramId != null)
            .ToListAsync(ct);

        foreach (var student in students)
        {
            var n = await db.CardProgresses
                .AsNoTracking()
                .CountAsync(p => p.StudentId == student.Id && p.NextReviewAt <= now, ct);

            if (n == 0) continue;

            try
            {
                await bot.SendMessage(
                    student.TelegramId!.Value,
                    $"К повтору {n} {Plural(n, "карточка", "карточки", "карточек")}",
                    cancellationToken: ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось отправить напоминание ученику {StudentId}", student.Id);
            }
        }
    }

    private static string Plural(int n, string one, string few, string many)
    {
        var mod10 = n % 10;
        var mod100 = n % 100;
        if (mod10 == 1 && mod100 != 11) return one;
        if (mod10 is >= 2 and <= 4 && (mod100 < 12 || mod100 > 14)) return few;
        return many;
    }
}
