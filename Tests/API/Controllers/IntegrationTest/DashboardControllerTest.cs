using API.Controllers;
using Application.DTOs.Dashboard;
using Application.Features.Dashboard.Queries;
using Application.Interfaces;
using Application.Wrappers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tests.API.Controllers.IntegrationTest
{
    public class DashboardIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            var dbName = $"DashboardIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(GetDashboardMetricsQuery).Assembly));

            builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();

            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(DashboardController).Assembly);

            _app = builder.Build();
            _app.MapControllers();

            await _app.StartAsync();
            Client = _app.GetTestClient();
        }

        public async Task ResetAndSeedAsync(Action<ApplicationDbContext>? seed = null)
        {
            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            if (seed != null)
            {
                seed(context);
                await context.SaveChangesAsync();
            }
        }

        public async Task DisposeAsync()
        {
            Client?.Dispose();
            if (_app != null)
            {
                await _app.DisposeAsync();
            }
        }
    }

    public class DashboardControllerTest : IClassFixture<DashboardIntegrationFixture>
    {
        private readonly DashboardIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public DashboardControllerTest(DashboardIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region GET /api/dashboard/metrics

        [Fact]
        public async Task GetMetrics_WhenDatabaseIsEmpty_ShouldReturnOkWithZeroMetrics()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/dashboard/metrics");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<Result<DashboardMetricsDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.NotNull(body.Value);
            Assert.Equal(0, body.Value.TotalPlaces);
            Assert.Equal(0, body.Value.TotalWorkers);
            Assert.Equal(0, body.Value.TotalApprovedReviews);
            Assert.Equal(0, body.Value.TotalPendingReviews);
        }

        [Fact]
        public async Task GetMetrics_WhenDataExists_ShouldReturnOkWithAggregatedMetrics()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync(context =>
            {
                context.Set<Place>().AddRange(
                    new Place { IdPlace = 1, Name = "Cueva de las Lechuzas", Description = "Cueva natural", Ubication = "Tingo María", DestinationState = "Abierto" },
                    new Place { IdPlace = 2, Name = "La Bella Durmiente", Description = "Cordillera", Ubication = "Tingo María", DestinationState = "Abierto" }
                );

                context.Set<CommentState>().AddRange(
                    new CommentState { IdCommentState = 1, Name = "Pendiente" },
                    new CommentState { IdCommentState = 2, Name = "Aprobado" }
                );

                context.Set<Comment>().AddRange(
                    new Comment { IdComment = 1, IdPlace = 1, IdCommentState = 2, NameUser = "Ana", Comment1 = "Excelente", Qualification = 5, CreationDate = DateTime.UtcNow },
                    new Comment { IdComment = 2, IdPlace = 1, IdCommentState = 1, NameUser = "Luis", Comment1 = "Regular", Qualification = 3, CreationDate = DateTime.UtcNow }
                );
            });

            // 2. ACT
            var response = await _client.GetAsync("/api/dashboard/metrics");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<Result<DashboardMetricsDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal(2, body.Value.TotalPlaces);
            Assert.Equal(1, body.Value.TotalApprovedReviews);
            Assert.Equal(1, body.Value.TotalPendingReviews);
        }

        [Fact]
        public async Task GetMetrics_WhenCalledMultipleTimes_ShouldRemainConsistent()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync(context =>
            {
                context.Set<Place>().Add(new Place
                {
                    IdPlace = 1,
                    Name = "Velo de la Novia",
                    Description = "Cascada",
                    Ubication = "Huánuco",
                    DestinationState = "Abierto"
                });
            });

            // 2. ACT
            var firstResponse = await _client.GetAsync("/api/dashboard/metrics");
            var secondResponse = await _client.GetAsync("/api/dashboard/metrics");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

            var firstBody = await firstResponse.Content.ReadFromJsonAsync<Result<DashboardMetricsDto>>(_jsonOptions);
            var secondBody = await secondResponse.Content.ReadFromJsonAsync<Result<DashboardMetricsDto>>(_jsonOptions);

            Assert.Equal(firstBody!.Value.TotalPlaces, secondBody!.Value.TotalPlaces);
            Assert.Equal(1, secondBody.Value.TotalPlaces);
        }

        #endregion
    }
}