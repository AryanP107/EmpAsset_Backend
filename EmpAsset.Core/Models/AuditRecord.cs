using System.ComponentModel.DataAnnotations;

namespace EmpAsset.Core.Models;

public class AuditRecord
{
    public int Id { get; set; }
    [Required]
    public int EmployeeId { get; set; }
    public User? Employee { get; set; }
    [Required]
    public int AssetId { get; set; }
    public Asset? Asset { get; set; }
    [Required]
    public DateTime AuditRequestDate { get; set; } = DateTime.UtcNow;
    [Required]
    public string Status { get; set; } = "Pending"; // Pending, Verified, Rejected
    public DateTime? AuditDate { get; set; }
    [StringLength(500)]
    public string? Notes { get; set; }
}