namespace AP.Contracts.AccessTests.Dataverse;

/// <summary>
/// Configuration comes from environment variables only (CLAUDE.md rule 6). Nothing is read from the repo.
/// See tests/AccessTests/README.md for the list.
/// </summary>
public sealed class DataverseConfig
{
    public required string EnvironmentUrl { get; init; }
    public required string TenantId { get; init; }
    public required string ClientId { get; init; }
    public required string ClientSecret { get; init; }
    public required string SiteId { get; init; }
    public required IReadOnlyDictionary<string, string> DriveIds { get; init; }

    public static DataverseConfig Load()
    {
        var missing = new List<string>();
        string Need(string name)
        {
            var v = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(v)) missing.Add(name);
            return v ?? "";
        }
        var cfg = new DataverseConfig
        {
            EnvironmentUrl = Need("AVTAL_DV_URL").TrimEnd('/'),
            TenantId = Need("AVTAL_TENANT_ID"),
            ClientId = Need("AVTAL_TEST_CLIENT_ID"),
            ClientSecret = Need("AVTAL_TEST_CLIENT_SECRET"),
            SiteId = Need("AVTAL_SP_SITE_ID"),
            DriveIds = new Dictionary<string, string>
            {
                ["Avtal-Normal"] = Need("AVTAL_SP_DRIVE_NORMAL"),
                ["Avtal-Begransad"] = Need("AVTAL_SP_DRIVE_BEGRANSAD"),
            },
        };
        foreach (var a in Enum.GetValues<Actor>())
            if (ActorVar(a, "OBJECTID") is null && ActorVar(a, "SYSTEMUSERID") is null)
                missing.Add($"AVTAL_ACTOR_{a.ToString().ToUpperInvariant()}_OBJECTID (or _SYSTEMUSERID)");
        if (missing.Count > 0)
            throw new TargetNotReadyException(
                "Ingen testmiljö är konfigurerad. Saknade miljövariabler: " + string.Join(", ", missing) +
                ". Testerna räknas som underkända tills de körts mot Dataverse. Se tests/AccessTests/README.md.");
        return cfg;
    }

    public static string? ActorVar(Actor actor, string suffix)
    {
        var v = Environment.GetEnvironmentVariable($"AVTAL_ACTOR_{actor.ToString().ToUpperInvariant()}_{suffix}");
        return string.IsNullOrWhiteSpace(v) ? null : v;
    }
}
