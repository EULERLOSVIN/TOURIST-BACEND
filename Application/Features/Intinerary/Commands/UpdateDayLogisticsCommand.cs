using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record UpdateDayLogisticsCommand(UpdateDayLogisticsRequestDto LogisticsDto)
        : IRequest<Result<bool>>;

    public class UpdateDayLogisticsCommandHandler : IRequestHandler<UpdateDayLogisticsCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public UpdateDayLogisticsCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(UpdateDayLogisticsCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.LogisticsDto.IdItineraryDay <= 0 || request.LogisticsDto.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del día y de la cuenta son obligatorios.");

                var isSuccess = await _itineraryRepository.UpdateDayLogisticsAsync(request.LogisticsDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo actualizar el hospedaje y las comidas del día.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al guardar la logística del día: {ex.Message}");
            }
        }
    }
}