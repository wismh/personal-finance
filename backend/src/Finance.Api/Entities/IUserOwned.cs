namespace Finance.Api.Entities;

/// <summary>Rows that belong to one user. EF Core filters them by the current user automatically.</summary>
public interface IUserOwned
{
    Guid UserId { get; }
}
