namespace FinChat.Application.Dtos.BankTransactions;

// OpeningBalance: saldo das contas antes do primeiro dia do mes; null quando o mes e anterior ao
// historico guardado, porque nao ha como saber o saldo
public record BankStatementResponse(decimal? OpeningBalance, List<BankTransactionResponse> Transactions);

// Type: "CREDIT" (entrada) ou "DEBIT" (saida); Amount e sempre positivo
// IsRdb: aplicacao ou resgate de RDB, que fica fora dos totais de entradas e saidas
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
    string? CounterpartyName,
    bool IsRdb);
