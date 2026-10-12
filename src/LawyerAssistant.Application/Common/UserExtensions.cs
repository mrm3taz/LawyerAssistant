using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Application.Common;

public static class UserExtensions
{
    /// <summary>Admins and lawyers. Client accounts are read-only guests.</summary>
    public static bool IsStaff(this ICurrentUser user) => user.IsAdmin || user.IsInRole(Roles.Lawyer);
}
