namespace QuestBooking.Context.Contracts;

public interface IWriter
{
    IQueryable<T> Track<T>() where T : class;
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    void Touch<T>(T entity) where T : class;
}
