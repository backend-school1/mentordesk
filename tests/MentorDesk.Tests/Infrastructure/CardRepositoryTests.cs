using FluentAssertions;
using MentorDesk.Domain.Entities;
using MentorDesk.Infrastructure.Persistence;
using MentorDesk.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MentorDesk.Tests.Infrastructure;

public class CardRepositoryTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly CardRepository _repository;

    public CardRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        _repository = new CardRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [Fact]
    public async Task GetDueCardsByDeckAsync_MixedCards_ReturnsDueInCorrectOrderWithoutFuture()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var cancellationToken = CancellationToken.None;

        var student = new Student
        {
            Id = Guid.NewGuid(),
            TelegramId = 111L
        };

        var deck = new Deck
        {
            Id = Guid.NewGuid(),
            Title = "Тестовая колода"
        };

        var mostOverdueCard = new Card
        {
            Id = Guid.NewGuid(),
            DeckId = deck.Id,
            Question = "Q1",
            Answer = "A1",
            CreatedAt = now.AddDays(-10)
        };

        var overdueCard = new Card
        {
            Id = Guid.NewGuid(),
            DeckId = deck.Id,
            Question = "Q2",
            Answer = "A2",
            CreatedAt = now.AddDays(-9)
        };

        var newCard = new Card
        {
            Id = Guid.NewGuid(),
            DeckId = deck.Id,
            Question = "Q3",
            Answer = "A3",
            CreatedAt = now.AddDays(-8)
        };

        var futureCard = new Card
        {
            Id = Guid.NewGuid(),
            DeckId = deck.Id,
            Question = "Q4",
            Answer = "A4",
            CreatedAt = now.AddDays(-7)
        };

        _context.Students.Add(student);
        _context.Decks.Add(deck);
        _context.Cards.AddRange(mostOverdueCard, overdueCard, newCard, futureCard);

        _context.CardProgresses.AddRange(
            new CardProgress
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                CardId = mostOverdueCard.Id,
                LastScore = 3,
                CurrentInterval = TimeSpan.FromDays(1),
                NextReviewAt = now.AddDays(-5)
            },
            new CardProgress
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                CardId = overdueCard.Id,
                LastScore = 4,
                CurrentInterval = TimeSpan.FromDays(2),
                NextReviewAt = now.AddDays(-1)
            },
            new CardProgress
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                CardId = futureCard.Id,
                LastScore = 5,
                CurrentInterval = TimeSpan.FromDays(3),
                NextReviewAt = now.AddDays(1)
            }
        );

        await _context.SaveChangesAsync(cancellationToken);

        var result = await _repository.GetDueCardsByDeckAsync(
            deck.Id,
            student.Id,
            now,
            cancellationToken);

        result.Select(c => c.Id).Should().ContainInOrder(
            mostOverdueCard.Id,
            overdueCard.Id,
            newCard.Id);

        result.Should().HaveCount(3);
        result.Should().NotContain(c => c.Id == futureCard.Id);
    }

    [Fact]
    public async Task CountDueCardsAsync_CountsOnlyOverdue()
    {
        var studentId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        _context.CardProgresses.AddRange(
            new CardProgress { Id = Guid.NewGuid(), StudentId = studentId, CardId = Guid.NewGuid(), NextReviewAt = now.AddDays(-1) },
            new CardProgress { Id = Guid.NewGuid(), StudentId = studentId, CardId = Guid.NewGuid(), NextReviewAt = now },
            new CardProgress { Id = Guid.NewGuid(), StudentId = studentId, CardId = Guid.NewGuid(), NextReviewAt = now.AddDays(1) },
            new CardProgress { Id = Guid.NewGuid(), StudentId = Guid.NewGuid(), CardId = Guid.NewGuid(), NextReviewAt = now.AddDays(-1) }
        );
        await _context.SaveChangesAsync();

        var count = await _repository.CountDueCardsAsync(studentId, now, CancellationToken.None);

        Assert.Equal(2, count);
    }
}
