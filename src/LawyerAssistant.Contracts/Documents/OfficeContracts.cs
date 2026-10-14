namespace LawyerAssistant.Contracts.Documents;

public record NewOfficeDocumentRequest(string Title);
public record OfficeSessionDto(string EditorUrl, string AccessToken, long AccessTokenTtl);
