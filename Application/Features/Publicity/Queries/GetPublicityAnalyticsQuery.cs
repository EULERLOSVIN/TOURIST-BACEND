using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Queries
{
    public record GetPublicityAnalyticsQuery() : IRequest<Result<PublicityAnalyticsDto>>;

    public class GetPublicityAnalyticsQueryHandler : IRequestHandler<GetPublicityAnalyticsQuery, Result<PublicityAnalyticsDto>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public GetPublicityAnalyticsQueryHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<PublicityAnalyticsDto>> Handle(GetPublicityAnalyticsQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var analytics = await _publicityRepository.GetPublicityAnalyticsAsync();
                return Result<PublicityAnalyticsDto>.Success(analytics);
            }
            catch (Exception ex)
            {
                return Result<PublicityAnalyticsDto>.Failure($"Error al obtener la analítica de publicidad: {ex.Message}");
            }
        }
    }
}