using MediatR;
using MentorDesk.Api.Bot.Commands;
using MentorDesk.Application.DTOs.Students;
using MentorDesk.Application.Features.Students.Access;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace MentorDesk.Api.Bot;

/// <summary>
/// Обработчик одного апдейта.
/// команды (/start, /decks и т.д.) добавляются задачами из бэклога.
/// </summary>
public class UpdateHandler(
    ILogger<UpdateHandler> logger,
    IEnumerable<IBotCommand> commands,
    IEnumerable<ICallbackQueryHandler> callbackQueryHandlers,
    ISender sender)
{
    public async Task HandleAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
    {
        if (update.CallbackQuery is { } callbackQuery)
        {
            var callbackUser = callbackQuery.From;

            var callbackAccessResult = await sender.Send(
                new CheckStudentAccessQuery(
                    callbackUser.Id,
                    callbackUser.Username ?? string.Empty),
                cancellationToken: ct);

            if (callbackAccessResult.Status != StudentAccessStatus.Allowed)
            {
                await bot.AnswerCallbackQuery(
                    callbackQuery.Id,
                    cancellationToken: ct);

                await bot.SendMessage
                (
                    callbackQuery.Message?.Chat.Id ?? callbackUser.Id,
                    BotConstants.AccessDeniedMessage,
                    cancellationToken: ct);

                return;
            }

            var callbackHandler = callbackQueryHandlers.FirstOrDefault(h =>
                callbackQuery.Data?.StartsWith(
                    h.CallbackPrefix,
                    StringComparison.Ordinal) == true);

            if (callbackHandler is not null)
            {
                await callbackHandler.HandleAsync(bot, callbackQuery, ct);
            }

            return;
        }

        if (update.Message is not { Text: { } text } message)
        {
            return;
        }

        logger.LogInformation("Сообщение от {ChatId}: {Text}", message.Chat.Id, text);

        var rawCommand = text.Split(' ')[0];
        var commandName = rawCommand.Split('@')[0].ToLower();

        var telegramUser = message.From;

        if (telegramUser is null)
        {
            await bot.SendMessage(
                message.Chat.Id,
                BotConstants.AccessDeniedMessage,
                cancellationToken: ct);

            return;
        }

        var accessResult = await sender.Send(
            new CheckStudentAccessQuery(
                telegramUser.Id,
                telegramUser.Username ?? string.Empty),
            cancellationToken: ct);

        if (accessResult.Status == StudentAccessStatus.Denied)
        {
            await bot.SendMessage(
                message.Chat.Id,
                BotConstants.AccessDeniedMessage,
                cancellationToken: ct);

            return;
        }

        if (accessResult.Status == StudentAccessStatus.RequiresBinding
            && !string.Equals(commandName, "/start", StringComparison.OrdinalIgnoreCase))
        {
            await bot.SendMessage(
                message.Chat.Id,
                BotConstants.RequiresBindingMessage,
                cancellationToken: ct);

            return;
        }

        var command = commands.FirstOrDefault(c => string.Equals(
            c.Command,
            commandName,
            StringComparison.OrdinalIgnoreCase));

        if (command != null)
        {
            await command.ExecuteAsync(bot, message, ct);
            return;
        }

        await bot.SendMessage(
            chatId: message.Chat.Id,
            text: "Неизвестная команда.",
            cancellationToken: ct);
    }
}
