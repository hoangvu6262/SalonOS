namespace SalonOS.Domain.Gmail;

public sealed record BranchRule(Guid BranchId, string? StoreId, string? SalonName, string? Address);
public sealed record StaffMatch(Guid EmployeeId, Guid BranchId, string Alias);
public sealed record RoutingResult(Guid? BranchId, Guid? EmployeeId, string? Reason);

public static class BookingRouting
{
    public static string Key(string? text) =>
        (text ?? "").Normalize(System.Text.NormalizationForm.FormKC).Trim();

    public static RoutingResult Resolve(BookingCandidate item, Guid? dedicated,
        IReadOnlyList<BranchRule> rules, IReadOnlyList<StaffMatch> eligible)
    {
        HashSet<Guid>? branches = dedicated is Guid id ? [id] : null;
        void Intersect(IEnumerable<Guid> matches)
        {
            if (branches is null) branches = matches.ToHashSet();
            else branches.IntersectWith(matches);
        }
        if (!string.IsNullOrWhiteSpace(item.StoreId))
        {
            var ids = rules.Where(x => x.StoreId?.Trim() == item.StoreId.Trim()).ToArray();
            if (ids.Length == 0) return new(null, null, "unmapped_store");
            Intersect(ids.Select(x => x.BranchId));
        }
        void Compare(string? value, Func<BranchRule, string?> field)
        {
            if (Key(value).Length == 0) return;
            var known = rules.Where(x => Key(field(x)).Length > 0).ToArray();
            var hits = known.Where(x => Key(field(x)) == Key(value)).ToArray();
            if (hits.Length > 0 || (dedicated.HasValue && known.Length > 0))
                Intersect(hits.Select(x => x.BranchId));
        }
        Compare(item.SalonName, x => x.SalonName);
        Compare(item.Address, x => x.Address);
        if (branches?.Count == 0) return new(null, null, "branch_conflict");
        Guid? employee = null;
        if (!item.NoPreference)
        {
            if (Key(item.Employee).Length == 0) return new(null, null, "missing_staff");
            var hits = eligible.Where(x => Key(x.Alias) == Key(item.Employee) &&
                (branches == null || branches.Contains(x.BranchId))).Distinct().ToArray();
            var ids = hits.Select(x => x.EmployeeId).Distinct().ToArray();
            if (ids.Length != 1) return new(null, null, ids.Length == 0 ? "unmatched_staff" : "ambiguous_staff");
            employee = ids[0];
            Intersect(hits.Select(x => x.BranchId));
        }
        return branches?.Count == 1 ? new(branches.Single(), employee, null)
            : new(null, null, "unresolved_branch");
    }
}
