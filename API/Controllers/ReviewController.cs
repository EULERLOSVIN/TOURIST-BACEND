using Application.DTOs.Places;
using Application.Features.Review.Commands;
using Application.Features.Review.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ReviewController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // 🔍 GET: api/review/list?searchTerm=alejandro&state=Pendiente&pageNumber=1&pageSize=10
        [HttpGet("list")]
        public async Task<IActionResult> GetPagedComments([FromQuery] CommentFilterRequestDto filter)
        {
            // Despachamos la Query a MediatR para obtener las reseñas paginadas con filtros de moderación
            var result = await _mediator.Send(new GetPagedCommentsQuery(filter));

            if (result.IsSuccess)
            {
                return Ok(result); // Devuelve estandarizado tu Result<PagedResultDto<CommentModerationDto>>
            }

            return BadRequest(result); // Código HTTP 400 con el mensaje de error encapsulado
        }

        // ✅ PUT: api/review/approve/5
        [HttpPut("approve/{id}")]
        public async Task<IActionResult> Approve(int id)
        {
            // Enviamos el ApproveCommentCommand pasando el ID del parámetro
            var result = await _mediator.Send(new ApproveCommentCommand(id));

            if (result.IsSuccess)
            {
                return Ok(result); // Retorna código HTTP 200 con tu Result<bool> exitoso
            }

            return BadRequest(result); // Retorna código HTTP 400 con el mensaje estructurado del error
        }

        // 🗑️ DELETE: api/review/reject/5
        [HttpDelete("reject/{id}")]
        public async Task<IActionResult> Reject(int id)
        {
            // Despachamos el RejectCommentCommand a MediatR para eliminar físicamente de SQL Server
            var result = await _mediator.Send(new RejectCommentCommand(id));

            if (result.IsSuccess)
            {
                return Ok(result); // Código HTTP 200 con tu wrapper Result<bool> exitoso
            }

            return BadRequest(result); // Código HTTP 400 con el mensaje de excepción encapsulado
        }
    }
}