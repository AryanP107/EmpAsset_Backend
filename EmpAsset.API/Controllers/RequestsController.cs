using System.Security.Claims;
using EmpAsset.Core.DTOs;
using EmpAsset.Core.Models;
using EmpAsset.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmpAsset.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RequestsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RequestsController> _logger;

        public RequestsController(ApplicationDbContext context,  ILogger<RequestsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost("borrow")]
        public async Task<IActionResult> RequestBorrow([FromBody] BorrowRequestDto model)
        {
            _logger.LogInformation("Borrow request received for Asset ID {AssetId}", model.AssetId);
            var asset = await _context.Assets.FindAsync(model.AssetId);
            if (asset == null) return NotFound(new { message = "Asset not found" });

            if (asset.Status != "Available")
                return BadRequest(new { message = "Asset is not available for borrowing" });

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var request = new BorrowingRequest
            {
                EmployeeId = userId,
                AssetId = model.AssetId,
                Status = "Pending",
                RequestDate = DateTime.UtcNow
            };
            _context.BorrowingRequests.Add(request);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Borrowing request submitted" });
        }

        [HttpPost("service")]
        public async Task<IActionResult> RequestService([FromBody] ServiceRequestDto model)
        {
            var asset = await _context.Assets.FindAsync(model.AssetId);
            if (asset == null) return NotFound(new { message = "Asset not found" });

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var request = new ServiceRequest
            {
                EmployeeId = userId,
                AssetId = model.AssetId,
                IssueType = model.IssueType,
                Description = model.Description,
                Status = "UnderReview",
                RequestDate = DateTime.UtcNow
            };
            _context.ServiceRequests.Add(request);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Service request submitted" });
        }

        [HttpGet("my-borrow-requests")]
        public async Task<IActionResult> GetMyBorrowRequests([FromQuery] string? status = null)
        {
            _logger.LogInformation("Retrieving borrow requests for current user");
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var query = _context.BorrowingRequests
                .Where(br => br.EmployeeId == userId)
                .Include(br => br.Asset)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(br => br.Status == status);

            var requests = await query.ToListAsync();
            return Ok(requests);
        }

        [HttpGet("my-service-requests")]
        public async Task<IActionResult> GetMyServiceRequests()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var requests = await _context.ServiceRequests
                .Where(sr => sr.EmployeeId == userId)
                .Include(sr => sr.Asset)
                .ToListAsync();
            return Ok(requests);
        }
        
        [HttpGet("all-borrow-requests")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllBorrowRequests(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? status = null)
        {
            var query = _context.BorrowingRequests
                .Include(br => br.Asset)
                .Include(br => br.Employee)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(br => br.Status == status);

            var totalItems = await query.CountAsync();
            var requests = await query
                .OrderByDescending(br => br.RequestDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new { TotalCount = totalItems, PageNumber = pageNumber, PageSize = pageSize, Requests = requests });
        }

        [HttpGet("all-service-requests")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllServiceRequests(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? status = null,
            [FromQuery] string? issueType = null)
        {
            var query = _context.ServiceRequests
                .Include(sr => sr.Asset)
                .Include(sr => sr.Employee)
                .AsQueryable();

            // Filtering
            if (!string.IsNullOrEmpty(status))
                query = query.Where(sr => sr.Status == status);

            if (!string.IsNullOrEmpty(issueType))
                query = query.Where(sr => sr.IssueType == issueType);

            // Sorting by RequestDate
            query = query.OrderByDescending(sr => sr.RequestDate);

            var totalItems = await query.CountAsync();
            var requests = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new { TotalCount = totalItems, PageNumber = pageNumber, PageSize = pageSize, Requests = requests });
        }

        [HttpPatch("borrow/{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateBorrowStatus(int id, [FromBody] string status)
        {
            var request = await _context.BorrowingRequests.FindAsync(id);
            if (request == null) return NotFound(new  { message = "Borrowing request not found" });
            
            request.Status = status;
            if (status == "Approved")
            {
                request.ApprovalDate = DateTime.UtcNow;
                var asset = await _context.Assets.FindAsync(request.AssetId);
                if (asset != null)
                {
                    asset.Status = "Allocated";
                    asset.CurrentOwnerId = request.EmployeeId;
                }
            }
            await _context.SaveChangesAsync();
            
            return Ok(new { message = "Borrowing request status updated successfully" });
        }
        
        [HttpPatch("service/{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateServiceStatus(int id, [FromBody] string status)
        {
            var request = await _context.ServiceRequests.FindAsync(id);
            if (request == null) return NotFound(new  { message = "Service request not found" });
            
            request.Status = status;
            
            await _context.SaveChangesAsync();
            return Ok(new { message = "Service request status updated successfully" });
        }
    }
}
