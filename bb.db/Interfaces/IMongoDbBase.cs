namespace bb.db.Interfaces;

public interface IMongoDbBase<T>
{
    IReadOnlyList<T> GetAll();
    T? GetById(Guid id);
    void Create(T item);
    void Update(Guid id, T item);
    void Delete(Guid id);
}
