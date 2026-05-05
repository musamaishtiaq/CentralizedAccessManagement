namespace CentralizedAccessManagement.Infrastructure.Seeding;

public sealed class SeedSettings
{
    public string SuperAdminEmail { get; init; } = "superadmin@cam.com";

    public string SuperAdminPassword { get; init; } = "123Pa$$word!";

    public string BasicUserEmail { get; init; } = "basic@cam.com";

    public string BasicUserPassword { get; init; } = "123Pa$$word!";

    public List<SeedApp> DefaultApps { get; init; } = new();

    public sealed class SeedApp
    {
        public required string AppKey { get; init; }

        public required string Audience { get; init; }
    }
}

