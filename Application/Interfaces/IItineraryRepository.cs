using Application.DTOs.Itineraries;

namespace Application.Interfaces
{
    public interface IItineraryRepository
    {
        Task<ItineraryDetailsDto?> GetItineraryByAccountAsync(int idAccount, CancellationToken cancellationToken = default);
        Task<ItineraryDetailsDto> GetOrCreateItineraryByAccountAsync(int idAccount, string? defaultTitle = null, CancellationToken cancellationToken = default);
        Task<bool> UpdateItineraryHeaderAsync(UpdateItineraryHeaderRequestDto request, CancellationToken cancellationToken = default);

        Task<ItineraryDayDto?> AddDayAsync(AddItineraryDayRequestDto request, CancellationToken cancellationToken = default);
        Task<bool> UpdateDayLogisticsAsync(UpdateDayLogisticsRequestDto request, CancellationToken cancellationToken = default);
        Task<bool> ApplyLodgingToAllDaysAsync(ApplyLodgingAllDaysRequestDto request, CancellationToken cancellationToken = default);
        Task<bool> DeleteDayAsync(int idItineraryDay, int idAccount, CancellationToken cancellationToken = default);

        Task<ItineraryItemDto?> AddItemAsync(AddItineraryItemRequestDto request, CancellationToken cancellationToken = default);
        Task<bool> UpdateItemScheduleAsync(UpdateItemScheduleRequestDto request, CancellationToken cancellationToken = default);
        Task<bool> ReorderItemsAsync(ReorderItineraryItemsRequestDto request, CancellationToken cancellationToken = default);
        Task<bool> DeleteItemAsync(int idItineraryItem, int idAccount, CancellationToken cancellationToken = default);
    }
}