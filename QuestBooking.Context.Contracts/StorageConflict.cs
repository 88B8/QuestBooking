namespace QuestBooking.Context.Contracts;

public enum StorageConflict
{
    Unique,
    ForeignKey,
    Concurrency,
    Serialization,
    Unavailable
}
