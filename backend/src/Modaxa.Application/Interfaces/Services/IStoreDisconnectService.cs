namespace Modaxa.Application.Interfaces.Services;

public interface IStoreDisconnectService
{
    Task<bool> DisconnectAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        CancellationToken cancellationToken = default);
}
