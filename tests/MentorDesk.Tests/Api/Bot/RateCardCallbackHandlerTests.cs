using MentorDesk.Api.Bot;
using MentorDesk.Application.Abstractions.Repositories;
using MentorDesk.Domain.Entities;
using Moq;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using Xunit;

namespace MentorDesk.Tests.Api.Bot;

public class RateCardCallbackHandlerTests
{
    private readonly Mock<ICardRepository> _cardRepositoryMock = new();
    private readonly Mock<IStudentRepository> _studentRepositoryMock = new();
    private readonly Mock<ICardProgressRepository> _cardProgressRepositoryMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<ITelegramBotClient> _botClientMock = new();
    private readonly RateCardCallbackHandler _handler;

    private readonly DateTimeOffset _fixedNow = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    public RateCardCallbackHandlerTests()
    {
        _timeProviderMock.Setup(t => t.GetUtcNow()).Returns(_fixedNow);

        _handler = new RateCardCallbackHandler(
            _cardRepositoryMock.Object,
            _studentRepositoryMock.Object,
            _cardProgressRepositoryMock.Object,
            _timeProviderMock.Object);
    }

    [Fact]
    public async Task HandleAsync_NextCardExists_SendsNextQuestion()
    {
        // Arrange
        var deckId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        const long telegramUserId = 12345;

        var card1 = new Card
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            DeckId = deckId,
            Question = "Q1",
            CreatedAt = DateTime.UtcNow.AddMinutes(-5)
        };
        var card2 = new Card
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            DeckId = deckId,
            Question = "Q2",
            CreatedAt = DateTime.UtcNow
        };

        var student = new Student { Id = studentId, TelegramId = telegramUserId };

        _studentRepositoryMock
            .Setup(r => r.GetByTelegramIdAsync(telegramUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(student);

        _cardRepositoryMock
            .Setup(r => r.GetCardAsync(card1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card1);

        _cardProgressRepositoryMock
            .Setup(r => r.GetByStudentAndCardAsync(studentId, card1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardProgress?)null);

        _cardRepositoryMock
            .Setup(r => r.GetDueCardsByDeckAsync(
                deckId,
                studentId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Card> { card2 });

        var callbackQuery = new CallbackQuery
        {
            Id = "query_next",
            From = new User { Id = telegramUserId },
            Data = $"{BotConstants.RateCardCallbackPrefix}{card1.Id:N}:5",
            Message = new Message
            {
                Chat = new Chat { Id = 12345 }
            }
        };

        await _handler.HandleAsync(_botClientMock.Object, callbackQuery, CancellationToken.None);

        _botClientMock.Verify(
            b => b.SendRequest(
                It.Is<SendMessageRequest>(req =>
                    req.ChatId.Identifier == 12345 &&
                    req.Text == "Q2"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_LastCardRated_SendsDeckCompletedMessage()
    {
        var deckId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        const long telegramUserId = 12345;

        var card1 = new Card
        {
            Id = Guid.NewGuid(),
            DeckId = deckId,
            Question = "Q1",
            CreatedAt = DateTime.UtcNow
        };

        var student = new Student { Id = studentId, TelegramId = telegramUserId };

        _studentRepositoryMock
            .Setup(r => r.GetByTelegramIdAsync(telegramUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(student);

        _cardRepositoryMock
            .Setup(r => r.GetCardAsync(card1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card1);

        _cardProgressRepositoryMock
            .Setup(r => r.GetByStudentAndCardAsync(studentId, card1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardProgress?)null);

        _cardRepositoryMock
            .Setup(r => r.GetDueCardsByDeckAsync(
                deckId,
                studentId,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Card>());

        var callbackQuery = new CallbackQuery
        {
            Id = "query_last",
            From = new User { Id = telegramUserId },
            Data = $"{BotConstants.RateCardCallbackPrefix}{card1.Id:N}:4",
            Message = new Message
            {
                Chat = new Chat { Id = 12345 }
            }
        };

        await _handler.HandleAsync(_botClientMock.Object, callbackQuery, CancellationToken.None);

        _botClientMock.Verify(
            b => b.SendRequest(
                It.Is<SendMessageRequest>(req => req.Text == "На сегодня всё, приходи завтра"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenProgressDoesNotExist_CallsAddAsyncOnProgressRepository()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        const long telegramUserId = 555666;

        var student = new Student { Id = studentId, TelegramId = telegramUserId };
        var card = new Card { Id = cardId, DeckId = deckId, Question = "Q1" };

        _studentRepositoryMock
            .Setup(r => r.GetByTelegramIdAsync(telegramUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(student);

        _cardRepositoryMock
            .Setup(r => r.GetCardAsync(cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _cardRepositoryMock
            .Setup(r => r.GetCardsByDeckAsync(deckId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Card> { card });

        _cardProgressRepositoryMock
            .Setup(r => r.GetByStudentAndCardAsync(studentId, cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CardProgress?)null);

        var callbackQuery = new CallbackQuery
        {
            Id = "query_progress_add",
            From = new User { Id = telegramUserId },
            Data = $"{BotConstants.RateCardCallbackPrefix}{cardId:N}:5",
            Message = new Message { Chat = new Chat { Id = 12345 } }
        };

        await _handler.HandleAsync(_botClientMock.Object, callbackQuery, CancellationToken.None);

        _cardProgressRepositoryMock.Verify(
            r => r.AddAsync(
                It.Is<CardProgress>(p =>
                    p.StudentId == studentId &&
                    p.CardId == cardId &&
                    p.LastScore == 5),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _cardProgressRepositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<CardProgress>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenProgressExists_CallsUpdateAsyncOnProgressRepository()
    {
        var deckId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        const long telegramUserId = 555666;

        var student = new Student { Id = studentId, TelegramId = telegramUserId };
        var card = new Card { Id = cardId, DeckId = deckId, Question = "Q1" };
        var existingProgress = new CardProgress
        {
            StudentId = studentId,
            CardId = cardId,
            LastScore = 2,
            CurrentInterval = TimeSpan.FromMinutes(10)
        };

        _studentRepositoryMock
            .Setup(r => r.GetByTelegramIdAsync(telegramUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(student);

        _cardRepositoryMock
            .Setup(r => r.GetCardAsync(cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(card);

        _cardRepositoryMock
            .Setup(r => r.GetCardsByDeckAsync(deckId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Card> { card });

        _cardProgressRepositoryMock
            .Setup(r => r.GetByStudentAndCardAsync(studentId, cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingProgress);

        var callbackQuery = new CallbackQuery
        {
            Id = "query_progress_update",
            From = new User { Id = telegramUserId },
            Data = $"{BotConstants.RateCardCallbackPrefix}{cardId:N}:4",
            Message = new Message { Chat = new Chat { Id = 12345 } }
        };

        await _handler.HandleAsync(_botClientMock.Object, callbackQuery, CancellationToken.None);

        _cardProgressRepositoryMock.Verify(
            r => r.UpdateAsync(
                It.Is<CardProgress>(p =>
                    p.StudentId == studentId &&
                    p.CardId == cardId &&
                    p.LastScore == 4),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _cardProgressRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<CardProgress>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
