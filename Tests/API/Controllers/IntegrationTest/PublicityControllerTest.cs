using API.Controllers;
using Application.DTOs.Publicity;
using Application.Features.Publicity.Queries;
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
    public class FakePublicityStorageService : IStorageService
    {
        public bool ShouldThrow { get; set; }
        public string? LastBase64OrUrl { get; private set; }
        public string? LastFileName { get; private set; }

        public Task<string> UploadFileAsync(string base64OrUrl, string fileName)
        {
            if (ShouldThrow)
            {
                throw new HttpRequestException("Fallo simulado al subir imagen en PublicityRepository.");
            }

            LastBase64OrUrl = base64OrUrl;
            LastFileName = fileName;
            return Task.FromResult($"https://i.ibb.co/test/{fileName}.jpg");
        }
    }

    public class PublicityIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;
        public FakePublicityStorageService FakeStorage { get; } = new();

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            var dbName = $"PublicityIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(GetBusinessCategoriesQuery).Assembly));

            builder.Services.AddSingleton<IStorageService>(FakeStorage);
            builder.Services.AddScoped<IPublicityRepository, PublicityRepository>();

            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(PublicityController).Assembly);

            _app = builder.Build();
            _app.MapControllers();

            await _app.StartAsync();
            Client = _app.GetTestClient();
        }

        public async Task ResetAndSeedAsync(Action<ApplicationDbContext>? seed = null)
        {
            FakeStorage.ShouldThrow = false;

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

    public class PublicityControllerTest : IClassFixture<PublicityIntegrationFixture>
    {
        private readonly PublicityIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public PublicityControllerTest(PublicityIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region GET /api/publicity/categories

        [Fact]
        public async Task GetCategories_WhenDatabaseIsEmpty_ShouldReturnOk()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/publicity/categories");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<object>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
        }

        #endregion

        #region POST /api/publicity/register

        [Fact]
        public async Task Register_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new RegisterBusinessRequestDto();

            var response = await _client.PostAsJsonAsync("/api/publicity/register", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/publicity/list

        [Fact]
        public async Task GetPagedBusinesses_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/publicity/list?pageNumber=1&pageSize=10");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/publicity/update

        [Fact]
        public async Task Update_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new UpdateBusinessRequestDto();

            var response = await _client.PutAsJsonAsync("/api/publicity/update", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PATCH /api/publicity/toggle-state/{id}

        [Fact]
        public async Task ToggleState_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.PatchAsync("/api/publicity/toggle-state/999", null);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion

        #region DELETE /api/publicity/delete/{id}

        [Fact]
        public async Task Delete_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.DeleteAsync("/api/publicity/delete/999");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion

        #region GET /api/publicity/analytics

        [Fact]
        public async Task GetAnalytics_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/publicity/analytics");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/publicity/global-sponsors

        [Fact]
        public async Task GetGlobalSponsors_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/publicity/global-sponsors");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/publicity/by-place/{idPlace}

        [Fact]
        public async Task GetByPlace_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/publicity/by-place/1");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region POST /api/publicity/categories/register

        [Fact]
        public async Task RegisterCategory_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new RegisterBusinessCategoryRequestDto();

            var response = await _client.PostAsJsonAsync("/api/publicity/categories/register", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/publicity/categories/update

        [Fact]
        public async Task UpdateCategory_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new UpdateBusinessCategoryRequestDto();

            var response = await _client.PutAsJsonAsync("/api/publicity/categories/update", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/publicity/initial-data

        [Fact]
        public async Task GetInitialData_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/publicity/initial-data?pageNumber=1&pageSize=10");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion
    }
}