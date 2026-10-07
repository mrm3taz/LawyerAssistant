namespace LawyerAssistant.Web.Services;

public record ApiResult(bool Ok, string? Error = null, int Status = 0);

public record ApiResult<T>(bool Ok, T? Value, string? Error = null, int Status = 0) : ApiResult(Ok, Error, Status);
