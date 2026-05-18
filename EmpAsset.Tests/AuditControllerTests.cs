using System.Collections;
using System.Linq;
using EmpAsset.API.Controllers;
using EmpAsset.Core.DTOs;
using EmpAsset.Core.Models;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace EmpAsset.Tests
{
    [TestFixture]
    public class AuditControllerTests : TestBase
    {
        [Test]
        public async Task InitiateAudit_ValidRecord_ReturnsOk()
        {
            using var context = GetDbContext();
            context.Users.Add(new User { Id = 1, Email = "emp@test.com" });
            context.Assets.Add(new Asset { Id = 1, AssetNo = "A1" });
            await context.SaveChangesAsync();

            var controller = new AuditController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditController>());
            var audit = new AuditRecord { EmployeeId = 1, AssetId = 1 };
            
            var result = await controller.InitiateAudit(audit) as OkObjectResult;
            Assert.That(result, Is.Not.Null);
            Assert.That(context.Audits.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetPendingAudits_ReturnsOnlyPending()
        {
            using var context = GetDbContext();
            
            // Add dependencies for Include
            context.Users.Add(new User { Id = 801, Email = "auditee@test.com" });
            context.Assets.Add(new Asset { Id = 801, AssetNo = "AUD01" });
            context.Assets.Add(new Asset { Id = 802, AssetNo = "AUD02" });
            
            context.Audits.Add(new AuditRecord { EmployeeId = 801, AssetId = 801, Status = "Pending", AuditRequestDate = DateTime.UtcNow });
            context.Audits.Add(new AuditRecord { EmployeeId = 801, AssetId = 802, Status = "Verified", AuditRequestDate = DateTime.UtcNow });
            await context.SaveChangesAsync();

            var controller = new AuditController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditController>());
            var result = await controller.GetPendingAudits() as OkObjectResult;
            var audits = (IEnumerable<AuditRecord>)result.Value;
            Assert.That(audits.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task VerifyAudit_ValidUpdate_ReturnsOk()
        {
            using var context = GetDbContext();
            context.Audits.Add(new AuditRecord { Id = 1, Status = "Pending" });
            await context.SaveChangesAsync();

            var controller = new AuditController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditController>());
            var model = new AuditUpdateDto { Status = "Verified", Notes = "All Good" };
            
            var result = await controller.VerifyAudit(1, model);
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            
            var audit = await context.Audits.FindAsync(1);
            Assert.That(audit.Status, Is.EqualTo("Verified"));
            Assert.That(audit.Notes, Is.EqualTo("All Good"));
        }

        [Test]
        public async Task VerifyAudit_NonExisting_ReturnsNotFound()
        {
            using var context = GetDbContext();
            var controller = new AuditController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditController>());
            var result = await controller.VerifyAudit(99, new AuditUpdateDto { Status = "Verified" });
            Assert.That(result, Is.TypeOf<NotFoundObjectResult>());
        }

        [Test]
        public async Task InitiateAudit_SetsDefaultValues()
        {
            using var context = GetDbContext();
            context.Users.Add(new User { Id = 2, Email = "emp2@test.com" });
            context.Assets.Add(new Asset { Id = 3, AssetNo = "A3" });
            await context.SaveChangesAsync();

            var controller = new AuditController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditController>());
            var audit = new AuditRecord { EmployeeId = 2, AssetId = 3 };
            
            await controller.InitiateAudit(audit);
            var dbAudit = context.Audits.First();
            Assert.That(dbAudit.Status, Is.EqualTo("Pending"));
            // Assert.That(dbAudit.AuditRequestDate, Is.Not.Null);
        }

        [Test]
        public async Task GetAll_ReturnsPaginatedAudits()
        {
            using var context = GetDbContext();
            context.Users.Add(new User { Id = 1, Email = "emp@test.com" });
            context.Assets.Add(new Asset { Id = 1, AssetNo = "A1" });
            context.Audits.Add(new AuditRecord { EmployeeId = 1, AssetId = 1, Status = "Pending", AuditRequestDate = DateTime.UtcNow });
            await context.SaveChangesAsync();

            var controller = new AuditController(context,
                new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuditController>());
            var result = await controller.GetAll() as OkObjectResult;
            
            Assert.That(result, Is.Not.Null);
            var resultValue = result.Value;
            var auditsProp = resultValue.GetType().GetProperty("Audits");
            var auditsValue = auditsProp.GetValue(resultValue, null);
            var audits = ((IEnumerable)auditsValue).Cast<AuditRecord>();
            
            Assert.That(audits.Count(), Is.EqualTo(1));
        }
    }
}
