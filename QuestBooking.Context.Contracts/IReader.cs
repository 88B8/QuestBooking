namespace QuestBooking.Context.Contracts;

public interface IReader
{
    IQueryable<T> Read<T>() where T : class;
}
