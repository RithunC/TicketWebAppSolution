using Microsoft.AspNetCore.Mvc;
using TicketWebApp.Interfaces;

namespace TicketWebApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _users;

        public UsersController(IUserService users)
        {
            _users = users;
        }

        // GET api/users/{id}
        [HttpGet("{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            var u = await _users.GetAsync(id);
            return u == null ? NotFound() : Ok(u);
        }

        // GET api/users/agents?departmentId=1
        [HttpGet("agents")]
        public async Task<IActionResult> GetAgents([FromQuery] int? departmentId = null)
        {
            var list = await _users.GetAgentsAsync(departmentId);
            return Ok(list);
        }
    }
}