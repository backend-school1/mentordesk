using MentorDesk.Api.Bot.Commands;
using MentorDesk.Application.Abstractions.Repositories;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MentorDesk.Api.Bot;

public class DeckSelectionCallbackHandler : ICallbackQueryHandler
{
    private readonly IStudentRepository _studentRepository;
    private readonly IDeckRepository _deckRepository;
    private readonly ICardRepository _cardRepository;
    private readonly TimeProvider _timeProvider;

    public DeckSelectionCallbackHandler(IStudentRepository studentRepository, IDeckRepository deckRepository, ICardRepository cardRepository, TimeProvider timeProvider)
    {
        _studentRepository = studentRepository;
        _deckRepository = deckRepository;
        _cardRepository = cardRepository;
        _timeProvider = timeProvider;
    }

    public string CallbackPrefix => BotConstants.SelectDeckCallbackPrefix;

    public async Task HandleAsync(ITelegramBotClient botClient, CallbackQuery callbackQuery, CancellationToken cancellationToken)
    {
        var callbackData = callbackQuery.Data;

        if (string.IsNullOrEmpty(callbackData)
            || !callbackData.StartsWith(BotConstants.SelectDeckCallbackPrefix, StringComparison.Ordinal))
        {
            await botClient.AnswerCallbackQuery(callbackQuery.Id, text: "", cancellationToken: cancellationToken);
            return;
        }

        var deckIdString = callbackData[BotConstants.SelectDeckCallbackPrefix.Length..];

        if (!Guid.TryParse(deckIdString, out var deckId))
        {
            await botClient.AnswerCallbackQuery(callbackQuery.Id, text: "", cancellationToken: cancellationToken);
            return;
        }

        var deck = await _deckRepository.GetDeckAsync(deckId, cancellationToken);
        if (deck == null)
        {
            await botClient.AnswerCallbackQuery(callbackQuery.Id, text: "Колода не найдена", cancellationToken: cancellationToken);
            return;
        }

        var telegramUser = callbackQuery.From;
        var student = await _studentRepository.GetByTelegramIdAsync(telegramUser.Id, cancellationToken);

        if (student == null)
        {
            await botClient.AnswerCallbackQuery(callbackQuery.Id, text: "Пользователь не найден", cancellationToken: cancellationToken);
            return;
        }

        student.SelectedDeckId = deck.Id;
        await _studentRepository.SaveChangesAsync(cancellationToken);

        await botClient.AnswerCallbackQuery(callbackQuery.Id, text: $"Колода выбрана: {deck.Title}", cancellationToken: cancellationToken);

        if (callbackQuery.Message == null)
        {
            return;
        }

        var dueCards = await _cardRepository.GetDueCardsByDeckAsync(deck.Id, student.Id, _timeProvider.GetUtcNow(), cancellationToken);

        if (dueCards == null || dueCards.Count == 0)
        {
            await botClient.SendMessage(chatId: callbackQuery.Message.Chat.Id, text: "На сегодня всё, приходи завтра", cancellationToken: cancellationToken);
            return;
        }

        var firstCard = dueCards[0];

        var keyboard = new InlineKeyboardMarkup(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "Показать ответ",
                $"{BotConstants.ShowAnswerCallbackPrefix}{firstCard.Id:N}")
        });

        await botClient.SendMessage(chatId: callbackQuery.Message.Chat.Id, text: firstCard.Question, replyMarkup: keyboard, cancellationToken: cancellationToken);
    }
}
