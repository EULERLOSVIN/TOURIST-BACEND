using Application.DTOs.Configuration;
using Application.Features.Configuration.Commands;
using Application.Features.Configuration.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ConfigurationController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ConfigurationController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // 🔍 GET: api/configuration
        [HttpGet]
        public async Task<IActionResult> GetConfig()
        {
            // Despachamos la Query al bus de MediatR para obtener la configuración guardada
            var result = await _mediator.Send(new GetSystemConfigQuery());

            if (result.IsSuccess)
            {
                return Ok(result); // Estado HTTP 200 con tu wrapper Result<SystemConfigDto>
            }

            return BadRequest(result); // Estado HTTP 400 con el mensaje de error encapsulado
        }

        // 🖼️ POST: api/configuration/save-hero
        [HttpPost("save-hero")]
        public async Task<IActionResult> SaveHero([FromBody] SaveHeroConfigDto requestDto)
        {
            // Despachamos el Command para guardar/actualizar la Tarjeta 1 (Portada Principal)
            var result = await _mediator.Send(new SaveHeroConfigCommand(requestDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Código HTTP 200 con tu Result<bool> exitoso
            }

            return BadRequest(result); // Código HTTP 400 con la excepción estructurada
        }

        // 🔐 POST: api/configuration/save-login-bg
        [HttpPost("save-login-bg")]
        public async Task<IActionResult> SaveLoginBg([FromBody] SaveLoginBgConfigDto requestDto)
        {
            // Despachamos el Command para guardar/actualizar la Tarjeta 2 (Fondo de Login)
            var result = await _mediator.Send(new SaveLoginBgConfigCommand(requestDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Código HTTP 200 con tu Result<bool> exitoso
            }

            return BadRequest(result); // Código HTTP 400 con el mensaje de error encapsulado
        }
    }
}