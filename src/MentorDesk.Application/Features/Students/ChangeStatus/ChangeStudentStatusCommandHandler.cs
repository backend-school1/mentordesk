using MediatR;
using MentorDesk.Application.Abstractions.Repositories;
using MentorDesk.Application.Common;
using MentorDesk.Application.Exceptions;
using MentorDesk.Domain.Entities;
using MentorDesk.Domain.Enums;

namespace MentorDesk.Application.Features.Students.ChangeStatus;

public sealed class ChangeStudentStatusCommandHandler(IStudentRepository repository)
    : IRequestHandler<ChangeStudentStatusCommand, Result<Student>>
{
    public async Task<Result<Student>> Handle(ChangeStudentStatusCommand request,
        CancellationToken cancellationToken)
    {

        var student = await repository.GetByIdAsync(
            request.StudentId,
            cancellationToken);

        if (student is null)
        {
            return Result<Student>.Failure(
                "Student not found");
        }

        if (student.Status != request.Status)
        {
            // Один Telegram-аккаунт может быть привязан только к одному активному ученику.
            if (request.Status == StudentStatus.Active
                && student.TelegramId is { } telegramId
                && await repository.GetByTelegramIdAsync(telegramId, cancellationToken) is { } activeStudent)
            {
                throw new ConflictException(
                    $"Telegram account is already linked to active student '{activeStudent.TelegramUserName}'");
            }

            student.Status = request.Status;

            await repository.SaveChangesAsync(
                cancellationToken);
        }

        return Result<Student>.Success(student);
    }
}
