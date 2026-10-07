using System.Security.Claims;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Domain.Common;
using Microsoft.AspNetCore.Http;

namespace LawyerAssistant.Infrastructure.Identity;

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId =>
        Guid.TryParse(Principal?.FindFirst("sub")?.Value, out var id) ? id : null;

    public string? Email => Principal?.FindFirst("email")?.Value;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    public bool IsAdmin => IsInRole(Roles.Admin);
}
