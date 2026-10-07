using LawyerAssistant.Contracts.Clients;

namespace LawyerAssistant.Web.Models;

/// <summary>Editable copy of a client used by the form dialog.</summary>
public class ClientForm
{
    public Guid? Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? NationalId { get; set; }
    public string Type { get; set; } = "Individual";

    public CreateClientRequest ToRequest() => new(FullName.Trim(), Email, Phone, NationalId, Type);

    public static ClientForm From(ClientDto c) => new()
    {
        Id = c.Id, FullName = c.FullName, Email = c.Email, Phone = c.Phone, NationalId = c.NationalId, Type = c.Type
    };

    public static ClientForm From(ClientDetailsDto c) => new()
    {
        Id = c.Id, FullName = c.FullName, Email = c.Email, Phone = c.Phone, NationalId = c.NationalId, Type = c.Type
    };
}
