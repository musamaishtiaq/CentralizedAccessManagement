namespace CentralizedAccessManagement.Domain.Entities;

public sealed class ApplicationEntity
{
    public Guid Id { get; set; }

    public required string AppKey { get; set; }

    public required string Audience { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<PermissionEntity> Permissions { get; set; } = new List<PermissionEntity>();
}

