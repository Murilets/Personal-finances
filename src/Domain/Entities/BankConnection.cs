namespace FinChat.Domain.Entities;
using FinChat.Domain.Exceptions;

public class BankConnection
{
    public Guid Id { get; private set; }
    public string PluggyItemId { get; private set; } = null!;
    public string BankName { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public DateTime? LastSyncAt { get; private set; }
    // saldo liquido dos CDBs, ja sem IR e IOF, como o banco informou na ultima sincronizacao
    public decimal TotalInvested { get; private set; }
    public List<BankAccount> Accounts { get; private set; } = new();

    private BankConnection()
    {
    }

    public static BankConnection Create(string pluggyItemId, string bankName, string status)
    {
        if (string.IsNullOrWhiteSpace(pluggyItemId))
            throw new DomainException("O id do item da Pluggy nao pode ficar vazio");

        if (string.IsNullOrWhiteSpace(bankName))
            throw new DomainException("O nome do banco nao pode ficar vazio");

        return new BankConnection()
        {
            Id = Guid.NewGuid(),
            PluggyItemId = pluggyItemId,
            BankName = bankName,
            Status = status
        };
    }

    public void UpdateStatus(string status, DateTime syncedAt)
    {
        if (string.IsNullOrWhiteSpace(status))
            throw new DomainException("O status da conexao nao pode ficar vazio");

        Status = status;
        LastSyncAt = syncedAt;
    }

    public void UpdateTotalInvested(decimal totalInvested) => TotalInvested = totalInvested;
}
