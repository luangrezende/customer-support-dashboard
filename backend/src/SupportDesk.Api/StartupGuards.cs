namespace SupportDesk.Api;

internal static class StartupGuards
{
    // Dropping the database is only meant for the demo data; refusing here keeps a stray flag from wiping real data.
    public static void EnsureResetAllowed(bool isDevelopment, bool resetRequested)
    {
        if (resetRequested && !isDevelopment)
        {
            throw new InvalidOperationException(
                "Resetting the database (--reset-db or Seeding:ResetOnStart) is only allowed when ASPNETCORE_ENVIRONMENT is Development.");
        }
    }
}
