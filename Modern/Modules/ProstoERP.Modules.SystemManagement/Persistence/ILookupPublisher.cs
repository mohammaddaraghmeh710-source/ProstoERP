namespace ProstoERP.Modules.SystemManagement.Persistence;

internal interface ILookupPublisher
{
    Task PublishAsync(bool replay, CancellationToken token);
}
