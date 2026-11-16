namespace AssetManagement.Application.Contracts;

public class AssetCategoryDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? DefaultProfileId { get; set; }
    public string? DefaultProfileCode { get; set; }
    public string Status { get; set; } = string.Empty;
    public int AssetCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}
