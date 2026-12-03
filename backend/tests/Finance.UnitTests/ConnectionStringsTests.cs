using Finance.Api.Infrastructure;
using Npgsql;

namespace Finance.UnitTests;

public sealed class ConnectionStringsTests
{
    [Fact]
    public void Plain_connection_string_is_kept()
    {
        const string value = "Host=db;Port=5432;Database=finance;Username=finance;Password=finance";
        Assert.Equal(value, ConnectionStrings.Normalize(value));
    }

    [Fact]
    public void Provider_url_is_converted_with_ssl()
    {
        var builder = new NpgsqlConnectionStringBuilder(ConnectionStrings.Normalize("postgres://fin%40user:p%3Ass@db.example.com:6543/finance_db"));

        Assert.Equal(("db.example.com", 6543, "finance_db", "fin@user", "p:ss", SslMode.Require),
            (builder.Host, builder.Port, builder.Database, builder.Username, builder.Password, builder.SslMode));
    }

    [Fact]
    public void Url_without_port_uses_default_and_respects_sslmode()
    {
        var builder = new NpgsqlConnectionStringBuilder(ConnectionStrings.Normalize("postgresql://u:p@host/db?sslmode=disable"));
        Assert.Equal((5432, SslMode.Disable), (builder.Port, builder.SslMode));
    }

    [Fact]
    public void Missing_value_fails_fast() => Assert.Throws<InvalidOperationException>(() => ConnectionStrings.Normalize(null));
}
