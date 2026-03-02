// File: Interfaces/IAuthService.cs
using System.Threading.Tasks;
// Aliases to nested DTOs
using AuthReq = TicketWebApp.Models.DTOs.AuthDtos.CheckUserRequestDto;
using AuthRes = TicketWebApp.Models.DTOs.AuthDtos.CheckUserResponseDto;
using RegReq = TicketWebApp.Models.DTOs.AuthDtos.RegisterUserRequestDto;
using RegRes = TicketWebApp.Models.DTOs.AuthDtos.RegisterUserResponseDto;

namespace TicketWebApp.Interfaces
{
    public interface IAuthService
    {
        Task<AuthRes> LoginAsync(AuthReq request);
        Task<RegRes> RegisterAsync(RegReq request);
    }
}