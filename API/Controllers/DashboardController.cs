using Application.Features.Dashboard.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DashboardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // 🔍 GET: api/dashboard/metrics
        [HttpGet("metrics")]
        public async Task<IActionResult> GetMetrics()
        {
            var result = await _mediator.Send(new GetDashboardMetricsQuery());

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }
    }
}