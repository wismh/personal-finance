namespace Finance.Api.Auth;

public interface ICurrentUser
{
    /// <summary>The authenticated user's id, or null outside an authenticated request.</summary>
    Guid? UserIdOrNull { get; }

    /// <summary>The authenticated user's id; throws when there is none.</summary>
    Guid UserId { get; }
}
