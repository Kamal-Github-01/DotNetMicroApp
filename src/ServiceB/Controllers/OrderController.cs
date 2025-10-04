using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceB.Authorization;

namespace ServiceB.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : ControllerBase
    {
        [Authorize(Policy = "TenantPolicy")]
        [HttpGet("secure-orders")]
        public IActionResult GetSecureOrders()
        {
            return Ok(new [] { "Order1", "Order2" });
        }
    }
}
