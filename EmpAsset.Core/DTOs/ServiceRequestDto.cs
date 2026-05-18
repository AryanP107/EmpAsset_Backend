using System.ComponentModel.DataAnnotations;

namespace EmpAsset.Core.DTOs;

public class ServiceRequestDto
{
    [Required]
    public int AssetId { get; set; }
    [Required, StringLength(100)]
    public string IssueType { get; set; } = string.Empty;
    [Required, StringLength(500)]
    public string Description { get; set; } = string.Empty;
}