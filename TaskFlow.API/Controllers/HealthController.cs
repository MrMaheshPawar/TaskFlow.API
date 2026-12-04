using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        [HttpGet]
        public IActionResult CheckHealth()
        {
            return Ok(new
            {
                Status = "TaskFlow API is running!",
                Developer = "Mahesh Pawar",
                Framework = ".NET 9.0",
                Timestamp = DateTime.Now
            });
        }
        [HttpGet("info")]
        public IActionResult GetProjectInfo()
        {
            return Ok(new
            {
                project = "TaskFlow",
                Role    = ".Net Full Stack Developer",
                Day     = 1
            });
        }
    }
}