namespace bb.api;

public class LicenseFactory
{
    private readonly bb.db.LicenseTable _licenses;
    private readonly bb.db.PackageTable _packages;
    private readonly bb.db.UserTable _users;

    public LicenseFactory(bb.db.LicenseTable licenses, bb.db.PackageTable packages, bb.db.UserTable users)
    {
        _licenses = licenses;
        _packages = packages;
        _users = users;
    }

    public IReadOnlyList<bb.domain.License> GetAll() => _licenses.GetAll();

    public bb.domain.License? GetById(Guid licenseId) => _licenses.GetById(licenseId);

    public bb.domain.License Create(bb.domain.License license)
    {
        ArgumentNullException.ThrowIfNull(license);
        Validate(license);

        if (_licenses.GetByKey(license.Key) is not null)
        {
            throw new InvalidOperationException($"License key '{license.Key}' already exists.");
        }

        _licenses.Create(license);
        return license;
    }

    public bb.domain.License? Update(Guid licenseId, bb.domain.License license)
    {
        ArgumentNullException.ThrowIfNull(license);
        if (_licenses.GetById(licenseId) is null)
        {
            return null;
        }

        Validate(license);

        var existing = _licenses.GetByKey(license.Key);
        if (existing is not null && existing.Id != licenseId)
        {
            throw new InvalidOperationException($"License key '{license.Key}' already exists.");
        }

        _licenses.Update(licenseId, license);
        return license;
    }

    public bool Delete(Guid licenseId)
    {
        if (_licenses.GetById(licenseId) is null)
        {
            return false;
        }

        _licenses.Delete(licenseId);
        return true;
    }

    private void Validate(bb.domain.License license)
    {
        if (string.IsNullOrWhiteSpace(license.Key))
        {
            throw new InvalidOperationException("License key is required.");
        }

        if (string.IsNullOrWhiteSpace(license.ProductName))
        {
            throw new InvalidOperationException("License product name is required.");
        }

        if (license.PackageId is Guid packageId && _packages.GetById(packageId) is null)
        {
            throw new InvalidOperationException($"Package '{packageId}' was not found.");
        }

        if (license.AssignedUserId is Guid userId && _users.GetById(userId) is null)
        {
            throw new InvalidOperationException($"User '{userId}' was not found.");
        }
    }
}
