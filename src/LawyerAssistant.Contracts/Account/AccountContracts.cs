namespace LawyerAssistant.Contracts.Account;

public record ProfileDto(Guid Id, string FullName, string Email, string? PhoneNumber, List<string> Roles);

public record UpdateProfileRequest(string FullName, string? PhoneNumber);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
