using System.Net.Mail;
using SalonOS.Domain.Authentication;

namespace SalonOS.Domain.Organizations;

public sealed class OrganizationRegistration
{
    public Guid OrganizationId { get; }
    public string Name { get; }
    public string BranchName { get; }
    public string TimeZone { get; }
    public string AdministratorEmail { get; }

    public OrganizationRegistration(Guid organizationId, string name, string branchName,
        string timeZone, string administratorEmail)
    {
        if (organizationId == Guid.Empty)
            throw new ArgumentException("An organization ID is required.", nameof(organizationId));

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(branchName);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone);
        ArgumentException.ThrowIfNullOrWhiteSpace(administratorEmail);

        var zoneId = timeZone.Trim();
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone) ||
            (!zone.HasIanaId && zone != TimeZoneInfo.Utc) || zone.Id != zoneId)
            throw new ArgumentException("Use a valid IANA time zone ID.", nameof(timeZone));

        var email = administratorEmail.Trim();
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Enter a single administrator email address.", nameof(administratorEmail));

        OrganizationId = organizationId;
        Name = name.Trim();
        BranchName = branchName.Trim();
        TimeZone = zoneId;
        AdministratorEmail = AccountEmail.Normalize(email);
    }
}
