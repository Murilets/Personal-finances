namespace FinChat.Infrastructure.Persistence.Configurations;

using FinChat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class BankAccountConfiguration : IEntityTypeConfiguration<BankAccount>
{
    public void Configure(EntityTypeBuilder<BankAccount> builder)
    {
        builder.ToTable("BankAccounts");

        builder.HasKey(a => a.Id);

        // o Id e gerado no dominio; sem isto o EF trata uma conta nova, adicionada a uma
        // conexao ja rastreada, como existente (UPDATE em vez de INSERT) e o sync falha
        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.Property(a => a.PluggyAccountId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Type)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(a => a.Balance)
            .HasColumnType("numeric(18,2)");
    }
}
