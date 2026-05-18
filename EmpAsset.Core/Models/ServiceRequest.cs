namespace EmpAsset.Core.Models;

public class ServiceRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public User? Employee { get; set; }
    public int AssetId { get; set; }
    
    public Asset? Asset { get; set; }
    public string IssueType { get; set; } = string.Empty; // Malfunction, Repair
    public string Description { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "UnderReview"; // UnderReview, InProgress, Completed
    public string? AdminNotes { get; set; }
}