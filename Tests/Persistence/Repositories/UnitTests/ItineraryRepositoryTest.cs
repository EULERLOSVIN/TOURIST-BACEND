using Application.DTOs.Itineraries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Persistence;
using Persistence.Context;
using Persistence.Repositories;

namespace Tests.Persistence.Repositories.UnitTests
{
    public class ItineraryRepositoryTest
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

        private async Task<Place> SeedPlaceWithImageAsync(
            ApplicationDbContext context,
            int idPlace = 1,
            string name = "Catarata Honolulu",
            string ubication = "Tingo María",
            decimal costAdult = 10.00m)
        {
            var place = new Place
            {
                IdPlace = idPlace,
                Name = name,
                Description = "Atractivo turístico en Tingo María",
                Ubication = ubication,
                DestinationState = "Abierto al Público",
                CostAdult = costAdult,
                ImagePlaces = new List<ImagePlace>
                {
                    new ImagePlace { UrlImage = "https://cloud.com/secondary.jpg", IsMain = false },
                    new ImagePlace { UrlImage = "https://cloud.com/main.jpg", IsMain = true }
                }
            };

            await context.Set<Place>().AddAsync(place);
            await context.SaveChangesAsync();
            return place;
        }

        private async Task<Itinerary> SeedItineraryAsync(
            ApplicationDbContext context,
            int idItinerary = 1,
            int idAccount = 10,
            string title = "Ruta Tingo María",
            DateOnly? startDate = null,
            DateOnly? endDate = null)
        {
            var start = startDate ?? new DateOnly(2026, 12, 20);
            var end = endDate ?? start.AddDays(1);

            var itinerary = new Itinerary
            {
                IdItinerary = idItinerary,
                IdAccount = idAccount,
                Title = title,
                StartDate = start,
                EndDate = end,
                CreationDate = DateTime.UtcNow
            };

            await context.Set<Itinerary>().AddAsync(itinerary);
            await context.SaveChangesAsync();
            return itinerary;
        }

        #region 1. GetItineraryByAccountAsync

        [Fact]
        public async Task GetItineraryByAccountAsync_WhenAccountHasNoItinerary_ShouldReturnNull()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            // 2. ACT
            var result = await repository.GetItineraryByAccountAsync(999);

            // 3. ASSERT
            Assert.Null(result);
        }

        [Fact]
        public async Task GetItineraryByAccountAsync_WhenAccountHasItinerary_ShouldReturnOrderedDaysAndItemsWithMainImage()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context, idPlace: 1, name: "Cueva de las Lechuzas", ubication: "Tingo María", costAdult: 12.00m);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 10, title: "Ruta Tingo María");
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddRangeAsync(
                new ItineraryDay { IdItineraryDay = 20, IdItinerary = itinerary.IdItinerary, DayNumber = 2, Date = itinerary.EndDate },
                new ItineraryDay { IdItineraryDay = 10, IdItinerary = itinerary.IdItinerary, DayNumber = 1, Date = itinerary.StartDate }
            );
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddRangeAsync(
                new ItineraryItem { IdItineraryItem = 2, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 10, IdPlace = place.IdPlace, ItemOrder = 2, StartTime = new TimeOnly(11, 30), EndTime = new TimeOnly(13, 0) },
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 10, IdPlace = place.IdPlace, ItemOrder = 1, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(11, 0) }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetItineraryByAccountAsync(10);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal("Ruta Tingo María", result!.Title);
            Assert.Equal(2, result.Days.Count);
            Assert.Equal(1, result.Days[0].DayNumber);
            Assert.Equal(2, result.Days[1].DayNumber);
            Assert.Equal(1, result.Days[0].Items[0].ItemOrder);
            Assert.Equal("https://cloud.com/main.jpg", result.Days[0].Items[0].ImageUrl);
            Assert.Equal(12.00m, result.Days[0].Items[0].CostAdult);
        }

        [Fact]
        public async Task GetItineraryByAccountAsync_WhenLogisticsFieldsAreNull_ShouldDefaultLogisticsToEmptyStrings()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 15);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate,
                LodgingName = null,
                BreakfastPlace = null,
                LunchPlace = null,
                DinnerPlace = null
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.GetItineraryByAccountAsync(15);

            // 3. ASSERT
            Assert.NotNull(result);
            var day = Assert.Single(result!.Days);
            Assert.Equal(string.Empty, day.LodgingName);
            Assert.Equal(string.Empty, day.BreakfastPlace);
            Assert.Equal(string.Empty, day.LunchPlace);
            Assert.Equal(string.Empty, day.DinnerPlace);
        }

        [Fact]
        public async Task GetItineraryByAccountAsync_WhenCancellationIsRequested_ShouldThrowOperationCanceledException()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 10);
            var repository = new ItineraryRepository(context);

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            // 2. ACT & 3. ASSERT
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                repository.GetItineraryByAccountAsync(10, cts.Token));
        }

        #endregion

        #region 2. GetOrCreateItineraryByAccountAsync

        [Fact]
        public async Task GetOrCreateItineraryByAccountAsync_WhenItineraryExists_ShouldReturnExistingWithoutCreatingNew()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 5, title: "Itinerario Existente");
            var repository = new ItineraryRepository(context);

            // 2. ACT
            var result = await repository.GetOrCreateItineraryByAccountAsync(5, "Título Ignorado");

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal("Itinerario Existente", result.Title);
            Assert.Equal(1, await context.Set<Itinerary>().CountAsync());
        }

        [Fact]
        public async Task GetOrCreateItineraryByAccountAsync_WhenDefaultTitleIsNullOrWhitespace_ShouldUseDefaultTingoMariaTitle()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            // 2. ACT
            var result = await repository.GetOrCreateItineraryByAccountAsync(7, "   ");

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(7, result.IdAccount);
            Assert.Equal("Mi Viaje a Tingo María", result.Title);
            var day = Assert.Single(result.Days);
            Assert.Equal(1, day.DayNumber);
        }

        [Fact]
        public async Task GetOrCreateItineraryByAccountAsync_WhenCustomTitleProvided_ShouldTrimAndCreateDayOne()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            // 2. ACT
            var result = await repository.GetOrCreateItineraryByAccountAsync(8, "  Escapada a la Selva  ");

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal("Escapada a la Selva", result.Title);
            Assert.Single(result.Days);
            Assert.Equal(1, result.Days[0].DayNumber);
        }

        [Fact]
        public async Task GetOrCreateItineraryByAccountAsync_WhenCreated_ShouldSetStartAndEndDateToToday()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);
            var expectedToday = DateOnly.FromDateTime(DateTime.Now);

            // 2. ACT
            var result = await repository.GetOrCreateItineraryByAccountAsync(12);

            // 3. ASSERT
            Assert.Equal(expectedToday, result.StartDate);
            Assert.Equal(expectedToday, result.EndDate);
            Assert.Equal(expectedToday, result.Days[0].Date);
        }

        #endregion

        #region 3. UpdateItineraryHeaderAsync

        [Fact]
        public async Task UpdateItineraryHeaderAsync_WhenItineraryNotFound_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            var request = new UpdateItineraryHeaderRequestDto
            {
                IdItinerary = 99,
                IdAccount = 1,
                Title = "Nuevo Título",
                StartDate = new DateOnly(2026, 12, 25),
                EndDate = new DateOnly(2026, 12, 27)
            };

            // 2. ACT
            var result = await repository.UpdateItineraryHeaderAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task UpdateItineraryHeaderAsync_WhenAccountDoesNotMatchOwner_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 10, title: "Dueño Original");
            var repository = new ItineraryRepository(context);

            var request = new UpdateItineraryHeaderRequestDto
            {
                IdItinerary = 1,
                IdAccount = 999,
                Title = "Intento No Autorizado",
                StartDate = new DateOnly(2026, 12, 25),
                EndDate = new DateOnly(2026, 12, 26)
            };

            // 2. ACT
            var result = await repository.UpdateItineraryHeaderAsync(request);

            // 3. ASSERT
            Assert.False(result);
            var unchanged = await context.Set<Itinerary>().FirstAsync(i => i.IdItinerary == 1);
            Assert.Equal("Dueño Original", unchanged.Title);
        }

        [Fact]
        public async Task UpdateItineraryHeaderAsync_WhenTitleIsBlank_ShouldPreserveExistingTitle()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 3, title: "Título Conservado");
            var repository = new ItineraryRepository(context);

            var request = new UpdateItineraryHeaderRequestDto
            {
                IdItinerary = 1,
                IdAccount = 3,
                Title = "   ",
                StartDate = new DateOnly(2026, 12, 22),
                EndDate = new DateOnly(2026, 12, 24)
            };

            // 2. ACT
            var result = await repository.UpdateItineraryHeaderAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<Itinerary>().FirstAsync(i => i.IdItinerary == 1);
            Assert.Equal("Título Conservado", updated.Title);
        }

        [Fact]
        public async Task UpdateItineraryHeaderAsync_WhenValid_ShouldTrimTitleUpdateDatesAndRecalculateDayDates()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var initialDate = new DateOnly(2026, 12, 10);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 3, title: "Título Original", startDate: initialDate, endDate: initialDate.AddDays(1));
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddRangeAsync(
                new ItineraryDay { IdItineraryDay = 1, IdItinerary = itinerary.IdItinerary, DayNumber = 1, Date = initialDate },
                new ItineraryDay { IdItineraryDay = 2, IdItinerary = itinerary.IdItinerary, DayNumber = 2, Date = initialDate.AddDays(1) }
            );
            await context.SaveChangesAsync();

            var newStart = new DateOnly(2026, 12, 20);
            var newEnd = new DateOnly(2026, 12, 22);
            var request = new UpdateItineraryHeaderRequestDto
            {
                IdItinerary = 1,
                IdAccount = 3,
                Title = "  Aventura Amazónica  ",
                StartDate = newStart,
                EndDate = newEnd
            };

            // 2. ACT
            var result = await repository.UpdateItineraryHeaderAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var updated = await context.Set<Itinerary>()
                .Include(i => i.ItineraryDays)
                .FirstAsync(i => i.IdItinerary == 1);

            Assert.Equal("Aventura Amazónica", updated.Title);
            Assert.Equal(newStart, updated.StartDate);
            Assert.Equal(newEnd, updated.EndDate);

            var days = updated.ItineraryDays.OrderBy(d => d.DayNumber).ToList();
            Assert.Equal(new DateOnly(2026, 12, 20), days[0].Date);
            Assert.Equal(new DateOnly(2026, 12, 21), days[1].Date);
        }

        #endregion

        #region 4. AddDayAsync

        [Fact]
        public async Task AddDayAsync_WhenItineraryDoesNotExist_ShouldReturnNull()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            var request = new AddItineraryDayRequestDto
            {
                IdItinerary = 999,
                IdAccount = 1,
                DayNumber = 2
            };

            // 2. ACT
            var result = await repository.AddDayAsync(request);

            // 3. ASSERT
            Assert.Null(result);
        }

        [Fact]
        public async Task AddDayAsync_WhenDayNumberIsZeroOrNegative_ShouldClampDayNumberToOne()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var startDate = new DateOnly(2026, 12, 15);
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 4, startDate: startDate, endDate: startDate.AddDays(2));
            var repository = new ItineraryRepository(context);

            var request = new AddItineraryDayRequestDto
            {
                IdItinerary = 1,
                IdAccount = 4,
                DayNumber = -3,
                Date = null
            };

            // 2. ACT
            var result = await repository.AddDayAsync(request);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(1, result!.DayNumber);
            Assert.Equal(startDate, result.Date);
        }

        [Fact]
        public async Task AddDayAsync_WhenDateIsNull_ShouldCalculateDateFromStartDateAndDayNumber()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var startDate = new DateOnly(2026, 12, 15);
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 4, startDate: startDate, endDate: startDate.AddDays(3));
            var repository = new ItineraryRepository(context);

            var request = new AddItineraryDayRequestDto
            {
                IdItinerary = 1,
                IdAccount = 4,
                DayNumber = 3,
                Date = null
            };

            // 2. ACT
            var result = await repository.AddDayAsync(request);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result!.DayNumber);
            Assert.Equal(new DateOnly(2026, 12, 17), result.Date);
            Assert.Empty(result.Items);
        }

        [Fact]
        public async Task AddDayAsync_WhenExplicitDateProvided_ShouldUseExplicitDate()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedItineraryAsync(context, idItinerary: 1, idAccount: 4);
            var repository = new ItineraryRepository(context);

            var customDate = new DateOnly(2026, 12, 30);
            var request = new AddItineraryDayRequestDto
            {
                IdItinerary = 1,
                IdAccount = 4,
                DayNumber = 2,
                Date = customDate
            };

            // 2. ACT
            var result = await repository.AddDayAsync(request);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(customDate, result!.Date);
        }

        #endregion

        #region 5. UpdateDayLogisticsAsync

        [Fact]
        public async Task UpdateDayLogisticsAsync_WhenDayDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            var request = new UpdateDayLogisticsRequestDto
            {
                IdItineraryDay = 999,
                IdAccount = 1,
                LodgingName = "Hotel"
            };

            // 2. ACT
            var result = await repository.UpdateDayLogisticsAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task UpdateDayLogisticsAsync_WhenAccountDoesNotOwnItinerary_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 2);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 10,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate,
                LodgingName = "Original"
            });
            await context.SaveChangesAsync();

            var request = new UpdateDayLogisticsRequestDto
            {
                IdItineraryDay = 10,
                IdAccount = 999,
                LodgingName = "Modificado"
            };

            // 2. ACT
            var result = await repository.UpdateDayLogisticsAsync(request);

            // 3. ASSERT
            Assert.False(result);
            var day = await context.Set<ItineraryDay>().FirstAsync(d => d.IdItineraryDay == 10);
            Assert.Equal("Original", day.LodgingName);
        }

        [Fact]
        public async Task UpdateDayLogisticsAsync_WhenValid_ShouldTrimStringsAndConvertNullsToEmpty()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 2);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 10,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            var request = new UpdateDayLogisticsRequestDto
            {
                IdItineraryDay = 10,
                IdAccount = 2,
                LodgingName = "  Hotel Paraíso  ",
                BreakfastPlace = "  Café Huallaga  ",
                LunchPlace = null,
                DinnerPlace = "  Restaurante Selva  "
            };

            // 2. ACT
            var result = await repository.UpdateDayLogisticsAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var day = await context.Set<ItineraryDay>().FirstAsync(d => d.IdItineraryDay == 10);
            Assert.Equal("Hotel Paraíso", day.LodgingName);
            Assert.Equal("Café Huallaga", day.BreakfastPlace);
            Assert.Equal(string.Empty, day.LunchPlace);
            Assert.Equal("Restaurante Selva", day.DinnerPlace);
        }

        [Fact]
        public async Task UpdateDayLogisticsAsync_WhenOverwritingExistingValues_ShouldReplacePreviousLogistics()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 2);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 10,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate,
                LodgingName = "Hotel Viejo",
                BreakfastPlace = "Desayuno Viejo",
                LunchPlace = "Almuerzo Viejo",
                DinnerPlace = "Cena Vieja"
            });
            await context.SaveChangesAsync();

            var request = new UpdateDayLogisticsRequestDto
            {
                IdItineraryDay = 10,
                IdAccount = 2,
                LodgingName = "Hotel Nuevo",
                BreakfastPlace = "Desayuno Nuevo",
                LunchPlace = "Almuerzo Nuevo",
                DinnerPlace = "Cena Nueva"
            };

            // 2. ACT
            var result = await repository.UpdateDayLogisticsAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var day = await context.Set<ItineraryDay>().FirstAsync(d => d.IdItineraryDay == 10);
            Assert.Equal("Hotel Nuevo", day.LodgingName);
            Assert.Equal("Cena Nueva", day.DinnerPlace);
        }

        #endregion

        #region 6. ApplyLodgingToAllDaysAsync

        [Fact]
        public async Task ApplyLodgingToAllDaysAsync_WhenNoDaysMatch_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            var request = new ApplyLodgingAllDaysRequestDto
            {
                IdItinerary = 99,
                IdAccount = 1,
                LodgingName = "Hotel"
            };

            // 2. ACT
            var result = await repository.ApplyLodgingToAllDaysAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task ApplyLodgingToAllDaysAsync_WhenDaysExistForAccount_ShouldUpdateEveryDayAndTrimLodging()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var startDate = new DateOnly(2026, 12, 18);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 2, startDate: startDate, endDate: startDate.AddDays(2));
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddRangeAsync(
                new ItineraryDay { IdItineraryDay = 1, IdItinerary = itinerary.IdItinerary, DayNumber = 1, Date = startDate, LodgingName = "Viejo 1" },
                new ItineraryDay { IdItineraryDay = 2, IdItinerary = itinerary.IdItinerary, DayNumber = 2, Date = startDate.AddDays(1), LodgingName = "Viejo 2" },
                new ItineraryDay { IdItineraryDay = 3, IdItinerary = itinerary.IdItinerary, DayNumber = 3, Date = startDate.AddDays(2), LodgingName = "Viejo 3" }
            );
            await context.SaveChangesAsync();

            var request = new ApplyLodgingAllDaysRequestDto
            {
                IdItinerary = 1,
                IdAccount = 2,
                LodgingName = "  Eco Lodge Tingo  "
            };

            // 2. ACT
            var result = await repository.ApplyLodgingToAllDaysAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var days = await context.Set<ItineraryDay>().Where(d => d.IdItinerary == 1).ToListAsync();
            Assert.Equal(3, days.Count);
            Assert.All(days, d => Assert.Equal("Eco Lodge Tingo", d.LodgingName));
        }

        [Fact]
        public async Task ApplyLodgingToAllDaysAsync_WhenLodgingNameIsNull_ShouldSetEmptyStringOnAllDays()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 2);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate,
                LodgingName = "Hotel Inicial"
            });
            await context.SaveChangesAsync();

            var request = new ApplyLodgingAllDaysRequestDto
            {
                IdItinerary = 1,
                IdAccount = 2,
                LodgingName = null
            };

            // 2. ACT
            var result = await repository.ApplyLodgingToAllDaysAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var day = await context.Set<ItineraryDay>().FirstAsync(d => d.IdItineraryDay == 1);
            Assert.Equal(string.Empty, day.LodgingName);
        }

        [Fact]
        public async Task ApplyLodgingToAllDaysAsync_WhenAnotherAccountTries_ShouldNotModifyDaysAndReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 2);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate,
                LodgingName = "Intacto"
            });
            await context.SaveChangesAsync();

            var request = new ApplyLodgingAllDaysRequestDto
            {
                IdItinerary = 1,
                IdAccount = 999,
                LodgingName = "Intruso"
            };

            // 2. ACT
            var result = await repository.ApplyLodgingToAllDaysAsync(request);

            // 3. ASSERT
            Assert.False(result);
            var day = await context.Set<ItineraryDay>().FirstAsync(d => d.IdItineraryDay == 1);
            Assert.Equal("Intacto", day.LodgingName);
        }

        #endregion

        #region 7. DeleteDayAsync

        [Fact]
        public async Task DeleteDayAsync_WhenDayDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            // 2. ACT
            var result = await repository.DeleteDayAsync(idItineraryDay: 999, idAccount: 1);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteDayAsync_WhenDayExists_ShouldRemoveDayAndItsItemsAndRenumberRemainingDays()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var startDate = new DateOnly(2026, 12, 10);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 6, startDate: startDate, endDate: startDate.AddDays(2));
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddRangeAsync(
                new ItineraryDay { IdItineraryDay = 1, IdItinerary = itinerary.IdItinerary, DayNumber = 1, Date = startDate },
                new ItineraryDay { IdItineraryDay = 2, IdItinerary = itinerary.IdItinerary, DayNumber = 2, Date = startDate.AddDays(1) },
                new ItineraryDay { IdItineraryDay = 3, IdItinerary = itinerary.IdItinerary, DayNumber = 3, Date = startDate.AddDays(2) }
            );
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(new ItineraryItem
            {
                IdItineraryItem = 100,
                IdItinerary = itinerary.IdItinerary,
                IdItineraryDay = 2,
                IdPlace = place.IdPlace,
                ItemOrder = 1,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(10, 0)
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteDayAsync(idItineraryDay: 2, idAccount: 6);

            // 3. ASSERT
            Assert.True(result);
            Assert.Null(await context.Set<ItineraryDay>().FirstOrDefaultAsync(d => d.IdItineraryDay == 2));
            Assert.Empty(await context.Set<ItineraryItem>().Where(i => i.IdItineraryDay == 2).ToListAsync());

            var remaining = await context.Set<ItineraryDay>()
                .Where(d => d.IdItinerary == 1)
                .OrderBy(d => d.DayNumber)
                .ToListAsync();

            Assert.Equal(2, remaining.Count);
            Assert.Equal(1, remaining[0].DayNumber);
            Assert.Equal(startDate, remaining[0].Date);
            Assert.Equal(2, remaining[1].DayNumber);
            Assert.Equal(startDate.AddDays(1), remaining[1].Date);
        }

        [Fact]
        public async Task DeleteDayAsync_WhenDeletingFirstDay_ShouldShiftSecondDayToDayOneWithStartDate()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var startDate = new DateOnly(2026, 12, 10);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 6, startDate: startDate, endDate: startDate.AddDays(1));
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddRangeAsync(
                new ItineraryDay { IdItineraryDay = 1, IdItinerary = itinerary.IdItinerary, DayNumber = 1, Date = startDate },
                new ItineraryDay { IdItineraryDay = 2, IdItinerary = itinerary.IdItinerary, DayNumber = 2, Date = startDate.AddDays(1) }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteDayAsync(idItineraryDay: 1, idAccount: 6);

            // 3. ASSERT
            Assert.True(result);
            var remaining = await context.Set<ItineraryDay>().Where(d => d.IdItinerary == 1).ToListAsync();
            var onlyDay = Assert.Single(remaining);
            Assert.Equal(1, onlyDay.DayNumber);
            Assert.Equal(startDate, onlyDay.Date);
        }

        [Fact]
        public async Task DeleteDayAsync_WhenAccountDoesNotMatch_ShouldNotDeleteAndReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 6);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteDayAsync(idItineraryDay: 1, idAccount: 999);

            // 3. ASSERT
            Assert.False(result);
            Assert.Equal(1, await context.Set<ItineraryDay>().CountAsync());
        }

        #endregion

        #region 8. AddItemAsync

        [Fact]
        public async Task AddItemAsync_WhenDayDoesNotExist_ShouldReturnNull()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            await SeedPlaceWithImageAsync(context, idPlace: 1);
            var repository = new ItineraryRepository(context);

            var request = new AddItineraryItemRequestDto
            {
                IdItineraryDay = 999,
                IdAccount = 1,
                IdPlace = 1
            };

            // 2. ACT
            var result = await repository.AddItemAsync(request);

            // 3. ASSERT
            Assert.Null(result);
        }

        [Fact]
        public async Task AddItemAsync_WhenPlaceDoesNotExist_ShouldReturnNull()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 8);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            var request = new AddItineraryItemRequestDto
            {
                IdItineraryDay = 1,
                IdAccount = 8,
                IdPlace = 999
            };

            // 2. ACT
            var result = await repository.AddItemAsync(request);

            // 3. ASSERT
            Assert.Null(result);
        }

        [Fact]
        public async Task AddItemAsync_WhenTimesAreNull_ShouldAssignDefaultTimesAndIncrementOrder()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context, idPlace: 1, name: "Catarata Honolulu", ubication: "Tingo María", costAdult: 15.00m);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 8);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(new ItineraryItem
            {
                IdItineraryItem = 1,
                IdItinerary = itinerary.IdItinerary,
                IdItineraryDay = 1,
                IdPlace = place.IdPlace,
                ItemOrder = 1,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(9, 0)
            });
            await context.SaveChangesAsync();

            var request = new AddItineraryItemRequestDto
            {
                IdItineraryDay = 1,
                IdAccount = 8,
                IdPlace = place.IdPlace,
                StartTime = null,
                EndTime = null
            };

            // 2. ACT
            var result = await repository.AddItemAsync(request);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result!.ItemOrder);
            Assert.Equal(new TimeOnly(9, 0), result.StartTime);
            Assert.Equal(new TimeOnly(11, 30), result.EndTime);
            Assert.Equal("https://cloud.com/main.jpg", result.ImageUrl);
            Assert.Equal(15.00m, result.CostAdult);
        }

        [Fact]
        public async Task AddItemAsync_WhenCustomTimesProvided_ShouldPersistCustomTimesAndFirstOrderWhenEmpty()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context, idPlace: 1);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 8);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            var start = new TimeOnly(14, 15);
            var end = new TimeOnly(16, 45);
            var request = new AddItineraryItemRequestDto
            {
                IdItineraryDay = 1,
                IdAccount = 8,
                IdPlace = place.IdPlace,
                StartTime = start,
                EndTime = end
            };

            // 2. ACT
            var result = await repository.AddItemAsync(request);

            // 3. ASSERT
            Assert.NotNull(result);
            Assert.Equal(1, result!.ItemOrder);
            Assert.Equal(start, result.StartTime);
            Assert.Equal(end, result.EndTime);
        }

        #endregion

        #region 9. UpdateItemScheduleAsync

        [Fact]
        public async Task UpdateItemScheduleAsync_WhenItemDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            var request = new UpdateItemScheduleRequestDto
            {
                IdItineraryItem = 999,
                IdAccount = 1,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(12, 0)
            };

            // 2. ACT
            var result = await repository.UpdateItemScheduleAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task UpdateItemScheduleAsync_WhenAccountDoesNotMatch_ShouldNotUpdateAndReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            var originalStart = new TimeOnly(8, 0);
            await context.Set<ItineraryItem>().AddAsync(new ItineraryItem
            {
                IdItineraryItem = 50,
                IdItinerary = itinerary.IdItinerary,
                IdItineraryDay = 1,
                IdPlace = place.IdPlace,
                ItemOrder = 1,
                StartTime = originalStart,
                EndTime = new TimeOnly(10, 0)
            });
            await context.SaveChangesAsync();

            var request = new UpdateItemScheduleRequestDto
            {
                IdItineraryItem = 50,
                IdAccount = 999,
                StartTime = new TimeOnly(15, 0),
                EndTime = new TimeOnly(17, 0)
            };

            // 2. ACT
            var result = await repository.UpdateItemScheduleAsync(request);

            // 3. ASSERT
            Assert.False(result);
            var item = await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 50);
            Assert.Equal(originalStart, item.StartTime);
        }

        [Fact]
        public async Task UpdateItemScheduleAsync_WhenValid_ShouldUpdateStartAndEndTime()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(new ItineraryItem
            {
                IdItineraryItem = 50,
                IdItinerary = itinerary.IdItinerary,
                IdItineraryDay = 1,
                IdPlace = place.IdPlace,
                ItemOrder = 1,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(10, 0)
            });
            await context.SaveChangesAsync();

            var request = new UpdateItemScheduleRequestDto
            {
                IdItineraryItem = 50,
                IdAccount = 9,
                StartTime = new TimeOnly(14, 0),
                EndTime = new TimeOnly(16, 30)
            };

            // 2. ACT
            var result = await repository.UpdateItemScheduleAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var item = await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 50);
            Assert.Equal(new TimeOnly(14, 0), item.StartTime);
            Assert.Equal(new TimeOnly(16, 30), item.EndTime);
        }

        [Fact]
        public async Task UpdateItemScheduleAsync_WhenSettingSameStartAndEndTime_ShouldAllowAndPersist()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(new ItineraryItem
            {
                IdItineraryItem = 50,
                IdItinerary = itinerary.IdItinerary,
                IdItineraryDay = 1,
                IdPlace = place.IdPlace,
                ItemOrder = 1,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(10, 0)
            });
            await context.SaveChangesAsync();

            var pointTime = new TimeOnly(12, 0);
            var request = new UpdateItemScheduleRequestDto
            {
                IdItineraryItem = 50,
                IdAccount = 9,
                StartTime = pointTime,
                EndTime = pointTime
            };

            // 2. ACT
            var result = await repository.UpdateItemScheduleAsync(request);

            // 3. ASSERT
            Assert.True(result);
            var item = await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 50);
            Assert.Equal(pointTime, item.StartTime);
            Assert.Equal(pointTime, item.EndTime);
        }

        #endregion

        #region 10. ReorderItemsAsync

        [Fact]
        public async Task ReorderItemsAsync_WhenDayHasNoItems_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            var request = new ReorderItineraryItemsRequestDto
            {
                IdItineraryDay = 999,
                IdAccount = 1,
                OrderedItemIds = new List<int> { 1, 2 }
            };

            // 2. ACT
            var result = await repository.ReorderItemsAsync(request);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task ReorderItemsAsync_WhenItemsExist_ShouldAssignSequentialOrderFromOrderedIds()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddRangeAsync(
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 1 },
                new ItineraryItem { IdItineraryItem = 2, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 2 },
                new ItineraryItem { IdItineraryItem = 3, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 3 }
            );
            await context.SaveChangesAsync();

            var request = new ReorderItineraryItemsRequestDto
            {
                IdItineraryDay = 1,
                IdAccount = 9,
                OrderedItemIds = new List<int> { 3, 1, 2 }
            };

            // 2. ACT
            var result = await repository.ReorderItemsAsync(request);

            // 3. ASSERT
            Assert.True(result);
            Assert.Equal(1, (await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 3)).ItemOrder);
            Assert.Equal(2, (await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 1)).ItemOrder);
            Assert.Equal(3, (await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 2)).ItemOrder);
        }

        [Fact]
        public async Task ReorderItemsAsync_WhenOrderedIdsContainsUnknownId_ShouldIgnoreUnknownIdAndUpdateValidOnes()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddRangeAsync(
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 1 },
                new ItineraryItem { IdItineraryItem = 2, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 2 }
            );
            await context.SaveChangesAsync();

            var request = new ReorderItineraryItemsRequestDto
            {
                IdItineraryDay = 1,
                IdAccount = 9,
                OrderedItemIds = new List<int> { 999, 2, 1 }
            };

            // 2. ACT
            var result = await repository.ReorderItemsAsync(request);

            // 3. ASSERT
            Assert.True(result);
            Assert.Equal(2, (await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 2)).ItemOrder);
            Assert.Equal(3, (await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 1)).ItemOrder);
        }

        [Fact]
        public async Task ReorderItemsAsync_WhenOrderedIdsIsEmpty_ShouldReturnTrueWithoutChangingOrders()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 1 }
            );
            await context.SaveChangesAsync();

            var request = new ReorderItineraryItemsRequestDto
            {
                IdItineraryDay = 1,
                IdAccount = 9,
                OrderedItemIds = new List<int>()
            };

            // 2. ACT
            var result = await repository.ReorderItemsAsync(request);

            // 3. ASSERT
            Assert.True(result);
            Assert.Equal(1, (await context.Set<ItineraryItem>().FirstAsync(i => i.IdItineraryItem == 1)).ItemOrder);
        }

        #endregion

        #region 11. DeleteItemAsync

        [Fact]
        public async Task DeleteItemAsync_WhenItemDoesNotExist_ShouldReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var repository = new ItineraryRepository(context);

            // 2. ACT
            var result = await repository.DeleteItemAsync(idItineraryItem: 999, idAccount: 1);

            // 3. ASSERT
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteItemAsync_WhenItemExists_ShouldRemoveItemAndReindexRemainingItems()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddRangeAsync(
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 1 },
                new ItineraryItem { IdItineraryItem = 2, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 2 },
                new ItineraryItem { IdItineraryItem = 3, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 3 }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteItemAsync(idItineraryItem: 2, idAccount: 9);

            // 3. ASSERT
            Assert.True(result);
            Assert.Null(await context.Set<ItineraryItem>().FirstOrDefaultAsync(i => i.IdItineraryItem == 2));

            var remaining = await context.Set<ItineraryItem>()
                .Where(i => i.IdItineraryDay == 1)
                .OrderBy(i => i.ItemOrder)
                .ToListAsync();

            Assert.Equal(2, remaining.Count);
            Assert.Equal(1, remaining[0].IdItineraryItem);
            Assert.Equal(1, remaining[0].ItemOrder);
            Assert.Equal(3, remaining[1].IdItineraryItem);
            Assert.Equal(2, remaining[1].ItemOrder);
        }

        [Fact]
        public async Task DeleteItemAsync_WhenDeletingLastRemainingItem_ShouldLeaveDayWithZeroItems()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 1 }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteItemAsync(idItineraryItem: 1, idAccount: 9);

            // 3. ASSERT
            Assert.True(result);
            Assert.Empty(await context.Set<ItineraryItem>().Where(i => i.IdItineraryDay == 1).ToListAsync());
        }

        [Fact]
        public async Task DeleteItemAsync_WhenAccountDoesNotMatch_ShouldNotDeleteAndReturnFalse()
        {
            // 1. ARRANGE
            using var context = GetInMemoryContext();
            var place = await SeedPlaceWithImageAsync(context);
            var itinerary = await SeedItineraryAsync(context, idItinerary: 1, idAccount: 9);
            var repository = new ItineraryRepository(context);

            await context.Set<ItineraryDay>().AddAsync(new ItineraryDay
            {
                IdItineraryDay = 1,
                IdItinerary = itinerary.IdItinerary,
                DayNumber = 1,
                Date = itinerary.StartDate
            });
            await context.SaveChangesAsync();

            await context.Set<ItineraryItem>().AddAsync(
                new ItineraryItem { IdItineraryItem = 1, IdItinerary = itinerary.IdItinerary, IdItineraryDay = 1, IdPlace = place.IdPlace, ItemOrder = 1 }
            );
            await context.SaveChangesAsync();

            // 2. ACT
            var result = await repository.DeleteItemAsync(idItineraryItem: 1, idAccount: 999);

            // 3. ASSERT
            Assert.False(result);
            Assert.Equal(1, await context.Set<ItineraryItem>().CountAsync());
        }

        #endregion
    }
}