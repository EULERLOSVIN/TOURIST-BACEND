using API.Controllers;
using Application.DTOs.Places;
using Application.Features.Review.Queries;
using Application.Interfaces;
using Application.Wrappers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Context;
using Persistence.Repositories;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tests.API.Controllers.IntegrationTest
{
    public class ReviewIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            var dbName = $"ReviewIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(GetPagedCommentsQuery).Assembly));

            builder.Services.AddScoped<IReviewRepository, ReviewRepository>();

            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(ReviewController).Assembly);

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

    public class ReviewControllerTest : IClassFixture<ReviewIntegrationFixture>
    {
        private readonly ReviewIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ReviewControllerTest(ReviewIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region GET /api/review/list

        [Fact]
        public async Task GetPagedComments_WhenDatabaseIsEmpty_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/review/list?pageNumber=1&pageSize=10");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetPagedComments_WithSearchAndStateFilter_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/review/list?searchTerm=alejandro&state=Pendiente&pageNumber=1&pageSize=10");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/review/approve/{id}

        [Fact]
        public async Task Approve_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.PutAsync("/api/review/approve/999", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion

        #region DELETE /api/review/reject/{id}

        [Fact]
        public async Task Reject_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.DeleteAsync("/api/review/reject/999");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion
    }
}