using System.ComponentModel.DataAnnotations;

namespace EmpAsset.Core.Models;

public class Asset
{
    public int Id { get; set; }
    [Required, StringLength(50, ErrorMessage = "Unique Asset Number should be between 1 and 50 characters.")]
    public string AssetNo { get; set; } = string.Empty; // Unique ID like AST-001
    [Required, StringLength(200, MinimumLength = 3, ErrorMessage = "Asset Name should be between 3 and 200 characters.")]
    public string AssetName { get; set; } = string.Empty;
    [Required]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    [Required, StringLength(100)]
    public string Model { get; set; } = string.Empty;
    public DateTime? ManufacturingDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    [Range(0, double.MaxValue)]
    public decimal AssetValue { get; set; }
    [Required]
    public string Status { get; set; } = "Available"; // Available, Allocated, Damaged, UnderService
    public string? ImageUrl { get; set; }
    public int? CurrentOwnerId { get; set; }
    public User? CurrentOwner { get; set; }
}