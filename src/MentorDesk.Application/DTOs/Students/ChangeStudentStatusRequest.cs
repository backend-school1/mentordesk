using MentorDesk.Domain.Enums;

namespace MentorDesk.Application.DTOs.Students;

public sealed record ChangeStudentStatusRequest(StudentStatus Status);
