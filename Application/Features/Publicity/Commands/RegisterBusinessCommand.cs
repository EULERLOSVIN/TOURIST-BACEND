using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Commands
{
    public record RegisterBusinessCommand(RegisterBusinessRequestDto BusinessDto) : IRequest<Result<bool>>;

    public class RegisterBusinessCommandHandler : IRequestHandler<RegisterBusinessCommand, Result<bool>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public RegisterBusinessCommandHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<bool>> Handle(RegisterBusinessCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.BusinessDto.Name))
                    return Result<bool>.Failure("El nombre del negocio patrocinado es obligatorio.");

                if (string.IsNullOrWhiteSpace(request.BusinessDto.OwnerName))
                    return Result<bool>.Failure("El nombre del propietario o responsable es obligatorio.");

                if (string.IsNullOrWhiteSpace(request.BusinessDto.WhatsappNumber))
                    return Result<bool>.Failure("El número de WhatsApp es obligatorio.");

                if (request.BusinessDto.IdBusinessCategory <= 0)
                    return Result<bool>.Failure("Debe seleccionar una categoría válida de negocio.");

                if (request.BusinessDto.MonthlyFee < 0)
                    return Result<bool>.Failure("La tarifa mensual no puede ser negativa.");

                var isSuccess = await _publicityRepository.RegisterBusinessAsync(request.BusinessDto);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo registrar el negocio patrocinado.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al registrar el negocio patrocinado: {ex.Message}");
            }
        }
    }
}