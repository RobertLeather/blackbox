namespace bb.api;

public class UserFactory
{
    private readonly bb.db.UserFactory _userFactory;

    public UserFactory(bb.db.UserFactory userFactory)
    {
        _userFactory = userFactory;
    }

    public IReadOnlyList<bb.domain.User> GetAll()
    {
        return _userFactory.GetAll();
    }

    public bb.domain.User? GetByEmail(string email)
    {
        return _userFactory.GetByEmail(email);
    }
}