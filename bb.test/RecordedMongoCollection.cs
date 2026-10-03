using MongoDB.Driver;
using Moq;

namespace bb.test;

// Find, ToList, and FirstOrDefault are extension methods. Find builds a real
// FindFluent that calls IMongoCollection.FindSync, and that cursor's MoveNext
// supplies both ToList and FirstOrDefault.
internal sealed class RecordedMongoCollection<T>
{
    private readonly Mock<IMongoCollection<T>> _collection = new();

    public RecordedMongoCollection(IReadOnlyList<T> documents)
    {
        var cursor = new Mock<IAsyncCursor<T>>();
        cursor.Setup(c => c.Current).Returns(documents);
        if (documents.Count == 0)
        {
            cursor.Setup(c => c.MoveNext(It.IsAny<CancellationToken>())).Returns(false);
        }
        else
        {
            cursor.SetupSequence(c => c.MoveNext(It.IsAny<CancellationToken>()))
                .Returns(true)
                .Returns(false);
        }

        _collection
            .Setup(c => c.FindSync(
                It.IsAny<FilterDefinition<T>>(),
                It.IsAny<FindOptions<T, T>>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<T>, FindOptions<T, T>, CancellationToken>((filter, options, _) =>
            {
                Filter = filter;
                Options = options;
            })
            .Returns(cursor.Object);
    }

    public IMongoCollection<T> Object => _collection.Object;

    public Mock<IMongoCollection<T>> Mock => _collection;

    public FilterDefinition<T>? Filter { get; private set; }

    public FindOptions<T, T>? Options { get; private set; }

    public static void AssertPredicate(FilterDefinition<T>? filter, T match, T other)
    {
        var expressionFilter = filter as ExpressionFilterDefinition<T>;
        Assert.IsNotNull(expressionFilter);
        var predicate = expressionFilter.Expression.Compile();
        Assert.IsTrue(predicate(match));
        Assert.IsFalse(predicate(other));
    }
}
