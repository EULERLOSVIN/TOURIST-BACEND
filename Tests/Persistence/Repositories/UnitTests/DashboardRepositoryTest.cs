using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;

namespace Tests.Persistence.Repositories.UnitTests
{
    public class DashboardRepositoryTest
    {
        private ApplicationDbContext GetInMemoryContext()
        {
            var serviceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .UseInternalServiceProvider(serviceProvider)
                .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            return new ApplicationDbContext(options);
        }

        #region GetDashboardMetricsAsync

        [Fact]
        public async Task GetDashboardMetricsAsync_WhenDatabaseIsEmpty_ShouldReturnZeroMetricsAndEmptyLists()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new DashboardRepository(context);

            // 2. ACT
            var result = await repository.GetDashboardMetricsAsync();

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(0, result.TotalPlaces);
            Assert.Equal(0, result.TotalWorkers);
            Assert.Equal(0, result.TotalApprovedReviews);
            Assert.Equal(0, result.TotalPendingReviews);
            Assert.Empty(result.ChartData);
            Assert.Empty(result.PendingReviews);
        }

        [Fact]
        public async Task GetDashboardMetricsAsync_WhenDataExists_ShouldCalculateKpisAndIncludeBothPendingAndApprovedInChart()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new DashboardRepository(context);

            var place1 = new Place
            {
                IdPlace = 1,
                Name = "Cueva de las Lechuzas",
                Description = "Atractivo natural en Tingo María",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público"
            };
            var place2 = new Place
            {
                IdPlace = 2,
                Name = "Catarata Honolulu",
                Description = "Caída de agua cristalina",
                Ubication = "Leoncio Prado",
                DestinationState = "Abierto al Público"
            };

            await context.Set<Place>().AddRangeAsync(place1, place2);

            await context.Set<Account>().AddRangeAsync(
                new Account
                {
                    Dni = "12345678",
                    Email = "admin@tingogo.pe",
                    Name = "Admin Principal",
                    PasswordHash = "hash_admin",
                    IdRole = 1
                },
                new Account
                {
                    Dni = "87654321",
                    Email = "soporte@tingogo.pe",
                    Name = "Soporte Técnico",
                    PasswordHash = "hash_soporte",
                    IdRole = 2
                },
                new Account
                {
                    Dni = "11223344",
                    Email = "turista@tingogo.pe",
                    Name = "Turista Demo",
                    PasswordHash = "hash_turista",
                    IdRole = 3 // Otro rol que no cuenta como trabajador/admin
                }
            );

            await context.Set<CommentState>().AddRangeAsync(
                new CommentState { IdCommentState = 1, Name = "Pendiente" },
                new CommentState { IdCommentState = 2, Name = "Aprobado" }
            );

            // Place1 tiene 2 reseñas (1 aprobada, 1 pendiente); Place2 tiene 1 reseña (aprobada)
            await context.Set<Comment>().AddRangeAsync(
                new Comment
                {
                    IdComment = 1,
                    IdPlace = 1,
                    NameUser = "Carlos",
                    Qualification = 5,
                    Comment1 = "Aprobada en cueva",
                    CreationDate = new DateTime(2026, 12, 10, 10, 0, 0),
                    IdCommentState = 2
                },
                new Comment
                {
                    IdComment = 2,
                    IdPlace = 1,
                    NameUser = "Lucía",
                    Qualification = 4,
                    Comment1 = "Pendiente en cueva",
                    CreationDate = new DateTime(2026, 12, 11, 10, 0, 0),
                    IdCommentState = 1
                },
                new Comment
                {
                    IdComment = 3,
                    IdPlace = 2,
                    NameUser = "Mateo",
                    Qualification = 5,
                    Comment1 = "Aprobada en catarata",
                    CreationDate = new DateTime(2026, 12, 12, 10, 0, 0),
                    IdCommentState = 2
                }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetDashboardMetricsAsync();

            // 3. ASSERT
            Assert.Equal(2, result.TotalPlaces);
            Assert.Equal(2, result.TotalWorkers);
            Assert.Equal(2, result.TotalApprovedReviews);
            Assert.Equal(1, result.TotalPendingReviews);

            Assert.Equal(2, result.ChartData.Count);
            Assert.Equal("Cueva de las Lechuzas", result.ChartData[0].PlaceName);
            Assert.Equal(2, result.ChartData[0].ReviewCount);
            Assert.Equal("Catarata Honolulu", result.ChartData[1].PlaceName);
            Assert.Equal(1, result.ChartData[1].ReviewCount);

            var pending = Assert.Single(result.PendingReviews);
            Assert.Equal("Lucía", pending.NameUser);
            Assert.Equal("Cueva de las Lechuzas", pending.PlaceName);
            Assert.Equal("Pendiente", pending.StateName);
            Assert.Equal(1, pending.IdCommentState);
        }

        [Fact]
        public async Task GetDashboardMetricsAsync_WhenMoreThanSevenPlacesHaveReviews_ShouldLimitChartDataToTopSevenOrderedDesc()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new DashboardRepository(context);

            var state = new CommentState { IdCommentState = 2, Name = "Aprobado" };
            await context.Set<CommentState>().AddAsync(state);

            int commentId = 1;
            for (int p = 1; p <= 8; p++)
            {
                await context.Set<Place>().AddAsync(new Place
                {
                    IdPlace = p,
                    Name = $"Atractivo {p}",
                    Description = "Descripción",
                    Ubication = "Tingo María",
                    DestinationState = "Abierto al Público"
                });

                // Atractivo 8 tendrá 8 reseñas, Atractivo 7 tendrá 7, ..., Atractivo 1 tendrá 1
                for (int r = 0; r < p; r++)
                {
                    await context.Set<Comment>().AddAsync(new Comment
                    {
                        IdComment = commentId++,
                        IdPlace = p,
                        NameUser = $"Turista {commentId}",
                        Qualification = 5,
                        Comment1 = "Muy bueno",
                        CreationDate = DateTime.UtcNow,
                        IdCommentState = 2
                    });
                }
            }
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetDashboardMetricsAsync();

            // 3. ASSERT
            Assert.Equal(7, result.ChartData.Count);
            Assert.Equal("Atractivo 8", result.ChartData[0].PlaceName);
            Assert.Equal(8, result.ChartData[0].ReviewCount);
            Assert.Equal("Atractivo 2", result.ChartData[6].PlaceName);
            Assert.Equal(2, result.ChartData[6].ReviewCount);
            Assert.DoesNotContain(result.ChartData, x => x.PlaceName == "Atractivo 1");
        }

        [Fact]
        public async Task GetDashboardMetricsAsync_WhenMoreThanFivePendingReviewsExist_ShouldReturnLatestFiveWithAnonymousFallback()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new DashboardRepository(context);

            await context.Set<Place>().AddAsync(new Place
            {
                IdPlace = 1,
                Name = "Mirador Jacintillo",
                Description = "Mirador natural",
                Ubication = "Tingo María",
                DestinationState = "Abierto al Público"
            });
            await context.Set<CommentState>().AddAsync(new CommentState { IdCommentState = 1, Name = "Pendiente" });

            for (int i = 1; i <= 7; i++)
            {
                await context.Set<Comment>().AddAsync(new Comment
                {
                    IdComment = i,
                    IdPlace = 1,
                    NameUser = i == 7 ? "   " : $"Usuario {i}",
                    Qualification = 4,
                    Comment1 = $"Comentario pendiente {i}",
                    CreationDate = new DateTime(2026, 12, i, 12, 0, 0),
                    IdCommentState = 1
                });
            }
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetDashboardMetricsAsync();

            // 3. ASSERT
            Assert.Equal(7, result.TotalPendingReviews);
            Assert.Equal(5, result.PendingReviews.Count);

            // Orden descendente por CreationDate: días 7, 6, 5, 4, 3
            Assert.Equal("Turista Anónimo", result.PendingReviews[0].NameUser);
            Assert.Equal("Usuario 6", result.PendingReviews[1].NameUser);
            Assert.Equal("Usuario 3", result.PendingReviews[4].NameUser);
        }

        #endregion
    }
}