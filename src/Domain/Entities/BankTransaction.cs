namespace FinChat.Domain.Entities;

using System.Text.RegularExpressions;
using FinChat.Domain.Exceptions;

public enum BankTransactionType
{
    Credit,
    Debit
}

// Movimentacao real da conta corrente, importada da Pluggy. Nao tem vinculo com Expense,
// que e o gasto lancado manualmente pelo usuario.
public class BankTransaction
{
    public const int DescriptionMaxLength = 500;
    public const int CounterpartyMaxLength = 200;

    // A Pluggy nao tem um campo que identifique aplicacao em RDB, entao a pista e a descricao do
    // banco ("Aplicação RDB" / "Resgate RDB"). O "^" evita marcar um Pix para alguem com "RDB" no nome.
    private static readonly Regex RdbDescription = new(
        @"^(aplica[cç][aã]o|resgate)\b.*\brdb\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public Guid Id { get; private set; }
    public Guid BankAccountId { get; private set; }
    public BankAccount BankAccount { get; private set; } = null!;
    public string PluggyTransactionId { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    // sempre positivo; a direcao vem de Type
    public decimal Amount { get; private set; }
    public BankTransactionType Type { get; private set; }
    public bool IsPending { get; private set; }
    // dia no calendario brasileiro, gravado como meia-noite UTC (mesma convencao de Expense)
    public DateTime Date { get; private set; }
    // instante informado pelo banco, usado para ordenar
    public DateTime OccurredAt { get; private set; }
    public string? PaymentMethod { get; private set; }
    public string? CounterpartyName { get; private set; }
    // dinheiro que so mudou de lugar: nao e entrada nem saida de verdade
    public bool IsRdb => RdbDescription.IsMatch(Description);

    private BankTransaction()
    {
    }

    public static BankTransaction Create(
        Guid bankAccountId,
        string pluggyTransactionId,
        string description,
        decimal amount,
        BankTransactionType type,
        bool isPending,
        DateTime date,
        DateTime occurredAt,
        string? paymentMethod = null,
        string? counterpartyName = null)
    {
        if (string.IsNullOrWhiteSpace(pluggyTransactionId))
            throw new DomainException("O id da transacao da Pluggy nao pode ficar vazio");

        var transaction = new BankTransaction()
        {
            Id = Guid.NewGuid(),
            BankAccountId = bankAccountId,
            PluggyTransactionId = pluggyTransactionId
        };
        transaction.Update(description, amount, type, isPending, date, occurredAt, paymentMethod, counterpartyName);
        return transaction;
    }

    public void Update(
        string description,
        decimal amount,
        BankTransactionType type,
        bool isPending,
        DateTime date,
        DateTime occurredAt,
        string? paymentMethod = null,
        string? counterpartyName = null)
    {
        if (amount <= 0)
            throw new DomainException("O valor da transacao deve ser maior que zero");

        Description = string.IsNullOrWhiteSpace(description)
            ? "Sem descrição"
            : Truncate(description.Trim(), DescriptionMaxLength);
        Amount = amount;
        Type = type;
        IsPending = isPending;
        Date = date;
        OccurredAt = occurredAt;
        PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? null : paymentMethod.Trim();
        CounterpartyName = string.IsNullOrWhiteSpace(counterpartyName)
            ? null
            : Truncate(counterpartyName.Trim(), CounterpartyMaxLength);
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}
