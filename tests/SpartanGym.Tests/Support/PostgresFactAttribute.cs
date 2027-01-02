namespace SpartanGym.Tests.Support;

public static class PostgresEnvironment
{
    public const string ServerVariable = "SPARTAN_TEST_DB";
    public const string RequiredVariable = "SPARTAN_TEST_DB_REQUIRED";

    public static string? Server => Environment.GetEnvironmentVariable(ServerVariable);

    public static bool Required => Environment.GetEnvironmentVariable(RequiredVariable) == "1";

    public static bool Enabled => Required || !string.IsNullOrWhiteSpace(Server);
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (!PostgresEnvironment.Enabled)
            Skip = "Requiere PostgreSQL: definí SPARTAN_TEST_DB (ver docs/setup.md).";
    }
}
