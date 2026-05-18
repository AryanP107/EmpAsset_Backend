using System.Security.Claims;
using System.Collections;
using System.Linq;
using EmpAsset.API.Controllers;
using EmpAsset.Core.DTOs;
using EmpAsset.Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace EmpAsset.Tests
{
    [TestFixture]
    public class RequestsControllerTests : TestBase
    {
        [Test]
        public async Task RequestBorrow_CreatesPendingRequest()
        {
            // Arrange
            using var context = GetDbContext();
            var controller = new RequestsController(context, new Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestsController>());
            
            context.Assets.Add(new Asset { Id = 100, AssetNo = "A100", Status = "Available" });
            await context.SaveChangesAsync();

            // Mocking User Identity
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, "5") };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };

            var model = new BorrowRequestDto { AssetId = 100 };

            // Act
            var result = await controller.RequestBorrow(model) as OkObjectResult;

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(context.BorrowingRequests.Count(), Is.EqualTo(1));
            var req = context.BorrowingRequests.First();
            Assert.That(req.EmployeeId, Is.EqualTo(5));
            Assert.That(req.Status, Is.EqualTo("Pending"));
        }

        [Test]
        public async Task RequestService_CreatesServiceRequest()
        {
            using var context = GetDbContext();
            
            context.Assets.Add(new Asset { Id = 2, AssetNo = "A2" });
            await context.SaveChangesAsync();

            var controller = new RequestsController(context, new Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestsController>());
            var claims = new List<Claim> { new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier", "1") };
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) } };

            var model = new ServiceRequestDto { AssetId = 2, IssueType = "Broke", Description = "Need fix" };
            var result = await controller.RequestService(model);
            
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Assert.That(context.ServiceRequests.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetMyBorrowRequests_ReturnsUserRequests()
        {
            using var context = GetDbContext();
            
            // Add User to match Id 1
            context.Users.Add(new User { Id = 1, Email = "user1@test.com" });
            
            // Add Asset dependency
            context.Assets.Add(new Asset { Id = 701, AssetNo = "REQ01" });
            context.Assets.Add(new Asset { Id = 702, AssetNo = "REQ02" });
            
            context.BorrowingRequests.Add(new BorrowingRequest { EmployeeId = 1, AssetId = 701, Status = "Pending", RequestDate = DateTime.UtcNow });
            context.BorrowingRequests.Add(new BorrowingRequest { EmployeeId = 2, AssetId = 702, Status = "Pending", RequestDate = DateTime.UtcNow });
            await context.SaveChangesAsync();

            var controller = new RequestsController(context, new Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestsController>());
            var claimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier";
            var claims = new List<Claim> { new Claim(claimType, "1") };
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) } };

            var result = await controller.GetMyBorrowRequests() as OkObjectResult;
            var requests = (IEnumerable<BorrowingRequest>)result.Value;
            Assert.That(requests.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetAllBorrowRequests_Admin_ReturnsAll()
        {
            using var context = GetDbContext();
            
            // Add Asset and Employee dependencies
            context.Users.Add(new User { Id = 711, Email = "e1@test.com" });
            context.Users.Add(new User { Id = 712, Email = "e2@test.com" });
            context.Assets.Add(new Asset { Id = 711, AssetNo = "A711" });
            context.Assets.Add(new Asset { Id = 712, AssetNo = "A712" });
            
            context.BorrowingRequests.Add(new BorrowingRequest { EmployeeId = 711, AssetId = 711, RequestDate = DateTime.UtcNow.AddMinutes(-5) });
            context.BorrowingRequests.Add(new BorrowingRequest { EmployeeId = 712, AssetId = 712, RequestDate = DateTime.UtcNow });
            await context.SaveChangesAsync();

            var controller = new RequestsController(context, new Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestsController>());
            var result = await controller.GetAllBorrowRequests() as OkObjectResult;
            Assert.That(result, Is.Not.Null);
            var resultValue = result.Value;
            var requestsProp = resultValue.GetType().GetProperty("Requests");
            var requestsValue = requestsProp.GetValue(resultValue, null);
            var requests = ((IEnumerable)requestsValue).Cast<BorrowingRequest>();
            Assert.That(requests.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task UpdateBorrowStatus_AdminApproval_UpdatesStatus()
        {
            using var context = GetDbContext();
            var request = new BorrowingRequest { Id = 1, Status = "Pending" };
            context.BorrowingRequests.Add(request);
            await context.SaveChangesAsync();

            var controller = new RequestsController(context, new Microsoft.Extensions.Logging.Abstractions.NullLogger<RequestsController>());
            // using "Approved" instead of "Accepted" or whatever is used.
            var result = await controller.UpdateBorrowStatus(1, "Approved");

            Assert.That(result, Is.TypeOf<OkObjectResult>());
            var updatedReq = await context.BorrowingRequests.FindAsync(1);
            Assert.That(updatedReq.Status, Is.EqualTo("Approved"));
        }
    }
}
