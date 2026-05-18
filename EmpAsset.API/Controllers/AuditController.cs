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
    [Authorize(Roles = "Admin")]
    public class AuditController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AuditController> _logger;

        public AuditController(ApplicationDbContext context, ILogger<AuditController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? status = null)
        {
            var query = _context.Audits
                .Include(a => a.Asset)
                .Include(a => a.Employee)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(a => a.Status == status);

            // Sort by Audit Date (latest first)
            query = query.OrderByDescending(a => a.AuditDate ?? a.AuditRequestDate);

            var totalItems = await query.CountAsync();
            var audits = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new { TotalCount = totalItems, PageNumber = pageNumber, PageSize = pageSize, Audits = audits });
        }

        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingAudits()
        {
            var audits = await _context.Audits
                .Where(a => a.Status == "Pending")
                .Include(a => a.Asset)
                .Include(a => a.Employee)
                .ToListAsync();
            return Ok(audits);
        }

        [HttpPost("initiate")]
        public async Task<IActionResult> InitiateAudit([FromBody] AuditRecord audit)
        {
            _logger.LogInformation("Initiating audit for Asset ID {AssetId}", audit.AssetId);
            var asset = await _context.Assets.FindAsync(audit.AssetId);
            if (asset == null) return NotFound(new { message = "Asset not found" });

            var employee = await _context.Users.FindAsync(audit.EmployeeId);
            if (employee == null) return NotFound(new { message = "Employee not found" });

            audit.AuditRequestDate = DateTime.UtcNow;
            audit.Status = "Pending";
            _context.Audits.Add(audit);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Audit initiated" });
        }

        [HttpPatch("{id}/verify")]
        public async Task<IActionResult> VerifyAudit(int id, [FromBody] AuditUpdateDto model)
        {
            var audit = await _context.Audits.FindAsync(id);
            if (audit == null) return NotFound(new { message = "Audit not found" });

            audit.Status = model.Status;
            audit.Notes = model.Notes;
            audit.AuditDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Audit status updated successfully" });
        }
    }
}
