using System.ComponentModel.DataAnnotations;

namespace EmpAsset.Core.DTOs;

public class BorrowRequestDto
{
    [Required]
    public int AssetId { get; set; }
}