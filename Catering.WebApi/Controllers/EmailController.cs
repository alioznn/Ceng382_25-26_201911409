using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catering.WebApi.Dtos.Email;
using Catering.WebApi.Models.Enums;
using Catering.WebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catering.WebApi.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
[ApiController]
[Route("api/email")]
public class EmailController : ControllerBase
{
    private readonly IEmailService _emailService;

    public EmailController(IEmailService emailService)
    {
        _emailService = emailService;
    }

    private int? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : null;
    }

    [HttpPost("test")]
    public async Task<ActionResult<EmailSendOutcomeDto>> SendTest([FromBody] SendTestEmailRequestDto dto, CancellationToken ct)
    {
        var uid = TryGetUserId();

        var message = new EmailMessageDto
        {
            ToAddress = dto.Recipient.Trim(),
            Subject = dto.Subject.Trim(),
            Body = dto.Message
        };

        var outcome = await _emailService.SendAsync(message, uid, ct);
        return Ok(outcome);
    }
}
