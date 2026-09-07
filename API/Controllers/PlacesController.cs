using Application.DTOs.Places;
using Application.Features.Place.Commands;
using Application.Features.Place.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlacesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PlacesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories()
        {
            // Despachamos la Query al bus de MediatR para ejecutar el Handler de forma desacoplada
            var result = await _mediator.Send(new GetPlacesCategoriesQuery());

            if (result.IsSuccess)
            {
                return Ok(result); // Estado HTTP 200 con tu wrapper Result<List<CategoryLookupDto>>
            }

            return BadRequest(result); // Estado HTTP 400 con el mensaje de error encapsulado
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterPlaceRequestDto registerDto)
        {
            // Enviamos el RegisterPlaceCommand al Handler desacoplado a través de MediatR
            var result = await _mediator.Send(new RegisterPlaceCommand(registerDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Retorna código HTTP 200 con tu Result<bool> exitoso
            }

            return BadRequest(result); // Retorna código HTTP 400 con el mensaje estructurado del error
        }

        // 🔍 GET: api/places/list?searchTerm=cueva&idCategoryOfPlace=1&pageNumber=1&pageSize=10
        [HttpGet("list")]
        public async Task<IActionResult> GetPagedPlaces([FromQuery] PlaceFilterRequestDto filter)
        {
            // Despachamos la Query al bus de MediatR para ejecutar el Handler de forma limpia
            var result = await _mediator.Send(new GetPagedPlacesQuery(filter));

            if (result.IsSuccess)
            {
                return Ok(result); // Devuelve estandarizado tu Result<PagedResultDto<PlaceDetailsDto>>
            }

            return BadRequest(result); // Estado HTTP 400 con el mensaje de excepción encapsulado
        }

        // 🔄 PUT: api/places/update
        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UpdatePlaceRequestDto updateDto)
        {
            // Despachamos el UpdatePlaceCommand al Handler a través de MediatR
            var result = await _mediator.Send(new UpdatePlaceCommand(updateDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Código HTTP 200 con tu wrapper Result<bool> exitoso
            }

            return BadRequest(result); // Código HTTP 400 con el error capturado e inyectado
        }

        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            // Despachamos el DeletePlaceCommand a MediatR pasando el ID del parámetro
            var result = await _mediator.Send(new DeletePlaceCommand(id));

            if (result.IsSuccess)
            {
                return Ok(result); // Código HTTP 200 con tu wrapper Result<bool> exitoso
            }

            return BadRequest(result); // Código HTTP 400 con el mensaje de error encapsulado
        }

        [HttpGet("tourist-list")]
        public async Task<IActionResult> GetTouristPagedPlaces([FromQuery] TouristPlaceFilterRequestDto filter)
        {
            // Despachamos la Query al bus de MediatR para ejecutar el Handler público con comentarios
            var result = await _mediator.Send(new GetTouristPagedPlacesQuery(filter));

            if (result.IsSuccess)
            {
                return Ok(result); // Devuelve estandarizado tu Result<PagedResultDto<TouristPlaceDetailsDto>>
            }

            return BadRequest(result); // Estado HTTP 400 con la excepción o mensaje controlado del Handler
        }

        // 🚀 POST: api/places/add-comment
        [HttpPost("add-comment")]
        public async Task<IActionResult> AddComment([FromBody] AddCommentRequestDto commentDto)
        {
            var result = await _mediator.Send(new AddPlaceCommentCommand(commentDto));

            if (result.IsSuccess)
            {
                return Ok(result); // Código HTTP 200 con tu wrapper Result<bool> exitoso
            }

            return BadRequest(result); // Código HTTP 400 con la traza controlada del error
        }
    }
}