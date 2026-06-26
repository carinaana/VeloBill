using Microsoft.AspNetCore.Mvc;
using TransportApp.Core.Interfaces;
using Microsoft.AspNetCore.Http;

namespace TransportApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RouteCalculatorController : ControllerBase
    {
        private readonly IRouteCalculatorService _routeService;

        public RouteCalculatorController(IRouteCalculatorService routeService)
        {
            _routeService = routeService;
        }

        [HttpGet("distance")]
        public async Task<ActionResult> GetDistance(string start, string end)
        {
            try
            {
                var distanceKm = await _routeService.CalculateDistanceKmAsync(start, end);

                return Ok(new
                {
                    StartPoint = start,
                    EndPoint = end,
                    DistanceKm = distanceKm
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
    }
}
