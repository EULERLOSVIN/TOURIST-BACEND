using API.Controllers;
using Application.DTOs.Places;
using Application.Features.Place.Queries;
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
    public class FakePlaceStorageService : IStorageService
    {
        public bool ShouldThrow { get; set; }
        public string? LastBase64OrUrl { get; private set; }
        public string? LastFileName { get; private set; }

        public Task<string> UploadFileAsync(string base64OrUrl, string fileName)
        {
            if (ShouldThrow)
            {
                throw new HttpRequestException("Fallo simulado al subir imagen en PlaceRepository.");
            }

            LastBase64OrUrl = base64OrUrl;
            LastFileName = fileName;
            return Task.FromResult($"https://i.ibb.co/test/{fileName}.jpg");
        }
    }

    public class PlacesIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;
        public FakePlaceStorageService FakeStorage { get; } = new();

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            var dbName = $"PlacesIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(GetPlacesCategoriesQuery).Assembly));

            builder.Services.AddSingleton<IStorageService>(FakeStorage);
            builder.Services.AddScoped<IPlaceRepository, PlaceRepository>();

            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(PlacesController).Assembly);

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

    public class PlacesControllerTest : IClassFixture<PlacesIntegrationFixture>
    {
        private readonly PlacesIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public PlacesControllerTest(PlacesIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region GET /api/places/categories

        [Fact]
        public async Task GetCategories_WhenDatabaseIsEmpty_ShouldReturnOk()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/places/categories");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<List<CategoryLookupDto>>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
        }

        #endregion

        #region POST /api/places/register

        [Fact]
        public async Task Register_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new RegisterPlaceRequestDto();

            var response = await _client.PostAsJsonAsync("/api/places/register", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/places/list

        [Fact]
        public async Task GetPagedPlaces_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/places/list?pageNumber=1&pageSize=10");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/places/tourist-list

        [Fact]
        public async Task GetTouristPagedPlaces_WhenQuerySent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/places/tourist-list?pageNumber=1&pageSize=10");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/places/update

        [Fact]
        public async Task Update_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new UpdatePlaceRequestDto();

            var response = await _client.PutAsJsonAsync("/api/places/update", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region DELETE /api/places/delete/{id}

        [Fact]
        public async Task Delete_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.DeleteAsync("/api/places/delete/999");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion

        #region POST /api/places/add-comment

        [Fact]
        public async Task AddComment_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new AddCommentRequestDto();

            var response = await _client.PostAsJsonAsync("/api/places/add-comment", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion
    }
}