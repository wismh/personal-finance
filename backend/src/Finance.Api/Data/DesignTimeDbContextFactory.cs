using Finance.Api.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Finance.Api.Data;

/// <summary>Lets <c>dotnet ef</c> create migrations without starting the web host.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=finance_design")
            .UseSnakeCaseNamingConvention()
            .Options;
        return new AppDbContext(options, new NoCurrentUser());
    }

    private sealed class NoCurrentUser : ICurrentUser
    {
        public Guid? UserIdOrNull => null;
        public Guid UserId => throw new InvalidOperationException("No user at design time");
    }
}
