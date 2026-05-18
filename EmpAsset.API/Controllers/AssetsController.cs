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
    public class AssetsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AssetsController> _logger;


        public AssetsController(ApplicationDbContext context, ILogger<AssetsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int pageNumber = 1, 
            [FromQuery] int pageSize = 10,
            [FromQuery] int? categoryId = null,
            [FromQuery] string? status = null,
            [FromQuery] string? sortBy = null)
        {
            var query = _context.Assets.AsQueryable();
            _logger.LogInformation("Getting all assets...");

            // Filtering
            if (categoryId.HasValue)
                query = query.Where(a => a.CategoryId == categoryId.Value);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(a => a.Status == status);

            // Sorting
            query = sortBy?.ToLower() switch
            {
                "expirydate" => query.OrderBy(a => a.ExpiryDate),
                "manufacturingdate" => query.OrderBy(a => a.ManufacturingDate),
                _ => query.OrderBy(a => a.Id) // Default sort
            };

            // Pagination
            var totalItems = await query.CountAsync();
            var assets = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = assets.Select(a => new AssetDto
            {
                Id = a.Id,
                AssetNo = a.AssetNo,
                AssetName = a.AssetName,
                Model = a.Model,
                AssetValue = a.AssetValue,
                Status = a.Status,
                ImageUrl = a.ImageUrl
            });

            return Ok(new { TotalCount = totalItems, PageNumber = pageNumber, PageSize = pageSize, Assets = dtos });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return NotFound(new {message = "Asset not found"});
            return Ok(asset);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] Asset asset)
        {
            _context.Assets.Add(asset);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = asset.Id }, asset);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] Asset asset)
        {
            if (id != asset.Id) return BadRequest();
            _context.Entry(asset).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Asset updated successfully" });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset != null)
            {
                _context.Assets.Remove(asset);
                await _context.SaveChangesAsync();
                return Ok(new { message = "Asset deleted successfully" });
            }
            return NotFound(new { message = "Asset not found for deletion" });
        }

        [HttpGet("my-assets")]
        public async Task<IActionResult> GetMyAssets()
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
            var assets = await _context.Assets.Where(a => a.CurrentOwnerId == userId).Include(a => a.Category).ToListAsync();
            return Ok(assets);
        }
    }
}
