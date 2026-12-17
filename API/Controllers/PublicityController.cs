using Application.DTOs.Publicity;
using Application.Features.Publicity.Commands;
using Application.Features.Publicity.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PublicityController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PublicityController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // 📋 GET: api/publicity/categories
        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetBusinessCategoriesQuery(), cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // ➕ POST: api/publicity/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterBusinessRequestDto registerDto)
        {
            var result = await _mediator.Send(new RegisterBusinessCommand(registerDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔍 GET: api/publicity/list?searchTerm=hotel&idBusinessCategory=1&state=true&pageNumber=1&pageSize=10
        [HttpGet("list")]
        public async Task<IActionResult> GetPagedBusinesses([FromQuery] BusinessFilterRequestDto filter)
        {
            var result = await _mediator.Send(new GetPagedBusinessesQuery(filter));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔄 PUT: api/publicity/update
        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UpdateBusinessRequestDto updateDto)
        {
            var result = await _mediator.Send(new UpdateBusinessCommand(updateDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔀 PATCH: api/publicity/toggle-state/{id}
        [HttpPatch("toggle-state/{id}")]
        public async Task<IActionResult> ToggleState(int id)
        {
            var result = await _mediator.Send(new ToggleBusinessStateCommand(id));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🗑️ DELETE: api/publicity/delete/{id}
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _mediator.Send(new DeleteBusinessCommand(id));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 📊 GET: api/publicity/analytics
        [HttpGet("analytics")]
        public async Task<IActionResult> GetAnalytics()
        {
            var result = await _mediator.Send(new GetPublicityAnalyticsQuery());

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🌐 GET: api/publicity/global-sponsors
        [HttpGet("global-sponsors")]
        public async Task<IActionResult> GetGlobalSponsors()
        {
            var result = await _mediator.Send(new GetActiveGlobalBusinessesQuery());

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 📍 GET: api/publicity/by-place/{idPlace}
        [HttpGet("by-place/{idPlace}")]
        public async Task<IActionResult> GetByPlace(int idPlace)
        {
            var result = await _mediator.Send(new GetActiveBusinessesByPlaceQuery(idPlace));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // ➕ POST: api/publicity/categories/register
        [HttpPost("categories/register")]
        public async Task<IActionResult> RegisterCategory([FromBody] RegisterBusinessCategoryRequestDto categoryDto, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new RegisterBusinessCategoryCommand(categoryDto), cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔄 PUT: api/publicity/categories/update
        [HttpPut("categories/update")]
        public async Task<IActionResult> UpdateCategory([FromBody] UpdateBusinessCategoryRequestDto categoryDto, CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new UpdateBusinessCategoryCommand(categoryDto), cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // ⚡ GET: api/publicity/initial-data?pageNumber=1&pageSize=10
        [HttpGet("initial-data")]
        public async Task<IActionResult> GetInitialData(
            [FromQuery] BusinessFilterRequestDto filter,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetPublicityInitialDataQuery(filter), cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }
    }
}