using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Queries
{
    public record GetActiveBusinessesByPlaceQuery(int IdPlace) : IRequest<Result<List<BusinessDto>>>;

    public class GetActiveBusinessesByPlaceQueryHandler : IRequestHandler<GetActiveBusinessesByPlaceQuery, Result<List<BusinessDto>>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public GetActiveBusinessesByPlaceQueryHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<List<BusinessDto>>> Handle(GetActiveBusinessesByPlaceQuery request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.IdPlace <= 0)
                    return Result<List<BusinessDto>>.Failure("El identificador del lugar turístico no es válido.");

                var businesses = await _publicityRepository.GetActiveBusinessesByPlaceAsync(request.IdPlace);
                return Result<List<BusinessDto>>.Success(businesses);
            }
            catch (Exception ex)
            {
                return Result<List<BusinessDto>>.Failure($"Error al obtener los negocios vinculados al lugar: {ex.Message}");
            }
        }
    }
}