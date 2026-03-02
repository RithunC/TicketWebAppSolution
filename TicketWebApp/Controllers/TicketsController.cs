using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TicketWebApp.Interfaces;
using TicketWebApp.Models.DTOs;
using static TicketWebApp.Models.DTOs.TicketAssignmentDtos;
using static TicketWebApp.Models.DTOs.TicketDtos;

namespace TicketWebApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TicketsController : ControllerBase
    {
        private readonly ITicketService _tickets;
        private readonly IAutoAssignmentService _autoAssign;

        public TicketsController(ITicketService tickets, IAutoAssignmentService autoAssign)
        {
            _tickets = tickets;
            _autoAssign = autoAssign;
        }

        private long CurrentUserIdOr(long fallback = 1)
        {
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return long.TryParse(id, out var uid) ? uid : fallback;
        }

        // POST api/tickets
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] TicketCreateDto dto,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null
        )
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // ❌ Requesters are NOT allowed to select assignee during create
           

            // Creator = caller (from header or claims)
            long currentUserId = xUserId ?? CurrentUserIdOr(1);

            var created = await _tickets.CreateAsync(currentUserId, dto);

            // Always auto-assign on create (least-loaded agent)
            var autoAssigned = await _autoAssign.AutoAssignAsync(created.Id, currentUserId, new TicketAutoAssignRequestDto
            {
                DepartmentId = created.DepartmentId,
                CategoryId = created.CategoryId,
                Note = "Auto-assign on ticket create"
            });

            // If no eligible agent, it's okay to leave unassigned. You can decide if you want to return 202 or 201.
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        // GET api/tickets/{id}
        [HttpGet("{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            var t = await _tickets.GetAsync(id);
            return t == null ? NotFound() : Ok(t);
        }

        [HttpPost("query")]
        public async Task<IActionResult> Query([FromBody] TicketQueryDto query)
        {
            var result = await _tickets.QueryAsync(query);
            return Ok(result);
        }

        // PATCH api/tickets/{id}
        [HttpPatch("{id:long}")]
        public async Task<IActionResult> Update(long id, [FromBody] TicketUpdateDto dto)
        {
            var updated = await _tickets.UpdateAsync(id, dto);
            return updated == null ? NotFound() : Ok(updated);
        }

        // POST api/tickets/{id}/assign
        [HttpPost("{id:long}/assign")]
        public async Task<IActionResult> Assign(
            long id,
            [FromBody] TicketAssignRequestDto dto,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null
        )
        {
            var currentUserId = xUserId ?? CurrentUserIdOr();
            var res = await _tickets.AssignAsync(id, currentUserId, dto);
            return res == null ? NotFound() : Ok(res);
        }

        // POST api/tickets/{id}/auto-assign
        [HttpPost("{id:long}/auto-assign")]
        public async Task<IActionResult> AutoAssign(
            long id,
            [FromBody] TicketAutoAssignRequestDto dto,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null
        )
        {
            var currentUserId = xUserId ?? CurrentUserIdOr();
            var res = await _autoAssign.AutoAssignAsync(id, currentUserId, dto);
            return res == null ? NotFound("No eligible agent found") : Ok(res);
        }

        // POST api/tickets/{id}/status
        [HttpPost("{id:long}/status")]
        public async Task<IActionResult> UpdateStatus(
            long id,
            [FromBody] TicketStatusUpdateDto dto,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null
        )
        {
            var currentUserId = xUserId ?? CurrentUserIdOr();
            var ok = await _tickets.UpdateStatusAsync(id, currentUserId, dto);
            return ok ? Ok() : NotFound();
        }
    }
}