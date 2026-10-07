namespace LawyerAssistant.Contracts.Users;

public record UserDto(Guid Id, string FullName, string Email, List<string> Roles, bool IsActive);
