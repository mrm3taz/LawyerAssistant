namespace LawyerAssistant.Contracts.Auth;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token, DateTime ExpiresAtUtc, string Email, string FullName, List<string> Roles);

public record RegisterUserRequest(string Email, string Password, string FullName, string Role);

public record SignUpRequest(string FullName, string Email, string Password);
