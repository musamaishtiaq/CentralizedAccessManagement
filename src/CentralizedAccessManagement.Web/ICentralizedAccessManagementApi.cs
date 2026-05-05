using CentralizedAccessManagement.Application.Contracts.Auth;
using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Application.Contracts.Apps;
using Refit;

namespace CentralizedAccessManagement.Web;

public interface ICentralizedAccessManagementApi
{
    [Post("/api/v1/token/login")]
    Task<TokenResponse> LoginAsync([Body] TokenRequest request, CancellationToken cancellationToken = default);

    [Post("/api/v1/token/refresh-token")]
    Task<TokenResponse> RefreshTokenAsync(
        [Body] RefreshTokenRequest request,
        CancellationToken cancellationToken = default
    );

    [Get("/api/v1/users/all")]
    Task<IReadOnlyList<UserResponse>> GetUsersAsync(CancellationToken cancellationToken = default);

    [Post("/api/v1/users")]
    Task<UserResponse> CreateUserAsync(
        [Body] CreateUserRequest request,
        CancellationToken cancellationToken = default);

    [Put("/api/v1/users/{userId}")]
    Task<UserResponse> UpdateUserAsync(
        Guid userId,
        [Body] UpdateUserRequest request,
        CancellationToken cancellationToken = default);

    [Delete("/api/v1/users/{userId}")]
    Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default);

    [Get("/api/v1/users/{userId}/roles")]
    Task<IReadOnlyList<string>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default);

    [Put("/api/v1/users/{userId}/roles")]
    Task UpdateUserRolesAsync(
        Guid userId,
        [Body] UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default
    );

    [Get("/api/v1/roles/all")]
    Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken = default);

    [Post("/api/v1/roles")]
    Task<RoleResponse> CreateRoleAsync(
        [Body] CreateRoleRequest request,
        CancellationToken cancellationToken = default);

    [Put("/api/v1/roles/{roleId}")]
    Task<RoleResponse> UpdateRoleAsync(
        Guid roleId,
        [Body] UpdateRoleRequest request,
        CancellationToken cancellationToken = default);

    [Delete("/api/v1/roles/{roleId}")]
    Task DeleteRoleAsync(Guid roleId, CancellationToken cancellationToken = default);

    [Get("/api/v1/roles/{roleId}/permissions")]
    Task<IReadOnlyList<string>> GetRolePermissionsAsync(Guid roleId, CancellationToken cancellationToken = default);

    [Put("/api/v1/roles/{roleId}/permissions")]
    Task UpdateRolePermissionsAsync(
        Guid roleId,
        [Body] UpdateRolePermissionsRequest request,
        CancellationToken cancellationToken = default
    );

    [Get("/api/v1/permissions/{appKey}/all")]
    Task<IReadOnlyList<PermissionResponse>> GetPermissionsForAppAsync(
        string appKey,
        CancellationToken cancellationToken = default
    );

    [Post("/api/v1/apps/{appKey}/permissions:sync")]
    Task SyncPermissionsAsync(
        string appKey,
        [Body] PermissionSyncRequest request,
        CancellationToken cancellationToken = default
    );
}

