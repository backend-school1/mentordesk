using System.Text.Json.Serialization;

namespace MentorDesk.Application.DTOs.Students;

public sealed record StudentResponse(
    Guid Id,
    string? TelegramUserName,
    long? TelegramId,
    string Status,
    DateTime CreatedAt);
