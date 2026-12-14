using MediatR;
using MentorDesk.Api.Bot;
using MentorDesk.Api.Bot.Commands;
using MentorDesk.Application.DTOs.Students;
using MentorDesk.Application.Features.Students.Access;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;

namespace MentorDesk.Tests.Api.Bot;

public sealed class UpdateHandlerTests
{
    [Theory]
    [InlineData(BotConstants.SelectDeckCallbackPrefix)]
    [InlineData(BotConstants.ShowAnswerCallbackPrefix)]
    [InlineData(BotConstants.RateCardCallbackPrefix)]
    public async Task HandleAsync_ArchivedStudent_ShouldDenyCallback(
        string callbackPrefix)
    {
        // Arrange
        const long telegramId = 12345;
        const string username = "test_user";

        var sender = new Mock<ISender>();
        var bot = new Mock<ITelegramBotClient>();
        var callbackHandler = new Mock<ICallbackQueryHandler>();

        sender
            .Setup(s => s.Send(
                new CheckStudentAccessQuery(telegramId, username),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StudentAccessResult(
                StudentAccessStatus.Denied,
                null));

        callbackHandler
            .SetupGet(h => h.CallbackPrefix)
            .Returns(callbackPrefix);

        var update = new Update
        {
            CallbackQuery = new CallbackQuery
            {
                Id = "callback-123",
                From = new User
                {
                    Id = telegramId,
                    Username = username
                },
                Data = $"{callbackPrefix}{Guid.NewGuid():N}",
                Message = new Message
                {
                    Chat = new Chat { Id = telegramId }
                }
            }
        };

        var handler = new UpdateHandler(
            NullLogger<UpdateHandler>.Instance,
            Array.Empty<IBotCommand>(),
            new[] { callbackHandler.Object },
            sender.Object);

        // Act
        await handler.HandleAsync(
            bot.Object,
            update,
            CancellationToken.None);

        // Assert
        sender.Verify(
            s => s.Send(
                new CheckStudentAccessQuery(telegramId, username),
                It.IsAny<CancellationToken>()),
            Times.Once);

        callbackHandler.Verify(
            h => h.HandleAsync(
                It.IsAny<ITelegramBotClient>(),
                It.IsAny<CallbackQuery>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        bot.Verify(
            b => b.SendRequest(
                It.Is<AnswerCallbackQueryRequest>(
                    r => r.CallbackQueryId == "callback-123"),
                It.IsAny<CancellationToken>()),
            Times.Once);

        bot.Verify(
            b => b.SendRequest(
                It.Is<SendMessageRequest>(
                    r => r.ChatId.Identifier == telegramId &&
                         r.Text == BotConstants.AccessDeniedMessage),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
