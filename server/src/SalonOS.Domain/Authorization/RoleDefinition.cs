namespace SalonOS.Domain.Authorization;

public sealed class RoleDefinition
{
    public Guid Id { get; }
    public string Name { get; }
    public IReadOnlySet<string> Permissions { get; }

    private RoleDefinition(Guid id, string name, IReadOnlySet<string> permissions) =>
        (Id, Name, Permissions) = (id, name, permissions);

    public static RoleDefinition Create(Guid id, string name, IEnumerable<string> permissions)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A role ID is required.", nameof(id));

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(permissions);
        var set = permissions.ToHashSet(StringComparer.Ordinal);
        if (set.Any(code => !PermissionCodes.All.Contains(code)))
            throw new ArgumentException("The role contains an unknown permission.", nameof(permissions));

        return new(id, name.Trim(), set);
    }
}
