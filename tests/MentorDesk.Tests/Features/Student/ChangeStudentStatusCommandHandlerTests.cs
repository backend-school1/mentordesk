using MentorDesk.Application.Abstractions.Repositories;
using MentorDesk.Application.Exceptions;
using MentorDesk.Application.Features.Students.ChangeStatus;
using MentorDesk.Domain.Enums;
using Moq;
using StudentEntity = MentorDesk.Domain.Entities.Student;

namespace MentorDesk.Tests.Features.Student;

public sealed class ChangeStudentStatusCommandHandlerTests
{
    private const long TelegramId = 555;

    private readonly Mock<IStudentRepository> _repository = new();

    private readonly StudentEntity _archivedStudent = new()
    {
        TelegramId = TelegramId,
        TelegramUserName = "oldnick",
        Status = StudentStatus.Archived
    };

    public ChangeStudentStatusCommandHandlerTests()
    {
        _repository
            .Setup(r => r.GetByIdAsync(_archivedStudent.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_archivedStudent);
    }

    [Fact]
    public async Task Activate_TelegramIdUsedByAnotherActiveStudent_ThrowsConflict()
    {
        _repository
            .Setup(r => r.GetByTelegramIdAsync(TelegramId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StudentEntity
            {
                TelegramId = TelegramId,
                TelegramUserName = "newnick",
                Status = StudentStatus.Active
            });

        var handler = new ChangeStudentStatusCommandHandler(_repository.Object);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new ChangeStudentStatusCommand(_archivedStudent.Id, StudentStatus.Active),
            CancellationToken.None));

        Assert.Equal(StudentStatus.Archived, _archivedStudent.Status);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Activate_TelegramIdIsFree_ActivatesStudent()
    {
        var handler = new ChangeStudentStatusCommandHandler(_repository.Object);

        var result = await handler.Handle(
            new ChangeStudentStatusCommand(_archivedStudent.Id, StudentStatus.Active),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(StudentStatus.Active, _archivedStudent.Status);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
