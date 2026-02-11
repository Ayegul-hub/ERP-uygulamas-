using ERPServer.Application.Features.Auth.Login;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TS.Result;

namespace ERPServer.WebAPI.Controllers;

[Route("api/[controller]/[action]")]
[ApiController]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IMediator mediator, ILogger<AuthController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginCommand request, CancellationToken cancellationToken)
    {
        // 1️⃣ Request null kontrolü (model binding başarısız olursa)
        if (request is null)
        {
            var badRequest = Result<LoginCommandResponse>.Failure(400, "Giriş bilgileri gönderilmedi.");
            return StatusCode(400, badRequest);
        }

        var response = await _mediator.Send(request, cancellationToken);

        // 2️⃣ Response null olmamalı; olursa 500 dön
        if (response is null)
        {
            _logger.LogError("Login: Handler null yanıt döndü.");
            var serverError = Result<LoginCommandResponse>.Failure(500, "Sunucu yanıt vermedi.");
            return StatusCode(500, serverError);
        }

        // 3️⃣ Hata durumlarını backend konsoluna yaz (debug için)
        if (response.StatusCode >= 400)
        {
            var errorMsg = response.ErrorMessages != null && response.ErrorMessages.Count > 0
                ? string.Join(" | ", response.ErrorMessages)
                : "Hata mesajı yok";
            _logger.LogWarning("Login {StatusCode} - Mesaj: {Error}", response.StatusCode, errorMsg);
        }

        return StatusCode(response.StatusCode, response);
    }
}
