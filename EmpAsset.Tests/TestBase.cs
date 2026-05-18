using EmpAsset.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EmpAsset.Tests
{
    public class TestBase
    {
        protected ApplicationDbContext GetDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }
    }
}