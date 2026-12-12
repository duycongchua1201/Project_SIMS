namespace SIMS.Persistence.Seeding;

public sealed class DemoSeedOptions
{
    public DemoAccountOptions Admin { get; set; } = new();
    public DemoAccountOptions Faculty { get; set; } = new();
    public DemoAccountOptions Student { get; set; } = new();
}

public sealed class DemoAccountOptions
{
    public string? Password { get; set; }
}
