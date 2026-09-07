using Application.DTOs.Authentication;
using Application.DTOs.Places;

namespace Application.Interfaces
{
    public interface IPlaceRepository
    {
        Task<List<CategoryLookupDto>> GetPlacesCategoriesAsync(CancellationToken cancellationToken);
        Task<bool> RegisterPlaceAsync(RegisterPlaceRequestDto request);
        Task<PagedResultDto<PlaceDetailsDto>> GetPagedPlacesAsync(PlaceFilterRequestDto filter);
        Task<bool> UpdatePlaceAsync(UpdatePlaceRequestDto request);
        Task<bool> DeletePlaceAsync(int idPlace);
        Task<PagedResultDto<TouristPlaceDetailsDto>> GetTouristPagedPlacesAsync(TouristPlaceFilterRequestDto filter);
        Task<bool> AddPlaceCommentAsync(AddCommentRequestDto request);
    }
}