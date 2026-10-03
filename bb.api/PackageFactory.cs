namespace bb.api;

public class PackageFactory
{
    private readonly bb.db.PackageTable _packages;

    public PackageFactory(bb.db.PackageTable packages)
    {
        _packages = packages;
    }

    public IReadOnlyList<bb.domain.Package> GetAll() => _packages.GetAll();

    public bb.domain.Package? GetById(Guid packageId) => _packages.GetById(packageId);

    public bb.domain.Package Create(bb.domain.Package package)
    {
        ArgumentNullException.ThrowIfNull(package);
        if (string.IsNullOrWhiteSpace(package.Name))
        {
            throw new InvalidOperationException("Package name is required.");
        }

        _packages.Create(package);
        return package;
    }

    public bb.domain.Package? Update(Guid packageId, bb.domain.Package package)
    {
        ArgumentNullException.ThrowIfNull(package);
        if (_packages.GetById(packageId) is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(package.Name))
        {
            throw new InvalidOperationException("Package name is required.");
        }

        _packages.Update(packageId, package);
        return package;
    }

    public bool Delete(Guid packageId)
    {
        if (_packages.GetById(packageId) is null)
        {
            return false;
        }

        _packages.Delete(packageId);
        return true;
    }
}
