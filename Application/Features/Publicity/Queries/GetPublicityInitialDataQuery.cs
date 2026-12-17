using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Queries
{
    public record GetPublicityInitialDataQuery(BusinessFilterRequestDto Filter)
        : IRequest<Result<PublicityInitialDataDto>>;

    public class GetPublicityInitialDataQueryHandler
        : IRequestHandler<GetPublicityInitialDataQuery, Result<PublicityInitialDataDto>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public GetPublicityInitialDataQueryHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<PublicityInitialDataDto>> Handle(
            GetPublicityInitialDataQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                var filter = request.Filter ?? new BusinessFilterRequestDto();
                var initialData = await _publicityRepository.GetInitialDataAsync(filter, cancellationToken);

                return Result<PublicityInitialDataDto>.Success(initialData);
            }
            catch (Exception ex)
            {
                return Result<PublicityInitialDataDto>.Failure(
                    $"Error al cargar los datos iniciales de publicidad: {ex.Message}");
            }
        }
    }
}