using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Commands
{
    public record RegisterBusinessCategoryCommand(RegisterBusinessCategoryRequestDto CategoryDto) : IRequest<Result<bool>>;

    public class RegisterBusinessCategoryCommandHandler : IRequestHandler<RegisterBusinessCategoryCommand, Result<bool>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public RegisterBusinessCategoryCommandHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<bool>> Handle(RegisterBusinessCategoryCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.CategoryDto.Name))
                    return Result<bool>.Failure("El nombre de la categoría es obligatorio.");

                var isSuccess = await _publicityRepository.RegisterBusinessCategoryAsync(request.CategoryDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("Ya existe una categoría con ese nombre o no pudo registrarse.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al registrar la categoría: {ex.Message}");
            }
        }
    }
}