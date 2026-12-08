namespace QuestBooking.Entities.Contracts;

public readonly record struct AuditActor(string? Value)
{
    public static AuditActor Client(Guid id) => new($"client:{id:D}");
    public static AuditActor Admin(Guid id) => new($"admin:{id:D}");
    public static AuditActor System(string component) => new($"system:{component}");
}
