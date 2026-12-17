using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Queries
{
    public record GetActiveGlobalBusinessesQuery() : IRequest<Result<List<BusinessDto>>>;

    public class GetActiveGlobalBusinessesQueryHandler : IRequestHandler<GetActiveGlobalBusinessesQuery, Result<List<BusinessDto>>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public GetActiveGlobalBusinessesQueryHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<List<BusinessDto>>> Handle(GetActiveGlobalBusinessesQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var businesses = await _publicityRepository.GetActiveGlobalBusinessesAsync();
                return Result<List<BusinessDto>>.Success(businesses);
            }
            catch (Exception ex)
            {
                return Result<List<BusinessDto>>.Failure($"Error al obtener los negocios patrocinados generales: {ex.Message}");
            }
        }
    }
}