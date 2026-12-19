using FinChat.Application.Dtos.BankConnections;
using FinChat.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FinChat.Api.Controllers;

[ApiController]
[Route("api/bank-connections")]
public class BankConnectionController : ControllerBase
{
    private readonly IBankConnectionService _bankConnectionService;

    public BankConnectionController(IBankConnectionService bankConnectionService)
    {
        _bankConnectionService = bankConnectionService;
    }

    [HttpPost("connect-token")]
    public async Task<ActionResult<ConnectTokenResponse>> CreateConnectToken(CancellationToken ct)
        => Ok(await _bankConnectionService.CreateConnectTokenAsync(ct));

    [HttpGet]
    public async Task<ActionResult<BankConnectionResponse>> GetCurrent(CancellationToken ct)
        => Ok(await _bankConnectionService.GetCurrentAsync(ct));

    [HttpPost]
    public async Task<ActionResult<BankConnectionResponse>> Connect(CreateBankConnectionRequest request, CancellationToken ct)
    {
        var connection = await _bankConnectionService.ConnectAsync(request, ct);
        return CreatedAtAction(nameof(GetCurrent), connection);
    }

    [HttpPost("sync")]
    public async Task<ActionResult<BankConnectionResponse>> Sync(CancellationToken ct)
        => Ok(await _bankConnectionService.SyncAsync(ct));
}
