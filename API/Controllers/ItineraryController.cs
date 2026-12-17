using Application.DTOs.Itineraries;
using Application.Features.Itinerary.Commands;
using Application.Features.Itinerary.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ItineraryController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ItineraryController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // 🔍 GET: api/itinerary/by-account/{idAccount}
        [HttpGet("by-account/{idAccount:int}")]
        public async Task<IActionResult> GetByAccount(int idAccount, [FromQuery] string? defaultTitle = null)
        {
            var result = await _mediator.Send(new GetItineraryByAccountQuery(idAccount, defaultTitle));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔄 PUT: api/itinerary/update-header
        [HttpPut("update-header")]
        public async Task<IActionResult> UpdateHeader([FromBody] UpdateItineraryHeaderRequestDto headerDto)
        {
            var result = await _mediator.Send(new UpdateItineraryHeaderCommand(headerDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // ➕ POST: api/itinerary/days/add
        [HttpPost("days/add")]
        public async Task<IActionResult> AddDay([FromBody] AddItineraryDayRequestDto dayDto)
        {
            var result = await _mediator.Send(new AddItineraryDayCommand(dayDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔄 PUT: api/itinerary/days/logistics
        [HttpPut("days/logistics")]
        public async Task<IActionResult> UpdateDayLogistics([FromBody] UpdateDayLogisticsRequestDto logisticsDto)
        {
            var result = await _mediator.Send(new UpdateDayLogisticsCommand(logisticsDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🏨 PUT: api/itinerary/days/apply-lodging-all
        [HttpPut("days/apply-lodging-all")]
        public async Task<IActionResult> ApplyLodgingToAllDays([FromBody] ApplyLodgingAllDaysRequestDto lodgingDto)
        {
            var result = await _mediator.Send(new ApplyLodgingAllDaysCommand(lodgingDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🗑️ DELETE: api/itinerary/days/{idItineraryDay}
        [HttpDelete("days/{idItineraryDay:int}")]
        public async Task<IActionResult> DeleteDay(int idItineraryDay, [FromQuery] int idAccount)
        {
            var result = await _mediator.Send(new DeleteItineraryDayCommand(idItineraryDay, idAccount));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // ➕ POST: api/itinerary/items/add
        [HttpPost("items/add")]
        public async Task<IActionResult> AddItem([FromBody] AddItineraryItemRequestDto itemDto)
        {
            var result = await _mediator.Send(new AddItineraryItemCommand(itemDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // ⏰ PUT: api/itinerary/items/schedule
        [HttpPut("items/schedule")]
        public async Task<IActionResult> UpdateItemSchedule([FromBody] UpdateItemScheduleRequestDto scheduleDto)
        {
            var result = await _mediator.Send(new UpdateItemScheduleCommand(scheduleDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🔀 PUT: api/itinerary/items/reorder
        [HttpPut("items/reorder")]
        public async Task<IActionResult> ReorderItems([FromBody] ReorderItineraryItemsRequestDto reorderDto)
        {
            var result = await _mediator.Send(new ReorderItineraryItemsCommand(reorderDto));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // 🗑️ DELETE: api/itinerary/items/{idItineraryItem}
        [HttpDelete("items/{idItineraryItem:int}")]
        public async Task<IActionResult> DeleteItem(int idItineraryItem, [FromQuery] int idAccount)
        {
            var result = await _mediator.Send(new DeleteItineraryItemCommand(idItineraryItem, idAccount));

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }
    }
}