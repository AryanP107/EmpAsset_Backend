using EmpAsset.API.Controllers;
using EmpAsset.Core.DTOs;
using EmpAsset.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;

namespace EmpAsset.Tests
{
    [TestFixture]
    public class AuthControllerTests : TestBase
    {
        private Mock<IConfiguration> _mockConfig;

        [SetUp]
        public void Setup()
        {
            _mockConfig = new Mock<IConfiguration>();
            // Setup default JWT config for tests
            var mockSection = new Mock<IConfigurationSection>();
            mockSection.Setup(s => s["Key"]).Returns("SUPER_SECRET_KEY_FOR_TESTING_PURPOSES_ONLY_12345");
            mockSection.Setup(s => s["DurationInMinutes"]).Returns("60");
            _mockConfig.Setup(c => c.GetSection("JwtSettings")).Returns(mockSection.Object);
        }

        [Test]
        public async Task Register_ValidUser_ReturnsOkResult()
        {
            // Arrange
            using var context = GetDbContext();
            var controller = new AuthController(context, _mockConfig.Object, new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthController>());
            var request = new RegisterRequest
            {
                FullName = "Test User",
                Email = "test@example.com",
                Password = "Password123",
                ContactNumber = "1234567890"
            };

            // Act
            var result = await controller.Register(request);

            // Assert
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Assert.That(context.Users.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task Login_ExistingUser_ReturnsTokenInOkResult()
        {
            // Arrange
            using var context = GetDbContext();
            var user = new User { FullName = "John", Email = "john@test.com", PasswordHash = "Secret123", Role = "Admin" };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var controller = new AuthController(context, _mockConfig.Object, new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthController>());
            var request = new LoginRequest { Email = "john@test.com", Password = "Secret123" };

            // Act
            var result = await controller.Login(request) as OkObjectResult;

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Value, Is.Not.Null);
            
            // Fix: Use reflection to avoid anonymous type crossing assembly boundary issue
            var tokenProp = result.Value.GetType().GetProperty("token");
            var tokenValue = tokenProp?.GetValue(result.Value, null);
            Assert.That(tokenValue, Is.Not.Null);
        }

        [Test]
        public async Task Login_InvalidCredentials_ReturnsUnauthorized()
        {
            // Arrange
            using var context = GetDbContext();
            var user = new User { FullName = "John", Email = "john@test.com", PasswordHash = "Secret123", Role = "Admin" };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var controller = new AuthController(context, _mockConfig.Object, new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthController>());
            var request = new LoginRequest { Email = "john@test.com", Password = "WrongPassword" };

            // Act
            var result = await controller.Login(request);

            // Assert
            Assert.That(result, Is.TypeOf<UnauthorizedObjectResult>());
        }

        [Test]
        public async Task Register_DuplicateEmail_ReturnsBadRequest()
        {
            // Arrange
            using var context = GetDbContext();
            context.Users.Add(new User { Email = "test@example.com", FullName = "Existing", PasswordHash = "123" });
            await context.SaveChangesAsync();

            var controller = new AuthController(context, _mockConfig.Object, new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthController>());
            var request = new RegisterRequest { Email = "test@example.com", FullName = "New", Password = "123" };

            // Act
            var result = await controller.Register(request);

            // Assert
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task Login_NonExistentUser_ReturnsUnauthorized()
        {
            // Arrange
            using var context = GetDbContext();
            var controller = new AuthController(context, _mockConfig.Object, new Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthController>());
            var request = new LoginRequest { Email = "ghost@test.com", Password = "any" };

            // Act
            var result = await controller.Login(request);

            // Assert
            Assert.That(result, Is.TypeOf<UnauthorizedObjectResult>());
        }
    }
}
