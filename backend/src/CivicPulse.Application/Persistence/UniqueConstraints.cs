namespace CivicPulse.Application.Persistence;

/// <summary>Unique keys whose violation a use case translates into a domain outcome.</summary>
public static class UniqueConstraints
{
    public const string UserEmail = "UX_users_email";

    /// <summary>The composite primary key; MySQL names it <c>table.PRIMARY</c> in the error.</summary>
    public const string ComplaintSupportKey = "complaint_supports.PRIMARY";
}
