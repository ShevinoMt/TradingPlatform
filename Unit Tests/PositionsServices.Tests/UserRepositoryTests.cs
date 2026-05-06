using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Repositories.EF;
using Microsoft.EntityFrameworkCore;

namespace PositionsServices.Tests
{
    public class UserRepositoryTests
    {
        private static PositionsDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<PositionsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new PositionsDbContext(options);
        }

        [Fact]
        public async Task AddAsync_StoresUserAndCanBeRetrievedById()
        {
            using var ctx = CreateContext();
            var repo = new UserRepository(ctx);
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "andre",
                Email = "andre@andrecassar.com",
                CreatedAt = DateTime.UtcNow
            };

            await repo.AddAsync(user);

            var fetched = await repo.GetByIdAsync(user.Id);
            Assert.NotNull(fetched);
            Assert.Equal("andre", fetched!.Username);
        }

        [Fact]
        public async Task GetByUsernameAsync_ReturnsExistingUser()
        {
            using var ctx = CreateContext();
            var repo = new UserRepository(ctx);
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "peter",
                Email = "peter@andrecassar.com",
                CreatedAt = DateTime.UtcNow
            };
            await repo.AddAsync(user);

            var fetched = await repo.GetByUsernameAsync("peter");

            Assert.NotNull(fetched);
            Assert.Equal(user.Id, fetched!.Id);
        }

        [Fact]
        public async Task GetByUsernameAsync_ReturnsNullWhenMissing()
        {
            using var ctx = CreateContext();
            var repo = new UserRepository(ctx);

            var fetched = await repo.GetByUsernameAsync("nobody");

            Assert.Null(fetched);
        }
    }
}
