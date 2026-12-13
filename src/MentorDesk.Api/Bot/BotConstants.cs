namespace MentorDesk.Api.Bot;

public static class BotConstants
{
    public const string SelectDeckCallbackPrefix = "select_deck:";
    public const string ShowAnswerCallbackPrefix = "card_ans:";
    public const string RateCardCallbackPrefix = "card_rate:";

    public const string AccessDeniedMessage = "Доступа нет, напиши ментору.";
    public const string RequiresBindingMessage = "Для начала работы отправь /start";
}
