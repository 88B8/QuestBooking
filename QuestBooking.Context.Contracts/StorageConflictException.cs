namespace QuestBooking.Context.Contracts;

public sealed class StorageConflictException(StorageConflict kind, string? constraint = null) : Exception
{
    public StorageConflict Kind { get; } = kind;
    public string? Constraint { get; } = constraint;
}
