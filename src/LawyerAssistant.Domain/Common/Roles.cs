namespace LawyerAssistant.Domain.Common;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Lawyer = "Lawyer";
    public const string Assistant = "Assistant";

    public static readonly string[] All = [Admin, Lawyer, Assistant];
}
