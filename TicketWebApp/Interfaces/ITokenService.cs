// Alias for your nested DTO
using TokenPayload = TicketWebApp.Models.DTOs.AuthDtos.TokenPayloadDto;

namespace TicketWebApp.Interfaces
{
    public interface ITokenService
    {
        string CreateToken(TokenPayload payload);
    }
}
