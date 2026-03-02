// File: Controllers/AuthenticationController.cs
using Microsoft.AspNetCore.Mvc;
using TicketWebApp.Interfaces;
// Aliases for nested DTOs
using AuthReq = TicketWebApp.Models.DTOs.AuthDtos.CheckUserRequestDto;
using RegReq = TicketWebApp.Models.DTOs.AuthDtos.RegisterUserRequestDto;

namespace TicketWebApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        private readonly IAuthService _auth;

        public AuthenticationController(IAuthService auth)
        {
            _auth = auth;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AuthReq dto)
        {
            var result = await _auth.LoginAsync(dto);
            if (!result.IsValid) return Unauthorized("Invalid username or password");
            return Ok(result);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegReq dto)
        {
            var result = await _auth.RegisterAsync(dto);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }
    }
}