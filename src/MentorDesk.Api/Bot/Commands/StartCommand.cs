using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MentorDesk.Domain.Enums;
using MentorDesk.Application.Features.Students;
using MentorDesk.Application.Abstractions.Repositories;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace MentorDesk.Api.Bot.Commands;

public class StartCommand : IBotCommand
{
    public string Command => "/start";
    private readonly IStudentRepository _studentRepository;

    public StartCommand(IStudentRepository studentRepository)
    {
        _studentRepository = studentRepository;
    }

    public async Task ExecuteAsync(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
    {
        var telegramUser = message.From;

        if (telegramUser == null)
        {
            await botClient.SendMessage(chatId: message.Chat.Id, text: BotConstants.AccessDeniedMessage, cancellationToken: cancellationToken);
            return;
        }

        var student = await _studentRepository.GetByTelegramIdAsync(
            telegramUser.Id,
            cancellationToken);

        if (student is null && !string.IsNullOrWhiteSpace(telegramUser.Username))
        {
            var username = TelegramUsernameNormalizer.Normalize(
                telegramUser.Username);

            student = await _studentRepository.GetByUsernameAsync(
                username,
                cancellationToken);
        }

        if (student is null
            || student.Status != StudentStatus.Active
            || (student.TelegramId is not null
                && student.TelegramId != telegramUser.Id))
        {
            await botClient.SendMessage(
                chatId: message.Chat.Id,
                text: BotConstants.AccessDeniedMessage,
                cancellationToken: cancellationToken);

            return;
        }

        if (student.TelegramId is null)
        {
            student.TelegramId = telegramUser.Id;

            await _studentRepository.SaveChangesAsync(cancellationToken);
        }
        

        var displayName = !string.IsNullOrWhiteSpace(student?.TelegramUserName) ? student.TelegramUserName.TrimStart('@') : (telegramUser.Username ?? telegramUser.FirstName);

        await botClient.SendMessage(chatId: message.Chat.Id, text: $"Привет, {displayName}!", cancellationToken: cancellationToken);
    }
}
