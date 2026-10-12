namespace LawyerAssistant.Contracts.Users;

/// <summary>Role is "Admin", "Lawyer", "Client", or empty to remove the role (pending).</summary>
public record SetUserRoleRequest(string Role);

public record SetUserActiveRequest(bool IsActive);
