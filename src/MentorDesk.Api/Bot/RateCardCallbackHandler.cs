using MentorDesk.Api.Bot.Commands;
using MentorDesk.Application.Abstractions.Repositories;
using MentorDesk.Domain.Entities;
using MentorDesk.Domain.Srs;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MentorDesk.Api.Bot;

public class RateCardCallbackHandler : ICallbackQueryHandler
{
    private readonly ICardRepository _cardRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ICardProgressRepository _cardProgressRepository;
    private readonly TimeProvider _timeProvider;

    public string CallbackPrefix => BotConstants.RateCardCallbackPrefix;

    public RateCardCallbackHandler(ICardRepository cardRepository, IStudentRepository studentRepository, ICardProgressRepository cardProgressRepository, TimeProvider timeProvider)
    {
        _cardRepository = cardRepository;
        _studentRepository = studentRepository;
        _cardProgressRepository = cardProgressRepository;
        _timeProvider = timeProvider;
    }

    public async Task HandleAsync(ITelegramBotClient botClient, CallbackQuery callbackQuery, CancellationToken cancellationToken)
    {
        await botClient.AnswerCallbackQuery(callbackQuery.Id, cancellationToken: cancellationToken);

        if (string.IsNullOrEmpty(callbackQuery.Data) || !callbackQuery.Data.StartsWith(BotConstants.RateCardCallbackPrefix, StringComparison.Ordinal))
        {
            return;
        }

        if (callbackQuery.Message != null)
        {
            await botClient.EditMessageReplyMarkup(
                chatId: callbackQuery.Message.Chat.Id,
                messageId: callbackQuery.Message.MessageId,
                replyMarkup: null,
                cancellationToken: cancellationToken);
        }

        var data = callbackQuery.Data[BotConstants.RateCardCallbackPrefix.Length..];
        var parts = data.Split(':');

        if (parts.Length < 2 || !Guid.TryParse(parts[0], out var cardId) || !int.TryParse(parts[1], out var score))
        {
            return;
        }

        var currentCard = await _cardRepository.GetCardAsync(cardId, cancellationToken);
        if (currentCard == null)
        {
            await botClient.SendMessage(
                chatId: callbackQuery.Message!.Chat.Id,
                text: "Карточка пройдена",
                cancellationToken: cancellationToken);
            return;
        }

        var student = await _studentRepository.GetByTelegramIdAsync(callbackQuery.From.Id, cancellationToken);
        if (student != null)
        {
            var progress = await _cardProgressRepository.GetByStudentAndCardAsync(student.Id, cardId, cancellationToken);
            var previousInterval = progress?.CurrentInterval;

            var newInterval = SrsCalculator.CalculateInterval(score, previousInterval);
            var nextReviewAt = SrsCalculator.NextReviewAt(score, previousInterval, _timeProvider);

            if (progress == null)
            {
                progress = new CardProgress
                {
                    StudentId = student.Id,
                    CardId = cardId,
                    LastScore = score,
                    CurrentInterval = newInterval,
                    NextReviewAt = nextReviewAt,
                    UpdatedAt = _timeProvider.GetUtcNow()
                };

                await _cardProgressRepository.AddAsync(progress, cancellationToken);
            }
            else
            {
                progress.LastScore = score;
                progress.CurrentInterval = newInterval;
                progress.NextReviewAt = nextReviewAt;
                progress.UpdatedAt = _timeProvider.GetUtcNow();

                await _cardProgressRepository.UpdateAsync(progress, cancellationToken);
            }
        }

        var cards = await _cardRepository.GetCardsByDeckAsync(currentCard.DeckId, cancellationToken);
        if (cards == null || cards.Count == 0)
        {
            await botClient.SendMessage(
                chatId: callbackQuery.Message!.Chat.Id,
                text: "Колода пройдена",
                cancellationToken: cancellationToken);
            return;
        }

        var orderedCards = cards.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).ToList();
        var currentIndex = orderedCards.FindIndex(c => c.Id == cardId);
        var nextIndex = currentIndex + 1;

        if (currentIndex == -1 || nextIndex >= orderedCards.Count)
        {
            await botClient.SendMessage(
                chatId: callbackQuery.Message!.Chat.Id,
                text: "Колода пройдена",
                cancellationToken: cancellationToken);
            return;
        }

        var nextCard = orderedCards[nextIndex];

        var keyboard = new InlineKeyboardMarkup(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "Показать ответ",
                $"{BotConstants.ShowAnswerCallbackPrefix}{nextCard.Id:N}")
        });

        await botClient.SendMessage(
            chatId: callbackQuery.Message!.Chat.Id,
            text: nextCard.Question,
            replyMarkup: keyboard,
            cancellationToken: cancellationToken);
    }
}
