using bb.db.Interfaces;
using bb.domain;
using MongoDB.Driver;

namespace bb.db;

public class ScheduleTriggerTable : IMongoDbBase<ScheduleTrigger>
{
    private readonly IMongoCollection<ScheduleTrigger> _triggers;

    public ScheduleTriggerTable(MongoService mongoService)
    {
        _triggers = mongoService.GetCollection<ScheduleTrigger>("scheduletriggertable");
    }

    internal ScheduleTriggerTable(IMongoCollection<ScheduleTrigger> triggers)
    {
        _triggers = triggers;
    }

    public void Create(ScheduleTrigger item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Id == Guid.Empty)
        {
            item.Id = Guid.NewGuid();
        }

        if (item.CreatedAt == default)
        {
            item.CreatedAt = DateTime.UtcNow;
        }

        _triggers.InsertOne(item);
    }

    public void Delete(Guid id)
    {
        _triggers.DeleteOne(trigger => trigger.Id == id);
    }

    public IReadOnlyList<ScheduleTrigger> GetAll()
    {
        return _triggers.Find(Builders<ScheduleTrigger>.Filter.Empty).ToList();
    }

    public ScheduleTrigger? GetById(Guid id)
    {
        return _triggers.Find(trigger => trigger.Id == id).FirstOrDefault();
    }

    /// <summary>
    /// Enabled triggers whose <see cref="ScheduleTrigger.NextRunAt"/> is at or before <paramref name="utcNow"/>.
    /// </summary>
    public IReadOnlyList<ScheduleTrigger> GetDue(DateTime utcNow)
    {
        return _triggers
            .Find(trigger =>
                trigger.IsEnabled &&
                trigger.NextRunAt != null &&
                trigger.NextRunAt <= utcNow)
            .ToList();
    }

    public void Update(Guid id, ScheduleTrigger item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Id = id;
        _triggers.ReplaceOne(trigger => trigger.Id == id, item);
    }
}
