using System.ComponentModel.DataAnnotations;

namespace EmpAsset.Core.DTOs;

public class AuditUpdateDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Notes { get; set; }
}