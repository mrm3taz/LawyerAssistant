using Microsoft.AspNetCore.Identity;

namespace LawyerAssistant.Infrastructure.Identity;

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
