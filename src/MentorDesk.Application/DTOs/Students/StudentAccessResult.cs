namespace MentorDesk.Application.DTOs.Students;

public enum StudentAccessStatus
{
    Allowed,
    RequiresBinding,
    Denied
}

public sealed record StudentAccessResult(StudentAccessStatus Status, Guid? StudentId);

