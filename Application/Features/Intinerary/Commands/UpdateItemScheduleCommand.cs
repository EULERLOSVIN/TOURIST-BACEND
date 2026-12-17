using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record UpdateItemScheduleCommand(UpdateItemScheduleRequestDto ScheduleDto)
        : IRequest<Result<bool>>;

    public class UpdateItemScheduleCommandHandler : IRequestHandler<UpdateItemScheduleCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public UpdateItemScheduleCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(UpdateItemScheduleCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.ScheduleDto.IdItineraryItem <= 0 || request.ScheduleDto.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del ítem y de la cuenta son obligatorios.");

                var isSuccess = await _itineraryRepository.UpdateItemScheduleAsync(request.ScheduleDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo actualizar el horario del atractivo.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al actualizar el horario: {ex.Message}");
            }
        }
    }
}