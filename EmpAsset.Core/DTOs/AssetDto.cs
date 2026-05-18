namespace EmpAsset.Core.DTOs;

public class AssetDto
{
    public int Id { get; set; }
    public string AssetNo { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public decimal AssetValue { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}