namespace ProstoERP.Framework.Common.Security.FileAccess;

public interface IFileAccessTokenService
{
    string Create(Guid fileId);
    bool Validate(string? requestId, Guid fileId);
}
