using Application.DTOs.Itineraries;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories
{
    public class ItineraryRepository : IItineraryRepository
    {
        private readonly ApplicationDbContext _context;

        public ItineraryRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---- 1. OBTENER ITINERARIO COMPLETO POR CUENTA ----
        public async Task<ItineraryDetailsDto?> GetItineraryByAccountAsync(
            int idAccount,
            CancellationToken cancellationToken = default)
        {
            return await _context.Set<Persistence.Itinerary>()
                .Where(i => i.IdAccount == idAccount)
                .Select(i => new ItineraryDetailsDto
                {
                    IdItinerary = i.IdItinerary,
                    IdAccount = i.IdAccount,
                    Title = i.Title,
                    StartDate = i.StartDate,
                    EndDate = i.EndDate,
                    CreationDate = i.CreationDate,
                    Days = i.ItineraryDays
                        .OrderBy(d => d.DayNumber)
                        .Select(d => new ItineraryDayDto
                        {
                            IdItineraryDay = d.IdItineraryDay,
                            IdItinerary = d.IdItinerary,
                            DayNumber = d.DayNumber,
                            Date = d.Date,
                            LodgingName = d.LodgingName ?? string.Empty,
                            BreakfastPlace = d.BreakfastPlace ?? string.Empty,
                            LunchPlace = d.LunchPlace ?? string.Empty,
                            DinnerPlace = d.DinnerPlace ?? string.Empty,
                            Items = d.ItineraryItems
                                .OrderBy(item => item.ItemOrder)
                                .Select(item => new ItineraryItemDto
                                {
                                    IdItineraryItem = item.IdItineraryItem,
                                    IdItineraryDay = item.IdItineraryDay,
                                    IdItinerary = item.IdItinerary,
                                    IdPlace = item.IdPlace,
                                    PlaceTitle = item.IdPlaceNavigation.Name,
                                    Ubication = item.IdPlaceNavigation.Ubication,
                                    ImageUrl = item.IdPlaceNavigation.ImagePlaces
                                        .OrderByDescending(img => img.IsMain)
                                        .Select(img => img.UrlImage)
                                        .FirstOrDefault(),
                                    CostAdult = item.IdPlaceNavigation.CostAdult,
                                    ItemOrder = item.ItemOrder,
                                    StartTime = item.StartTime,
                                    EndTime = item.EndTime
                                })
                                .ToList()
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        // ---- 2. OBTENER O CREAR ITINERARIO INICIAL CON DÍA 1 ----
        public async Task<ItineraryDetailsDto> GetOrCreateItineraryByAccountAsync(
            int idAccount,
            string? defaultTitle = null,
            CancellationToken cancellationToken = default)
        {
            var existing = await GetItineraryByAccountAsync(idAccount, cancellationToken);
            if (existing != null)
            {
                return existing;
            }

            using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var today = DateOnly.FromDateTime(DateTime.Now);
                var newItinerary = new Persistence.Itinerary
                {
                    IdAccount = idAccount,
                    Title = string.IsNullOrWhiteSpace(defaultTitle) ? "Mi Viaje a Tingo María" : defaultTitle.Trim(),
                    StartDate = today,
                    EndDate = today,
                    CreationDate = DateTime.Now
                };

                await _context.Set<Persistence.Itinerary>().AddAsync(newItinerary, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                var firstDay = new Persistence.ItineraryDay
                {
                    IdItinerary = newItinerary.IdItinerary,
                    DayNumber = 1,
                    Date = today,
                    LodgingName = string.Empty,
                    BreakfastPlace = string.Empty,
                    LunchPlace = string.Empty,
                    DinnerPlace = string.Empty
                };

                await _context.Set<Persistence.ItineraryDay>().AddAsync(firstDay, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return (await GetItineraryByAccountAsync(idAccount, cancellationToken))!;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                Console.WriteLine($"[TingoGo Error] Error al crear itinerario: {ex.Message}");
                throw;
            }
        }

        // ---- 3. ACTUALIZAR TÍTULO Y RANGO DE FECHAS ----
        public async Task<bool> UpdateItineraryHeaderAsync(
            UpdateItineraryHeaderRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var itinerary = await _context.Set<Persistence.Itinerary>()
                .Include(i => i.ItineraryDays.OrderBy(d => d.DayNumber))
                .FirstOrDefaultAsync(i => i.IdItinerary == request.IdItinerary && i.IdAccount == request.IdAccount, cancellationToken);

            if (itinerary == null) return false;

            itinerary.Title = string.IsNullOrWhiteSpace(request.Title) ? itinerary.Title : request.Title.Trim();
            itinerary.StartDate = request.StartDate;
            itinerary.EndDate = request.EndDate;

            foreach (var day in itinerary.ItineraryDays)
            {
                day.Date = request.StartDate.AddDays(Math.Max(0, day.DayNumber - 1));
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // ---- 4. AGREGAR DÍA ----
        public async Task<ItineraryDayDto?> AddDayAsync(
            AddItineraryDayRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var itinerary = await _context.Set<Persistence.Itinerary>()
                .FirstOrDefaultAsync(i => i.IdItinerary == request.IdItinerary && i.IdAccount == request.IdAccount, cancellationToken);

            if (itinerary == null) return null;

            int safeDayNumber = Math.Max(1, request.DayNumber);
            var newDay = new Persistence.ItineraryDay
            {
                IdItinerary = itinerary.IdItinerary,
                DayNumber = safeDayNumber,
                Date = request.Date ?? itinerary.StartDate.AddDays(safeDayNumber - 1),
                LodgingName = string.Empty,
                BreakfastPlace = string.Empty,
                LunchPlace = string.Empty,
                DinnerPlace = string.Empty
            };

            await _context.Set<Persistence.ItineraryDay>().AddAsync(newDay, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new ItineraryDayDto
            {
                IdItineraryDay = newDay.IdItineraryDay,
                IdItinerary = newDay.IdItinerary,
                DayNumber = newDay.DayNumber,
                Date = newDay.Date,
                LodgingName = newDay.LodgingName ?? string.Empty,
                BreakfastPlace = newDay.BreakfastPlace ?? string.Empty,
                LunchPlace = newDay.LunchPlace ?? string.Empty,
                DinnerPlace = newDay.DinnerPlace ?? string.Empty,
                Items = new()
            };
        }

        // ---- 5. ACTUALIZAR HOSPEDAJE Y COMIDAS DEL DÍA ----
        public async Task<bool> UpdateDayLogisticsAsync(
            UpdateDayLogisticsRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var day = await _context.Set<Persistence.ItineraryDay>()
                .Include(d => d.IdItineraryNavigation)
                .FirstOrDefaultAsync(
                    d => d.IdItineraryDay == request.IdItineraryDay && d.IdItineraryNavigation.IdAccount == request.IdAccount,
                    cancellationToken);

            if (day == null) return false;

            day.LodgingName = request.LodgingName?.Trim() ?? string.Empty;
            day.BreakfastPlace = request.BreakfastPlace?.Trim() ?? string.Empty;
            day.LunchPlace = request.LunchPlace?.Trim() ?? string.Empty;
            day.DinnerPlace = request.DinnerPlace?.Trim() ?? string.Empty;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // ---- 6. APLICAR HOTEL A TODOS LOS DÍAS ----
        public async Task<bool> ApplyLodgingToAllDaysAsync(
            ApplyLodgingAllDaysRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var days = await _context.Set<Persistence.ItineraryDay>()
                .Include(d => d.IdItineraryNavigation)
                .Where(d => d.IdItinerary == request.IdItinerary && d.IdItineraryNavigation.IdAccount == request.IdAccount)
                .ToListAsync(cancellationToken);

            if (!days.Any()) return false;

            string cleanLodging = request.LodgingName?.Trim() ?? string.Empty;
            foreach (var day in days)
            {
                day.LodgingName = cleanLodging;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // ---- 7. ELIMINAR DÍA Y REENUMERAR ----
        public async Task<bool> DeleteDayAsync(
            int idItineraryDay,
            int idAccount,
            CancellationToken cancellationToken = default)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var day = await _context.Set<Persistence.ItineraryDay>()
                    .Include(d => d.IdItineraryNavigation)
                    .Include(d => d.ItineraryItems)
                    .FirstOrDefaultAsync(
                        d => d.IdItineraryDay == idItineraryDay && d.IdItineraryNavigation.IdAccount == idAccount,
                        cancellationToken);

                if (day == null) return false;

                int idItinerary = day.IdItinerary;

                if (day.ItineraryItems.Any())
                {
                    _context.Set<Persistence.ItineraryItem>().RemoveRange(day.ItineraryItems);
                }

                _context.Set<Persistence.ItineraryDay>().Remove(day);
                await _context.SaveChangesAsync(cancellationToken);

                var remainingDays = await _context.Set<Persistence.ItineraryDay>()
                    .Where(d => d.IdItinerary == idItinerary)
                    .OrderBy(d => d.DayNumber)
                    .ToListAsync(cancellationToken);

                var itinerary = await _context.Set<Persistence.Itinerary>()
                    .FirstOrDefaultAsync(i => i.IdItinerary == idItinerary, cancellationToken);

                for (int i = 0; i < remainingDays.Count; i++)
                {
                    remainingDays[i].DayNumber = i + 1;
                    if (itinerary != null)
                    {
                        remainingDays[i].Date = itinerary.StartDate.AddDays(i);
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                Console.WriteLine($"[TingoGo Error] Error al eliminar día: {ex.Message}");
                throw;
            }
        }

        // ---- 8. AGREGAR ATRACTIVO A UN DÍA ----
        public async Task<ItineraryItemDto?> AddItemAsync(
            AddItineraryItemRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var day = await _context.Set<Persistence.ItineraryDay>()
                .Include(d => d.IdItineraryNavigation)
                .FirstOrDefaultAsync(
                    d => d.IdItineraryDay == request.IdItineraryDay && d.IdItineraryNavigation.IdAccount == request.IdAccount,
                    cancellationToken);

            if (day == null) return null;

            var place = await _context.Set<Persistence.Place>()
                .Include(p => p.ImagePlaces)
                .FirstOrDefaultAsync(p => p.IdPlace == request.IdPlace, cancellationToken);

            if (place == null) return null;

            var maxOrder = await _context.Set<Persistence.ItineraryItem>()
                .Where(i => i.IdItineraryDay == request.IdItineraryDay)
                .Select(i => (int?)i.ItemOrder)
                .MaxAsync(cancellationToken) ?? 0;

            var newItem = new Persistence.ItineraryItem
            {
                IdItinerary = day.IdItinerary,
                IdItineraryDay = day.IdItineraryDay,
                IdPlace = place.IdPlace,
                ItemOrder = maxOrder + 1,
                StartTime = request.StartTime ?? new TimeOnly(9, 0),
                EndTime = request.EndTime ?? new TimeOnly(11, 30)
            };

            await _context.Set<Persistence.ItineraryItem>().AddAsync(newItem, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new ItineraryItemDto
            {
                IdItineraryItem = newItem.IdItineraryItem,
                IdItineraryDay = newItem.IdItineraryDay,
                IdItinerary = newItem.IdItinerary,
                IdPlace = place.IdPlace,
                PlaceTitle = place.Name,
                Ubication = place.Ubication,
                ImageUrl = place.ImagePlaces
                    .OrderByDescending(img => img.IsMain)
                    .Select(img => img.UrlImage)
                    .FirstOrDefault(),
                CostAdult = place.CostAdult,
                ItemOrder = newItem.ItemOrder,
                StartTime = newItem.StartTime,
                EndTime = newItem.EndTime
            };
        }

        // ---- 9. ACTUALIZAR HORARIO DE UN ÍTEM ----
        public async Task<bool> UpdateItemScheduleAsync(
            UpdateItemScheduleRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var item = await _context.Set<Persistence.ItineraryItem>()
                .Include(i => i.IdItineraryNavigation)
                .FirstOrDefaultAsync(
                    i => i.IdItineraryItem == request.IdItineraryItem && i.IdItineraryNavigation.IdAccount == request.IdAccount,
                    cancellationToken);

            if (item == null) return false;

            item.StartTime = request.StartTime;
            item.EndTime = request.EndTime;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // ---- 10. REORDENAR ÍTEMS EN UN DÍA ----
        public async Task<bool> ReorderItemsAsync(
            ReorderItineraryItemsRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var items = await _context.Set<Persistence.ItineraryItem>()
                .Include(i => i.IdItineraryNavigation)
                .Where(i => i.IdItineraryDay == request.IdItineraryDay && i.IdItineraryNavigation.IdAccount == request.IdAccount)
                .ToListAsync(cancellationToken);

            if (!items.Any()) return false;

            for (int index = 0; index < request.OrderedItemIds.Count; index++)
            {
                var item = items.FirstOrDefault(x => x.IdItineraryItem == request.OrderedItemIds[index]);
                if (item != null)
                {
                    item.ItemOrder = index + 1;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // ---- 11. ELIMINAR ÍTEM Y REORDENAR ----
        public async Task<bool> DeleteItemAsync(
            int idItineraryItem,
            int idAccount,
            CancellationToken cancellationToken = default)
        {
            var item = await _context.Set<Persistence.ItineraryItem>()
                .Include(i => i.IdItineraryNavigation)
                .FirstOrDefaultAsync(
                    i => i.IdItineraryItem == idItineraryItem && i.IdItineraryNavigation.IdAccount == idAccount,
                    cancellationToken);

            if (item == null) return false;

            int idDay = item.IdItineraryDay;
            _context.Set<Persistence.ItineraryItem>().Remove(item);
            await _context.SaveChangesAsync(cancellationToken);

            var remainingItems = await _context.Set<Persistence.ItineraryItem>()
                .Where(i => i.IdItineraryDay == idDay)
                .OrderBy(i => i.ItemOrder)
                .ToListAsync(cancellationToken);

            for (int i = 0; i < remainingItems.Count; i++)
            {
                remainingItems[i].ItemOrder = i + 1;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}