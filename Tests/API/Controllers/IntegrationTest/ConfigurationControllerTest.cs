using API.Controllers;
using Application.DTOs.Configuration;
using Application.Features.Configuration.Commands;
using Application.Features.Configuration.Queries;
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
    public class FakeStorageService : IStorageService
    {
        public bool ShouldThrow { get; set; }
        public string? LastBase64OrUrl { get; private set; }
        public string? LastFolderOrName { get; private set; }

        public Task<string> UploadFileAsync(string base64OrUrl, string fileName)
        {
            if (ShouldThrow)
            {
                throw new HttpRequestException("Fallo simulado al subir imagen a ImgBB.");
            }

            LastBase64OrUrl = base64OrUrl;
            LastFolderOrName = fileName;
            return Task.FromResult($"https://i.ibb.co/test/{fileName}.jpg");
        }
    }

    public class ConfigurationIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;
        public FakeStorageService FakeStorage { get; } = new();

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            var dbName = $"ConfigurationIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(GetSystemConfigQuery).Assembly));

            builder.Services.AddSingleton<IStorageService>(FakeStorage);
            builder.Services.AddScoped<IConfigurationRepository, ConfigurationRepository>();

            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(ConfigurationController).Assembly);

            _app = builder.Build();
            _app.MapControllers();

            await _app.StartAsync();
            Client = _app.GetTestClient();
        }

        public async Task ResetAndSeedAsync(SystemConfig? existingConfig = null)
        {
            FakeStorage.ShouldThrow = false;

            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            if (existingConfig != null)
            {
                await context.Set<SystemConfig>().AddAsync(existingConfig);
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

    public class ConfigurationControllerTest : IClassFixture<ConfigurationIntegrationFixture>
    {
        private readonly ConfigurationIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ConfigurationControllerTest(ConfigurationIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region GET /api/configuration

        [Fact]
        public async Task GetConfig_WhenDatabaseIsEmpty_ShouldReturnOkWithDefaultTingoMariaConfig()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/configuration");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<SystemConfigDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal(0, body.Value.IdSystemConfig);
            Assert.Equal("Descubre la magia de Tingo María", body.Value.TitleMain);
            Assert.Equal("Explora cataratas misteriosas, cuevas ancestrales y vive la aventura en la selva peruana.", body.Value.Subtitle);
        }

        [Fact]
        public async Task GetConfig_WhenConfigExistsInDatabase_ShouldReturnOkWithSavedValues()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "TingoGo Selva",
                Subtitle = "La Bella Durmiente y Cueva de las Lechuzas",
                UrlImageMain = "https://i.ibb.co/test/hero.jpg",
                UrlLoginImage = "https://i.ibb.co/test/login.jpg"
            });

            // 2. ACT
            var response = await _client.GetAsync("/api/configuration");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<SystemConfigDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal(1, body.Value.IdSystemConfig);
            Assert.Equal("TingoGo Selva", body.Value.TitleMain);
            Assert.Equal("https://i.ibb.co/test/hero.jpg", body.Value.UrlImageMain);
            Assert.Equal("https://i.ibb.co/test/login.jpg", body.Value.UrlLoginImage);
        }

        [Fact]
        public async Task GetConfig_WhenCalledTwiceAfterSavingHero_ShouldReflectUpdatedConfig()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var saveDto = new SaveHeroConfigDto
            {
                TitleMain = "Portada Actualizada",
                Subtitle = "Subtítulo Actualizado",
                ImageMainBase64OrUrl = "https://i.ibb.co/test/portada-nueva.jpg"
            };
            await _client.PostAsJsonAsync("/api/configuration/save-hero", saveDto);

            // 2. ACT
            var response = await _client.GetAsync("/api/configuration");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<SystemConfigDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal("Portada Actualizada", body.Value.TitleMain);
            Assert.Equal("https://i.ibb.co/test/portada-nueva.jpg", body.Value.UrlImageMain);
        }

        #endregion

        #region POST /api/configuration/save-hero

        [Fact]
        public async Task SaveHero_WhenBase64ProvidedOnEmptyTable_ShouldUploadImagePersistAndReturnOk()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var requestDto = new SaveHeroConfigDto
            {
                TitleMain = "Cataratas de Tingo María",
                Subtitle = "Aventura en Huánuco",
                ImageMainBase64OrUrl = "data:image/png;base64,iVBORw0KGgo="
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/configuration/save-hero", requestDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal("tingogo_hero_banner", _fixture.FakeStorage.LastFolderOrName);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await context.Set<SystemConfig>().FirstOrDefaultAsync();
            Assert.NotNull(saved);
            Assert.Equal("https://i.ibb.co/test/tingogo_hero_banner.jpg", saved!.UrlImageMain);
        }

        [Fact]
        public async Task SaveHero_WhenHttpUrlProvidedOnExistingConfig_ShouldUpdateWithoutUploading()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Inicial",
                Subtitle = "Inicial",
                UrlImageMain = "https://i.ibb.co/test/vieja.jpg",
                UrlLoginImage = "https://i.ibb.co/test/login-intacto.jpg"
            });

            var requestDto = new SaveHeroConfigDto
            {
                TitleMain = "Nuevo Título",
                Subtitle = "Nuevo Subtítulo",
                ImageMainBase64OrUrl = "https://i.ibb.co/test/ya-subida.jpg"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/configuration/save-hero", requestDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var updated = await context.Set<SystemConfig>().FirstAsync();
            Assert.Equal("Nuevo Título", updated.TitleMain);
            Assert.Equal("https://i.ibb.co/test/ya-subida.jpg", updated.UrlImageMain);
            Assert.Equal("https://i.ibb.co/test/login-intacto.jpg", updated.UrlLoginImage);
        }

        [Fact]
        public async Task SaveHero_WhenStorageServiceThrowsException_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            _fixture.FakeStorage.ShouldThrow = true;

            var requestDto = new SaveHeroConfigDto
            {
                TitleMain = "Portada",
                Subtitle = "Subtítulo",
                ImageMainBase64OrUrl = "base64_fallido"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/configuration/save-hero", requestDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
            Assert.Contains("Fallo simulado al subir imagen a ImgBB", body.ErrorMessage);
        }

        #endregion

        #region POST /api/configuration/save-login-bg

        [Fact]
        public async Task SaveLoginBg_WhenBase64ProvidedOnEmptyTable_ShouldUploadImageWithDefaultTextsAndReturnOk()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var requestDto = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = "base64_login_imagen"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/configuration/save-login-bg", requestDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal("tingogo_login_bg", _fixture.FakeStorage.LastFolderOrName);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await context.Set<SystemConfig>().FirstOrDefaultAsync();
            Assert.NotNull(saved);
            Assert.Equal("Descubre la magia de Tingo María", saved!.TitleMain);
            Assert.Equal("https://i.ibb.co/test/tingogo_login_bg.jpg", saved.UrlLoginImage);
        }

        [Fact]
        public async Task SaveLoginBg_WhenHttpUrlProvidedOnExistingConfig_ShouldUpdateLoginImageOnly()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync(new SystemConfig
            {
                IdSystemConfig = 1,
                TitleMain = "Título Hero",
                Subtitle = "Subtítulo Hero",
                UrlImageMain = "https://i.ibb.co/test/hero-fijo.jpg",
                UrlLoginImage = "https://i.ibb.co/test/login-anterior.jpg"
            });

            var requestDto = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = "https://i.ibb.co/test/login-nuevo.jpg"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/configuration/save-login-bg", requestDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var updated = await context.Set<SystemConfig>().FirstAsync();
            Assert.Equal("https://i.ibb.co/test/login-nuevo.jpg", updated.UrlLoginImage);
            Assert.Equal("https://i.ibb.co/test/hero-fijo.jpg", updated.UrlImageMain);
            Assert.Equal("Título Hero", updated.TitleMain);
        }

        [Fact]
        public async Task SaveLoginBg_WhenStorageServiceThrowsException_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            _fixture.FakeStorage.ShouldThrow = true;

            var requestDto = new SaveLoginBgConfigDto
            {
                ImageLoginBase64OrUrl = "base64_login_error"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/configuration/save-login-bg", requestDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
            Assert.Contains("Fallo simulado al subir imagen a ImgBB", body.ErrorMessage);
        }

        #endregion
    }
}