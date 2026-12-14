using MediatR;

using MentorDesk.Application.Abstractions.Repositories;
using MentorDesk.Application.DTOs.Students;
using MentorDesk.Domain.Enums;


namespace MentorDesk.Application.Features.Students.Access;

public sealed class CheckStudentAccessQueryHandler(IStudentRepository repository) : IRequestHandler<CheckStudentAccessQuery, StudentAccessResult>
{
    public async Task<StudentAccessResult> Handle(CheckStudentAccessQuery request, CancellationToken ct)
    {
        var student = await repository.GetByTelegramIdAsync(request.TelegramId, ct);

        if (student is { Status: StudentStatus.Active })
        {
            return new StudentAccessResult(
                StudentAccessStatus.Allowed,
                student.Id);
        }

        if (string.IsNullOrWhiteSpace(request.UserName))
        {
            return new StudentAccessResult(StudentAccessStatus.Denied, null);
        }

        var username = TelegramUsernameNormalizer.Normalize(request.UserName);

        student = await repository.GetByUsernameAsync(username, ct);

        if (student is null || student.Status != StudentStatus.Active)
        {
            return new StudentAccessResult(StudentAccessStatus.Denied, null);
        }

        if (student.TelegramId is not null)
        {
            return new StudentAccessResult(StudentAccessStatus.Denied, null);
        }

        return new StudentAccessResult(StudentAccessStatus.RequiresBinding, student.Id);

    }
}


