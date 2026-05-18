using System.Security.Claims;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EmpAsset.API.Controllers;
using EmpAsset.Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace EmpAsset.Tests
{
    [TestFixture]
    public class AssetsControllerTests : TestBase
    {
        [Test]
        public async Task GetAll_ReturnsAllAssets()
        {
            // Arrange
            using var context = GetDbContext();
            context.Assets.Add(new Asset { AssetNo = "A1", AssetName = "Laptop", Model = "X1", AssetValue = 1000 });
            context.Assets.Add(new Asset { AssetNo = "A2", AssetName = "Phone", Model = "S21", AssetValue = 800 });
            await context.SaveChangesAsync();

            var controller = new AssetsController(context, new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());

            // Act
            var result = await controller.GetAll() as OkObjectResult;

            // Assert
            Assert.That(result, Is.Not.Null);
            var resultValue = result.Value;
            var assetsProp = resultValue.GetType().GetProperty("Assets");
            var assetsValue = assetsProp.GetValue(resultValue, null);
            var assets = ((IEnumerable)assetsValue).Cast<EmpAsset.Core.DTOs.AssetDto>();
            Assert.That(assets.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task GetMyAssets_ReturnOnlyOwnedAssets()
        {
            // Arrange
            using var context = GetDbContext();
            
            // Fix: Use IDs that don't conflict with seed data (1,2,3,4) or other tests.
            var cat = new Category { Id = 901, Name = "TestCat" };
            context.Categories.Add(cat);

            var user = new User { Id = 901, Email = "me@test.com" };
            context.Users.Add(user);
            
            context.Assets.Add(new Asset { Id = 901, AssetNo = "A1_Unique", AssetName = "My Laptop", CurrentOwnerId = 901, CategoryId = 901 });
            context.Assets.Add(new Asset { Id = 902, AssetNo = "A2_Unique", AssetName = "Other Phone", CurrentOwnerId = 902, CategoryId = 901 });
            await context.SaveChangesAsync();

            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            
            // Mocking User Identity - Explicitly use the URI claim type
            var claimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier";
            var claims = new List<Claim> { new Claim(claimType, "901") };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };

            // Act
            var result = await controller.GetMyAssets() as OkObjectResult;

            // Assert
            Assert.That(result, Is.Not.Null);
            var items = (IEnumerable<Asset>)result.Value;
            Assert.That(items.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetAll_EmptyList_ReturnsEmpty()
        {
            using var context = GetDbContext();
            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var result = await controller.GetAll() as OkObjectResult;
            Assert.That(result, Is.Not.Null);
            var resultValue = result.Value;
            var assetsProp = resultValue.GetType().GetProperty("Assets");
            var assetsValue = assetsProp.GetValue(resultValue, null);
            var assets = ((IEnumerable)assetsValue).Cast<EmpAsset.Core.DTOs.AssetDto>();
            Assert.That(assets.Count(), Is.EqualTo(0));
        }

        [Test]
        public async Task GetById_ExistingAsset_ReturnsOk()
        {
            using var context = GetDbContext();
            context.Assets.Add(new Asset { Id = 5, AssetNo = "B1", AssetName = "Monitor" });
            await context.SaveChangesAsync();

            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var result = await controller.GetById(5) as OkObjectResult;
            Assert.That(result, Is.Not.Null);
            var asset = (Asset)result.Value;
            Assert.That(asset.AssetNo, Is.EqualTo("B1"));
        }

        [Test]
        public async Task GetById_NonExistingAsset_ReturnsNotFound()
        {
            using var context = GetDbContext();
            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var result = await controller.GetById(99);
            Assert.That(result, Is.TypeOf<NotFoundObjectResult>());
        }

        [Test]
        public async Task Create_ValidAsset_ReturnsCreated()
        {
            using var context = GetDbContext();
            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var asset = new Asset { AssetNo = "C1", AssetName = "Keyboard", Model = "Mech", AssetValue = 100 };
            
            var result = await controller.Create(asset) as CreatedAtActionResult;
            Assert.That(result, Is.Not.Null);
            Assert.That(context.Assets.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task Update_ValidAsset_ReturnsOk()
        {
            using var context = GetDbContext();
            var asset = new Asset { Id = 950, AssetNo = "D1_Unique", AssetName = "Mouse" };
            context.Assets.Add(asset);
            await context.SaveChangesAsync();
            
            // Fix: Detach the entity so the controller can track its own instance without conflict
            context.Entry(asset).State = Microsoft.EntityFrameworkCore.EntityState.Detached;

            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var updatedAsset = new Asset { Id = 950, AssetNo = "D1_Unique", AssetName = "Gaming Mouse" };
            
            var result = await controller.Update(950, updatedAsset);
            Assert.That(result, Is.TypeOf<OkObjectResult>());
        }

        [Test]
        public async Task Update_IdMismatch_ReturnsBadRequest()
        {
            using var context = GetDbContext();
            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var asset = new Asset { Id = 1, AssetNo = "E1" };
            var result = await controller.Update(2, asset);
            Assert.That(result, Is.TypeOf<BadRequestResult>());
        }

        [Test]
        public async Task Delete_ExistingAsset_ReturnsOk()
        {
            using var context = GetDbContext();
            context.Assets.Add(new Asset { Id = 10, AssetNo = "F1" });
            await context.SaveChangesAsync();

            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var result = await controller.Delete(10);
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Assert.That(context.Assets.Count(), Is.EqualTo(0));
        }

        [Test]
        public async Task Delete_NonExistingAsset_ReturnsNotFound()
        {
            using var context = GetDbContext();
            var controller = new AssetsController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetsController>());
            var result = await controller.Delete(99);
            Assert.That(result, Is.TypeOf<NotFoundObjectResult>());
        }
    }
}
