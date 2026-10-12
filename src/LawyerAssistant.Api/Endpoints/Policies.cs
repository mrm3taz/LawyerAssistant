namespace LawyerAssistant.Api.Endpoints;

public static class Policies
{
    /// <summary>Admins and lawyers: full working access.</summary>
    public const string Staff = "Staff";

    /// <summary>Admins, lawyers and client accounts (clients see only what is shared with them).</summary>
    public const string AnyRole = "AnyRole";
}
