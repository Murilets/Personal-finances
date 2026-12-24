namespace FinChat.Infrastructure.Persistence.Configurations;

using FinChat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class BankTransactionConfiguration : IEntityTypeConfiguration<BankTransaction>
{
    public void Configure(EntityTypeBuilder<BankTransaction> builder)
    {
        builder.ToTable("BankTransactions");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .ValueGeneratedNever();

        builder.Property(t => t.PluggyTransactionId)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(t => new { t.BankAccountId, t.PluggyTransactionId })
            .IsUnique();

        builder.HasIndex(t => t.Date);

        builder.Property(t => t.Description)
            .IsRequired()
            .HasMaxLength(BankTransaction.DescriptionMaxLength);

        builder.Property(t => t.Amount)
            .HasColumnType("numeric(18,2)");

        builder.Property(t => t.Type)
            .HasConversion<string>()
            .HasMaxLength(10);

        builder.Property(t => t.PaymentMethod)
            .HasMaxLength(50);

        builder.Property(t => t.CounterpartyName)
            .HasMaxLength(BankTransaction.CounterpartyMaxLength);

        builder.HasOne(t => t.BankAccount)
            .WithMany()
            .HasForeignKey(t => t.BankAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
