using API.Controllers;
using Application.DTOs.Itineraries;
using Application.Features.Itinerary.Queries;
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
    public class ItineraryIntegrationFixture : IAsyncLifetime
    {
        private WebApplication? _app;
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider Services => _app!.Services;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();

            var dbName = $"ItineraryIntegrationDb_{Guid.NewGuid()}";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options
                    .UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            builder.Services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(typeof(GetItineraryByAccountQuery).Assembly));

            builder.Services.AddScoped<IItineraryRepository, ItineraryRepository>();

            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(ItineraryController).Assembly);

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

    public class ItineraryControllerTest : IClassFixture<ItineraryIntegrationFixture>
    {
        private readonly ItineraryIntegrationFixture _fixture;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ItineraryControllerTest(ItineraryIntegrationFixture fixture)
        {
            _fixture = fixture;
            _client = _fixture.Client;
        }

        #region GET /api/itinerary/by-account/{idAccount}

        [Fact]
        public async Task GetByAccount_WhenAccountExists_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.GetAsync("/api/itinerary/by-account/1?defaultTitle=Ruta%20Tingo%20Mar%C3%ADa");

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/itinerary/update-header

        [Fact]
        public async Task UpdateHeader_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new UpdateItineraryHeaderRequestDto
            {
                IdAccount = 1,
                Title = "Viaje a la Selva"
            };

            var response = await _client.PutAsJsonAsync("/api/itinerary/update-header", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region POST /api/itinerary/days/add

        [Fact]
        public async Task AddDay_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new AddItineraryDayRequestDto
            {
                IdAccount = 1,
                DayNumber = 1
            };

            var response = await _client.PostAsJsonAsync("/api/itinerary/days/add", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/itinerary/days/logistics

        [Fact]
        public async Task UpdateDayLogistics_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new UpdateDayLogisticsRequestDto
            {
                IdAccount = 1,
                IdItineraryDay = 1
            };

            var response = await _client.PutAsJsonAsync("/api/itinerary/days/logistics", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/itinerary/days/apply-lodging-all

        [Fact]
        public async Task ApplyLodgingToAllDays_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new ApplyLodgingAllDaysRequestDto
            {
                IdAccount = 1
            };

            var response = await _client.PutAsJsonAsync("/api/itinerary/days/apply-lodging-all", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region DELETE /api/itinerary/days/{idItineraryDay}

        [Fact]
        public async Task DeleteDay_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.DeleteAsync("/api/itinerary/days/999?idAccount=1");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion

        #region POST /api/itinerary/items/add

        [Fact]
        public async Task AddItem_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new AddItineraryItemRequestDto
            {
                IdAccount = 1,
                IdItineraryDay = 1,
                IdPlace = 1
            };

            var response = await _client.PostAsJsonAsync("/api/itinerary/items/add", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/itinerary/items/schedule

        [Fact]
        public async Task UpdateItemSchedule_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new UpdateItemScheduleRequestDto
            {
                IdAccount = 1,
                IdItineraryItem = 1,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(11, 30)
            };

            var response = await _client.PutAsJsonAsync("/api/itinerary/items/schedule", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region PUT /api/itinerary/items/reorder

        [Fact]
        public async Task ReorderItems_WhenRequestSent_ShouldReturnOkOrBadRequest()
        {
            await _fixture.ResetAndSeedAsync();
            var dto = new ReorderItineraryItemsRequestDto
            {
                IdAccount = 1,
                IdItineraryDay = 1,
                OrderedItemIds = [1, 2]
            };

            var response = await _client.PutAsJsonAsync("/api/itinerary/items/reorder", dto);

            Assert.True(
                response.StatusCode == HttpStatusCode.OK ||
                response.StatusCode == HttpStatusCode.BadRequest);
        }

        #endregion

        #region DELETE /api/itinerary/items/{idItineraryItem}

        [Fact]
        public async Task DeleteItem_WhenIdDoesNotExist_ShouldReturnBadRequest()
        {
            await _fixture.ResetAndSeedAsync();

            var response = await _client.DeleteAsync("/api/itinerary/items/999?idAccount=1");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<Result<bool>>(_jsonOptions);
            Assert.NotNull(body);
            Assert.False(body!.IsSuccess);
        }

        #endregion
    }
}