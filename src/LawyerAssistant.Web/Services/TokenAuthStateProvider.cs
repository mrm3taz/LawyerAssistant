using System.Security.Claims;
using System.Text.Json;
using LawyerAssistant.Contracts.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace LawyerAssistant.Web.Services;

public record SessionInfo(
    string Token,
    DateTime ExpiresAtUtc,
    string Email,
    string FullName,
    List<string> Roles,
    Guid? UserId);

/// <summary>
/// Keeps the signed-in user (and the API token) for this browser tab.
/// The session survives a page refresh because it is stored in protected session storage.
/// </summary>
public class TokenAuthStateProvider(ProtectedSessionStorage storage) : AuthenticationStateProvider
{
    private const string Key = "la.session";
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private SessionInfo? _session;
    private bool _loaded;

    public SessionInfo? Session => _session;
    public string? Token => _session?.Token;
    public bool IsAdmin => IsInRole("Admin");
    public bool IsInRole(string role) => _session?.Roles.Contains(role) == true;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        await EnsureLoadedAsync();

        if (_session is null || _session.ExpiresAtUtc <= DateTime.UtcNow)
            return Anonymous;

        return new AuthenticationState(CreatePrincipal(_session));
    }

    public async Task LoginAsync(LoginResponse response)
    {
        _session = new SessionInfo(
            response.Token, response.ExpiresAtUtc, response.Email, response.FullName,
            response.Roles, ReadSubject(response.Token));
        _loaded = true;

        try { await storage.SetAsync(Key, _session); } catch { /* keep the in-memory session */ }

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    /// <summary>Keeps the name shown in the top bar in sync after the profile is edited.</summary>
    public async Task UpdateFullNameAsync(string fullName)
    {
        if (_session is null) return;

        _session = _session with { FullName = fullName };

        try { await storage.SetAsync(Key, _session); } catch { /* ignore */ }

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task LogoutAsync()
    {
        _session = null;
        _loaded = true;

        try { await storage.DeleteAsync(Key); } catch { /* ignore */ }

        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous));
    }

    private async Task EnsureLoadedAsync()
    {
        if (_loaded) return;

        try
        {
            var result = await storage.GetAsync<SessionInfo>(Key);
            if (result.Success) _session = result.Value;
            _loaded = true;
        }
        catch (InvalidOperationException)
        {
            // JavaScript is not available yet (pre-rendering). Try again on the next call.
        }
        catch
        {
            _loaded = true;   // unreadable or tampered data: treat as signed out
        }
    }

    private static ClaimsPrincipal CreatePrincipal(SessionInfo s)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, s.FullName),
            new(ClaimTypes.Email, s.Email)
        };
        claims.AddRange(s.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"));
    }

    /// <summary>Reads the user id ("sub") from the token. The API validates the token; this is display only.</summary>
    private static Guid? ReadSubject(string jwt)
    {
        try
        {
            var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));
            return doc.RootElement.TryGetProperty("sub", out var sub) && Guid.TryParse(sub.GetString(), out var id)
                ? id
                : null;
        }
        catch
        {
            return null;
        }
    }
}
