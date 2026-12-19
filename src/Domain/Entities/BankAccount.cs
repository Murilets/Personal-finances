namespace FinChat.Domain.Entities;
using FinChat.Domain.Exceptions;

public class BankAccount
{
    public Guid Id { get; private set; }
    public Guid BankConnectionId { get; private set; }
    public BankConnection BankConnection { get; private set; } = null!;
    public string PluggyAccountId { get; private set; } = null!;
    public string Type { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public decimal Balance { get; private set; }

    private BankAccount()
    {
    }

    public static BankAccount Create(Guid bankConnectionId, string pluggyAccountId, string type, string name, decimal balance)
    {
        if (string.IsNullOrWhiteSpace(pluggyAccountId))
            throw new DomainException("O id da conta da Pluggy nao pode ficar vazio");

        return new BankAccount()
        {
            Id = Guid.NewGuid(),
            BankConnectionId = bankConnectionId,
            PluggyAccountId = pluggyAccountId,
            Type = type,
            Name = name,
            Balance = balance
        };
    }

    public void UpdateBalance(decimal balance)
    {
        Balance = balance;
    }
}
