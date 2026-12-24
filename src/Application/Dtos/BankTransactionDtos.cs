namespace FinChat.Application.Dtos.BankTransactions;

// Type: "CREDIT" (entrada) ou "DEBIT" (saida); Amount e sempre positivo
public record BankTransactionResponse(
    Guid Id,
    Guid BankAccountId,
    string AccountName,
    string Description,
    decimal Amount,
    string Type,
    bool IsPending,
    DateTime Date,
    string? PaymentMethod,
    string? CounterpartyName);
