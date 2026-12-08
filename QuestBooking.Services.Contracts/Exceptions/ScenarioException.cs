namespace QuestBooking.Services.Contracts.Exceptions;

public sealed class ScenarioException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
