using Application.DTOs.Authentication;
using Application.Features.Authentication.Commands;
using Application.Features.Authentication.Queries;
using Application.Features.Workers.Queries.GetWorkersPageSummary;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AuthController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto loginDto)
        {
            // Enviamos el LoginCommand al Handler a través de MediatR
            var result = await _mediator.Send(new LoginCommand(loginDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Retorna código 200 con el DTO envuelto en tu Result
            }

            return BadRequest(result); // Retorna código 400 con el mensaje estructurado de error
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            // 1. Extraer el token JWT directamente de la cabecera de la petición
            string authorizationHeader = Request.Headers["Authorization"].ToString();

            if (string.IsNullOrEmpty(authorizationHeader) || !authorizationHeader.StartsWith("Bearer "))
            {
                return BadRequest(new { message = "No se proporcionó un token de autorización válido." });
            }

            // 2. Limpiar el prefijo 'Bearer ' para obtener solo la cadena del token
            string token = authorizationHeader.Replace("Bearer ", "").Trim();

            // 3. Enviar el comando al pipeline de MediatR
            var result = await _mediator.Send(new LogoutCommand(token));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // Agrega este endpoint dentro de tu AuthController existente
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto registerDto)
        {
            // Enviamos el RegisterCommand al Handler a través de MediatR
            var result = await _mediator.Send(new RegisterCommand(registerDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Retorna código 200 con tu Result<bool> estructurado exitoso
            }

            return BadRequest(result); // Retorna código 400 con el mensaje de error correspondiente
        }

        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UpdateUserRequestDto updateDto)
        {
            var result = await _mediator.Send(new UpdateUserCommand(updateDto));
            if (result.IsSuccess) return Ok(result);
            return BadRequest(result);
        }

        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _mediator.Send(new DeleteUserCommand(id));
            if (result.IsSuccess) return Ok(result);
            return BadRequest(result);
        }

        [HttpGet("details/{id}")]
        public async Task<IActionResult> GetDetails(int id)
        {
            // Usamos la Query estructurada para las consultas de lectura segura (R en CQRS)
            var result = await _mediator.Send(new GetUserDetailsQuery(id));
            if (result.IsSuccess) return Ok(result);
            return BadRequest(result);
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetPagedUsers([FromQuery] UserFilterRequestDto filter)
        {
            // Enviamos la Query estructurada a MediatR
            var result = await _mediator.Send(new GetPagedUsersQuery(filter));

            if (result.IsSuccess)
            {
                return Ok(result); // Devuelve estandarizado tu Result<PagedResultDto<UserDetailsDto>>
            }

            return BadRequest(result);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            // Despachamos el Query al bus de MediatR para ejecutar el Handler de forma desacoplada
            var result = await _mediator.Send(new GetWorkersPageSummaryQuery());

            if (result.IsSuccess)
            {
                return Ok(result); // Estado HTTP 200 con tu wrapper Result<WorkersPageSummaryDto>
            }

            return BadRequest(result); // Estado HTTP 400 con el mensaje de error encapsulado
        }
    }
}