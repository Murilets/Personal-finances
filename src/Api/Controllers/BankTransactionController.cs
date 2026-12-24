using FinChat.Application.Dtos.BankTransactions;
using FinChat.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FinChat.Api.Controllers;

[ApiController]
[Route("api/bank-transactions")]
public class BankTransactionController : ControllerBase
{
    private readonly IBankTransactionService _bankTransactionService;

    public BankTransactionController(IBankTransactionService bankTransactionService)
    {
        _bankTransactionService = bankTransactionService;
    }

    [HttpGet]
    public async Task<ActionResult<List<BankTransactionResponse>>> GetByMonth([FromQuery] int year, [FromQuery] int month, CancellationToken ct)
        => Ok(await _bankTransactionService.GetByMonthAsync(year, month, ct));
}
