using System.Text.Json.Serialization;

namespace EmpAsset.Core.Models;

public class BorrowingRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public User? Employee { get; set; }
    public int AssetId { get; set; }
    public Asset? Asset { get; set; }
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Returned
    public DateTime? ApprovalDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public string? ManagerComments { get; set; }
}