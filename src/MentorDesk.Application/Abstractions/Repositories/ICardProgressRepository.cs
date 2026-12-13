using MentorDesk.Domain.Entities;

namespace MentorDesk.Application.Abstractions.Repositories;

public interface ICardProgressRepository
{
    Task<CardProgress?> GetByStudentAndCardAsync(Guid studentId, Guid cardId, CancellationToken cancellationToken = default);
    Task AddAsync(CardProgress progress, CancellationToken cancellationToken = default);
    Task UpdateAsync(CardProgress progress, CancellationToken cancellationToken = default);
}
