using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Osrs.Web.Data;

/// <summary>Lets "dotnet ef" create migrations without a running database.</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<CompanionDb>
{
    public CompanionDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CompanionDb>().UseNpgsql("Host=localhost;Database=osrs_companion").Options);
}
