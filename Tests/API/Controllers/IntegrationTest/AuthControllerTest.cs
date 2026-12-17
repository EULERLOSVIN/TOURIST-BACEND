using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using API.Controllers;
using Application.DTOs.Authentication;
using Application.Features.Authentication.Commands;
using Application.Interfaces;
using Application.Wrappers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;

namespace Tests.API.Controllers.IntegrationTest
{
    public class AuthIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            // 1. Configuración JWT real en memoria para AuthenticationRepository
            var jwtSettings = new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "ClaveSecretaSuperSeguraParaPruebasIntegracionJWT2026!",
                ["Jwt:Issuer"] = "TingoGoApi",
                ["Jwt:Audience"] = "TingoGoClient"
            };
            builder.Configuration.AddInMemoryCollection(jwtSettings);

            // 2. Base de datos EF Core InMemory real
            var dbName = $"AuthIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            // 3. MediatR real (escanea Application donde viven tus Commands/Queries y Handlers)
            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(LoginCommand).Assembly));

            // 4. Repositorio real
            builder.Services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();

            // 5. Controladores reales de la API
            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(AuthController).Assembly);

            _app = builder.Build();
            _app.MapControllers();

            await _app.StartAsync();
            Client = _app.GetTestClient();
        }

        public async Task ResetAndSeedAsync()
        {
            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            await context.Set<Role>().AddRangeAsync(
                new Role { IdRole = 1, Name = "Super Admin" },
                new Role { IdRole = 2, Name = "Editor de Contenido" },
                new Role { IdRole = 3, Name = "Soporte Técnico" }
            );

            await context.Set<AccountState>().AddRangeAsync(
                new AccountState { IdAccountState = 1, Name = "Activo" },
                new AccountState { IdAccountState = 2, Name = "Inactivo" }
            );

            await context.Accounts.AddRangeAsync(
                new Account
                {
                    IdAccount = 1,
                    Dni = "71234567",
                    Name = "Admin Principal",
                    Email = "admin@tingogo.pe",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                    RegistrationDate = new DateTime(2026, 12, 1, 10, 0, 0),
                    IdRole = 1,
                    IdAccountState = 1
                },
                new Account
                {
                    IdAccount = 2,
                    Dni = "72345678",
                    Name = "Editor Inactivo",
                    Email = "inactivo@tingogo.pe",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                    RegistrationDate = new DateTime(2026, 12, 2, 10, 0, 0),
                    IdRole = 2,
                    IdAccountState = 2
                },
                new Account
                {
                    IdAccount = 3,
                    Dni = "73456789",
                    Name = "Soporte Activo",
                    Email = "soporte@tingogo.pe",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
                    RegistrationDate = new DateTime(2026, 12, 3, 10, 0, 0),
                    IdRole = 3,
                    IdAccountState = 1
                }
            );

            await context.SaveChangesAsync();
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

    public class AuthControllerTest : IClassFixture<AuthIntegrationFixture>
    {
        private readonly AuthIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public AuthControllerTest(AuthIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region POST /api/auth/login

        [Fact]
        public async Task Login_WhenCredentialsAreValid_ShouldReturnOkWithJwtToken()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var request = new LoginRequestDto
            {
                Email = "admin@tingogo.pe",
                Password = "Password123!"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/auth/login", request);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<LoginResponseDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.False(string.IsNullOrWhiteSpace(body.Value.Token));
            Assert.Equal("Admin Principal", body.Value.Name);
            Assert.Equal("Super Admin", body.Value.Role);
        }

        [Fact]
        public async Task Login_WhenPasswordIsWrong_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var request = new LoginRequestDto
            {
                Email = "admin@tingogo.pe",
                Password = "ClaveIncorrecta!"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/auth/login", request);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<LoginResponseDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
            Assert.Equal("El correo electrónico o la contraseña son incorrectos.", body.ErrorMessage);
        }

        [Fact]
        public async Task Login_WhenAccountIsInactive_ShouldReturnBadRequestWithInactiveMessage()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var request = new LoginRequestDto
            {
                Email = "inactivo@tingogo.pe",
                Password = "Password123!"
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/auth/login", request);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<LoginResponseDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
            Assert.Equal("Esta cuenta se encuentra inactiva.", body.ErrorMessage);
        }

        #endregion

        #region POST /api/auth/logout

        [Fact]
        public async Task Logout_WhenBearerTokenIsProvided_ShouldReturnOk()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-de-prueba-jwt");

            // 2. ACT
            var response = await _client.SendAsync(request);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.True(body.Value);
        }

        [Fact]
        public async Task Logout_WhenAuthorizationHeaderIsMissing_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");

            // 2. ACT
            var response = await _client.SendAsync(request);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Logout_WhenAuthorizationHeaderIsNotBearer_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", "dXNlcjpwYXNz");

            // 2. ACT
            var response = await _client.SendAsync(request);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region POST /api/auth/register

        [Fact]
        public async Task Register_WhenDataIsValid_ShouldPersistAccountAndReturnOk()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var registerDto = new RegisterRequestDto
            {
                Dni = "79876543",
                Name = "Nuevo Trabajador",
                Email = "nuevo@tingogo.pe",
                Password = "Password123!",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/auth/register", registerDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await context.Accounts.FirstOrDefaultAsync(a => a.Email == "nuevo@tingogo.pe");
            Assert.NotNull(saved);
            Assert.True(BCrypt.Net.BCrypt.Verify("Password123!", saved!.PasswordHash));
        }

        [Fact]
        public async Task Register_WhenEmailAlreadyExists_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var registerDto = new RegisterRequestDto
            {
                Dni = "70001111",
                Name = "Duplicado Email",
                Email = "admin@tingogo.pe",
                Password = "Password123!",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/auth/register", registerDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        [Fact]
        public async Task Register_WhenDniAlreadyExists_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var registerDto = new RegisterRequestDto
            {
                Dni = "71234567",
                Name = "Duplicado DNI",
                Email = "otro@tingogo.pe",
                Password = "Password123!",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var response = await _client.PostAsJsonAsync("/api/auth/register", registerDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion

        #region PUT /api/auth/update

        [Fact]
        public async Task Update_WhenAccountExistsAndDataIsValid_ShouldUpdateDatabaseAndReturnOk()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var updateDto = new UpdateUserRequestDto
            {
                IdAccount = 3,
                Dni = "73456789",
                Name = "Soporte Actualizado",
                Email = "soporte.nuevo@tingogo.pe",
                IdRole = 2,
                IdAccountState = 1
            };

            // 2. ACT
            var response = await _client.PutAsJsonAsync("/api/auth/update", updateDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var updated = await context.Accounts.FirstAsync(a => a.IdAccount == 3);
            Assert.Equal("Soporte Actualizado", updated.Name);
            Assert.Equal("soporte.nuevo@tingogo.pe", updated.Email);
            Assert.Equal(2, updated.IdRole);
        }

        [Fact]
        public async Task Update_WhenAccountDoesNotExist_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var updateDto = new UpdateUserRequestDto
            {
                IdAccount = 999,
                Dni = "79999999",
                Name = "No Existe",
                Email = "noexiste@tingogo.pe",
                IdRole = 1,
                IdAccountState = 1
            };

            // 2. ACT
            var response = await _client.PutAsJsonAsync("/api/auth/update", updateDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Update_WhenEmailDuplicatesAnotherUser_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();
            var updateDto = new UpdateUserRequestDto
            {
                IdAccount = 3,
                Dni = "73456789",
                Name = "Intento Duplicado",
                Email = "admin@tingogo.pe",
                IdRole = 3,
                IdAccountState = 1
            };

            // 2. ACT
            var response = await _client.PutAsJsonAsync("/api/auth/update", updateDto);

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region DELETE /api/auth/delete/{id}

        [Fact]
        public async Task Delete_WhenAccountExists_ShouldRemoveFromDatabaseAndReturnOk()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.DeleteAsync("/api/auth/delete/3");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var scope = _fixture.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Null(await context.Accounts.FirstOrDefaultAsync(a => a.IdAccount == 3));
        }

        [Fact]
        public async Task Delete_WhenAccountDoesNotExist_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.DeleteAsync("/api/auth/delete/999");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Delete_WhenIdIsNotAnInteger_ShouldReturnBadRequest()
        {
            // 1. ARRANGE & 2. ACT
            var response = await _client.DeleteAsync("/api/auth/delete/abc");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region GET /api/auth/details/{id}

        [Fact]
        public async Task GetDetails_WhenAccountExists_ShouldReturnOkWithDetails()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/auth/details/1");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<UserDetailsDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal("Admin Principal", body.Value.Name);
            Assert.Equal("Super Admin", body.Value.RoleName);
            Assert.Equal("Activo", body.Value.StateName);
        }

        [Fact]
        public async Task GetDetails_WhenAccountDoesNotExist_ShouldReturnBadRequest()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/auth/details/999");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GetDetails_WhenIdIsNotAnInteger_ShouldReturnBadRequest()
        {
            // 1. ARRANGE & 2. ACT
            var response = await _client.GetAsync("/api/auth/details/invalido");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region GET /api/auth/list

        [Fact]
        public async Task GetPagedUsers_WhenPaginationProvided_ShouldReturnPagedList()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/auth/list?PageNumber=1&PageSize=2");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<PagedResultDto<UserDetailsDto>>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal(3, body.Value.TotalItems);
            Assert.Equal(2, body.Value.TotalPages);
            Assert.Equal(2, body.Value.Items.Count);
        }

        [Fact]
        public async Task GetPagedUsers_WhenSearchTermProvided_ShouldFilterResults()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/auth/list?SearchTerm=soporte&PageNumber=1&PageSize=10");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<PagedResultDto<UserDetailsDto>>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            var user = Assert.Single(body.Value.Items);
            Assert.Equal("Soporte Activo", user.Name);
        }

        [Fact]
        public async Task GetPagedUsers_WhenFilteredByRoleAndState_ShouldReturnMatchingUsers()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/auth/list?IdRole=1&IdAccountState=1&PageNumber=1&PageSize=10");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<PagedResultDto<UserDetailsDto>>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            var user = Assert.Single(body.Value.Items);
            Assert.Equal("admin@tingogo.pe", user.Email);
        }

        #endregion

        #region GET /api/auth/summary

        [Fact]
        public async Task GetSummary_WhenUsersExist_ShouldReturnActiveCountsAndCatalogs()
        {
            // 1. ARRANGE
            await _fixture.ResetAndSeedAsync();

            // 2. ACT
            var response = await _client.GetAsync("/api/auth/summary");

            // 3. ASSERT
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<WorkersPageSummaryDto>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.True(body!.IsSuccess);
            Assert.Equal(1, body.Value.SuperAdminsCount);
            Assert.Equal(0, body.Value.ContentEditorsCount); // El editor sembrado está Inactivo
            Assert.Equal(1, body.Value.SupportStaffCount);
            Assert.Equal(3, body.Value.Roles.Count);
            Assert.Equal(2, body.Value.AccountStates.Count);
        }

        #endregion
    }
}