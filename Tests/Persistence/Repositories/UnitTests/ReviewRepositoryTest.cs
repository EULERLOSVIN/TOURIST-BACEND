using Application.DTOs.Places;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;

namespace Tests.Persistence.Repositories.UnitTests
{
    public class ReviewRepositoryTest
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

        private async Task SeedBaseDataAsync(ApplicationDbContext context)
        {
            var place1 = new Place
            {
                IdPlace = 1,
                Name = "Cueva de las Lechuzas",
                Description = "Formación natural en Tingo María",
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

            var statePendiente = new CommentState { IdCommentState = 1, Name = "Pendiente" };
            var stateAprobado = new CommentState { IdCommentState = 2, Name = "Aprobado" };

            await context.Set<Place>().AddRangeAsync(place1, place2);
            await context.Set<CommentState>().AddRangeAsync(statePendiente, stateAprobado);
            await context.SaveChangesAsync();
        }

        #region GetPagedCommentsAsync

        [Fact]
        public async Task GetPagedCommentsAsync_WhenNoFiltersApplied_ShouldReturnAllCommentsOrderedByCreationDateDesc()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            var olderDate = new DateTime(2026, 9, 9, 10, 0, 0);
            var newerDate = new DateTime(2026, 9, 10, 15, 30, 0);

            context.Comments.AddRange(
                new Comment
                {
                    IdComment = 1,
                    IdPlace = 1,
                    NameUser = "Euler Martinez",
                    Qualification = 3,
                    Comment1 = "Buen recorrido",
                    CreationDate = olderDate,
                    IdCommentState = 1
                },
                new Comment
                {
                    IdComment = 2,
                    IdPlace = 2,
                    NameUser = "Felipe Garcia",
                    Qualification = 5,
                    Comment1 = "Excelente vista",
                    CreationDate = newerDate,
                    IdCommentState = 2
                }
            );
            await context.SaveChangesAsync();

            var filter = new CommentFilterRequestDto
            {
                SearchTerm = "",
                State = "",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedCommentsAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(1, result.TotalPages);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal("Felipe Garcia", result.Items[0].NameUser);
            Assert.Equal("Catarata Honolulu", result.Items[0].PlaceName);
            Assert.Equal("Aprobado", result.Items[0].StateName);
            Assert.Equal("Euler Martinez", result.Items[1].NameUser);
        }

        [Theory]
        [InlineData("pendiente", 1)]
        [InlineData("1", 1)]
        [InlineData("aprobado", 2)]
        [InlineData("2", 2)]
        public async Task GetPagedCommentsAsync_WhenFilteredByState_ShouldReturnCommentsWithMatchingState(
            string stateFilter,
            int expectedStateId)
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            context.Comments.AddRange(
                new Comment
                {
                    IdComment = 1,
                    IdPlace = 1,
                    NameUser = "Euler",
                    Qualification = 4,
                    Comment1 = "Comentario pendiente",
                    CreationDate = DateTime.UtcNow,
                    IdCommentState = 1
                },
                new Comment
                {
                    IdComment = 2,
                    IdPlace = 1,
                    NameUser = "Carlos",
                    Qualification = 5,
                    Comment1 = "Comentario aprobado",
                    CreationDate = DateTime.UtcNow,
                    IdCommentState = 2
                }
            );
            await context.SaveChangesAsync();

            var filter = new CommentFilterRequestDto
            {
                SearchTerm = "",
                State = stateFilter,
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedCommentsAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Single(result.Items);
            Assert.Equal(expectedStateId, result.Items[0].IdCommentState);
        }

        [Fact]
        public async Task GetPagedCommentsAsync_WhenSearchTermMatchesUserOrPlace_ShouldReturnMatchingComments()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            context.Comments.AddRange(
                new Comment
                {
                    IdComment = 1,
                    IdPlace = 2,
                    NameUser = "Rocio",
                    Qualification = 5,
                    Comment1 = "Hermosa caída de agua",
                    CreationDate = DateTime.UtcNow,
                    IdCommentState = 1
                },
                new Comment
                {
                    IdComment = 2,
                    IdPlace = 1,
                    NameUser = "Mateo",
                    Qualification = 4,
                    Comment1 = "Muy tranquilo",
                    CreationDate = DateTime.UtcNow,
                    IdCommentState = 1
                }
            );
            await context.SaveChangesAsync();

            var filter = new CommentFilterRequestDto
            {
                SearchTerm = "  honolulu  ",
                State = "",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedCommentsAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            var item = Assert.Single(result.Items);
            Assert.Equal("Rocio", item.NameUser);
            Assert.Equal("Catarata Honolulu", item.PlaceName);
        }

        [Fact]
        public async Task GetPagedCommentsAsync_WhenUserNameIsBlank_ShouldFallbackToAnonymousTourist()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            await context.Comments.AddAsync(new Comment
            {
                IdComment = 1,
                IdPlace = 1,
                NameUser = "   ",
                Qualification = 4,
                Comment1 = "Buen lugar",
                CreationDate = DateTime.UtcNow,
                IdCommentState = 1
            });
            await context.SaveChangesAsync();

            var filter = new CommentFilterRequestDto
            {
                SearchTerm = "",
                State = "",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedCommentsAsync(filter);

            // 3. ASSERT
            var item = Assert.Single(result.Items);
            Assert.Equal("Turista Anónimo", item.NameUser);
        }

        [Fact]
        public async Task GetPagedCommentsAsync_WhenPaginationIsApplied_ShouldReturnRequestedPageAndTotalPages()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            for (int i = 1; i <= 5; i++)
            {
                context.Comments.Add(new Comment
                {
                    IdComment = i,
                    IdPlace = 1,
                    NameUser = $"Usuario {i}",
                    Qualification = 5,
                    Comment1 = $"Comentario {i}",
                    CreationDate = new DateTime(2026, 9, i, 12, 0, 0),
                    IdCommentState = 1
                });
            }
            await context.SaveChangesAsync();

            var filter = new CommentFilterRequestDto
            {
                SearchTerm = "",
                State = "",
                PageNumber = 2,
                PageSize = 2
            };

            // 2. ACT
            var result = await repository.GetPagedCommentsAsync(filter);

            // 3. ASSERT
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(3, result.TotalPages);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal("Usuario 3", result.Items[0].NameUser);
            Assert.Equal("Usuario 2", result.Items[1].NameUser);
        }

        [Fact]
        public async Task GetPagedCommentsAsync_WhenNoCommentsMatchFilter_ShouldReturnEmptyPagedResult()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            var filter = new CommentFilterRequestDto
            {
                SearchTerm = "NoExiste",
                State = "Pendiente",
                PageNumber = 1,
                PageSize = 10
            };

            // 2. ACT
            var result = await repository.GetPagedCommentsAsync(filter);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(0, result.TotalItems);
            Assert.Equal(0, result.TotalPages);
            Assert.Empty(result.Items);
        }

        #endregion

        #region ApproveCommentAsync

        [Fact]
        public async Task ApproveCommentAsync_WhenCommentIsPending_ShouldMoveCommentToApprovedStateAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            var creationDate = new DateTime(2026, 9, 12, 9, 0, 0);
            var pendingComment = new Comment
            {
                IdComment = 10,
                IdPlace = 1,
                NameUser = "Valeria",
                Comment1 = "Increíble vista",
                Qualification = 5,
                CreationDate = creationDate,
                IdCommentState = 1
            };

            await context.Comments.AddAsync(pendingComment);
            await context.SaveChangesAsync();

            // 2. ACT
            var isApproved = await repository.ApproveCommentAsync(10);

            // 3. ASSERT
            Assert.True(isApproved);

            var pendingLeft = await context.Comments
                .FirstOrDefaultAsync(c => c.IdComment == 10 && c.IdCommentState == 1);
            Assert.Null(pendingLeft);

            var approvedComment = await context.Comments
                .FirstOrDefaultAsync(c => c.IdCommentState == 2 && c.NameUser == "Valeria");
            Assert.NotNull(approvedComment);
            Assert.Equal("Increíble vista", approvedComment.Comment1);
            Assert.Equal(5, approvedComment.Qualification);
            Assert.Equal(1, approvedComment.IdPlace);
            Assert.Equal(creationDate, approvedComment.CreationDate);
        }

        [Fact]
        public async Task ApproveCommentAsync_WhenCommentIsAlreadyApproved_ShouldReturnTrueWithoutDuplicating()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            await context.Comments.AddAsync(new Comment
            {
                IdComment = 20,
                IdPlace = 1,
                NameUser = "Diego",
                Comment1 = "Ya aprobado",
                Qualification = 4,
                CreationDate = DateTime.UtcNow,
                IdCommentState = 2
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var isApproved = await repository.ApproveCommentAsync(20);

            // 3. ASSERT
            Assert.True(isApproved);
            var allComments = await context.Comments.ToListAsync();
            Assert.Single(allComments);
            Assert.Equal(2, allComments[0].IdCommentState);
        }

        [Fact]
        public async Task ApproveCommentAsync_WhenCommentDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ReviewRepository(context);

            // 2. ACT
            var isApproved = await repository.ApproveCommentAsync(999);

            // 3. ASSERT
            Assert.False(isApproved);
        }

        #endregion

        #region RejectCommentAsync

        [Fact]
        public async Task RejectCommentAsync_WhenCommentExists_ShouldRemoveItFromDatabaseAndReturnTrue()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedBaseDataAsync(context);
            var repository = new ReviewRepository(context);

            await context.Comments.AddAsync(new Comment
            {
                IdComment = 5,
                IdPlace = 1,
                NameUser = "Pedro",
                Comment1 = "Contenido no apropiado",
                Qualification = 1,
                CreationDate = DateTime.UtcNow,
                IdCommentState = 1
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var isRejected = await repository.RejectCommentAsync(5);

            // 3. ASSERT
            Assert.True(isRejected);
            var deletedComment = await context.Comments.FirstOrDefaultAsync(c => c.IdComment == 5);
            Assert.Null(deletedComment);
        }

        [Fact]
        public async Task RejectCommentAsync_WhenCommentDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ReviewRepository(context);

            // 2. ACT
            var isRejected = await repository.RejectCommentAsync(999);

            // 3. ASSERT
            Assert.False(isRejected);
        }

        #endregion
    }
}