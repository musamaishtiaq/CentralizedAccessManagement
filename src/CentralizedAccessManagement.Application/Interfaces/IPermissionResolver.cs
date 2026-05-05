namespace CentralizedAccessManagement.Application.Interfaces;

public interface IPermissionResolver
{
    Task<IReadOnlyCollection<string>> GetUserPermissionsForAppAsync(
        Guid userId,
        string appKey,
        CancellationToken cancellationToken = default
    );
}

