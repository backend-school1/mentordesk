using MentorDesk.Application.Abstractions.Repositories;
using MentorDesk.Domain.Entities;
using MentorDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MentorDesk.Infrastructure.Persistence.Repositories;

public class CardProgressRepository : ICardProgressRepository
{
    private readonly AppDbContext _context;

    public CardProgressRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CardProgress?> GetByStudentAndCardAsync(Guid studentId, Guid cardId, CancellationToken cancellationToken = default)
    {
        return await _context.CardProgresses
            .FirstOrDefaultAsync(p => p.StudentId == studentId && p.CardId == cardId, cancellationToken);
    }

    public async Task AddAsync(CardProgress progress, CancellationToken cancellationToken = default)
    {
        await _context.CardProgresses.AddAsync(progress, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CardProgress progress, CancellationToken cancellationToken = default)
    {
        _context.CardProgresses.Update(progress);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
