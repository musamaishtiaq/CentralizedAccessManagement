namespace CentralizedAccessManagement.Domain.Entities;

public sealed class PermissionEntity
{
    public Guid Id { get; set; }

    public Guid AppId { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public string? Group { get; set; }

    public ApplicationEntity? App { get; set; }
}

