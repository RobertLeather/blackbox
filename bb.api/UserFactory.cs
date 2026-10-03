namespace bb.api;

public class UserFactory
{
    private readonly bb.db.UserTable _userFactory;

    public UserFactory(bb.db.UserTable userFactory)
    {
        _userFactory = userFactory;
    }

    public IReadOnlyList<bb.domain.User> GetAll()
    {
        return _userFactory.GetAll();
    }

    public bb.domain.User? GetById(Guid userId)
    {
        return _userFactory.GetById(userId);
    }

    public bb.domain.User? GetByEmail(string email)
    {
        return _userFactory.GetByEmail(email);
    }

    public bb.domain.User Create(bb.domain.User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        Validate(user);

        var existing = _userFactory.GetByEmail(user.Email);
        if (existing is not null)
        {
            throw new InvalidOperationException($"User with email '{user.Email}' already exists.");
        }

        _userFactory.Create(user);
        return user;
    }

    public bb.domain.User? Update(Guid userId, bb.domain.User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (_userFactory.GetById(userId) is null)
        {
            return null;
        }

        Validate(user);

        var existing = _userFactory.GetByEmail(user.Email);
        if (existing is not null && existing.Id != userId)
        {
            throw new InvalidOperationException($"User with email '{user.Email}' already exists.");
        }

        _userFactory.Update(userId, user);
        return user;
    }

    public bool Delete(Guid userId)
    {
        if (_userFactory.GetById(userId) is null)
        {
            return false;
        }

        _userFactory.Delete(userId);
        return true;
    }

    private static void Validate(bb.domain.User user)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new InvalidOperationException("User email is required.");
        }
    }
}
