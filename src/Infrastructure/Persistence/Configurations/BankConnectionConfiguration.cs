namespace FinChat.Infrastructure.Persistence.Configurations;

using FinChat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class BankConnectionConfiguration : IEntityTypeConfiguration<BankConnection>
{
    public void Configure(EntityTypeBuilder<BankConnection> builder)
    {
        builder.ToTable("BankConnections");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.PluggyItemId)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(b => b.PluggyItemId)
            .IsUnique();

        builder.Property(b => b.BankName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(b => b.TotalInvested)
            .HasColumnType("numeric(18,2)");

        builder.HasMany(b => b.Accounts)
            .WithOne(a => a.BankConnection)
            .HasForeignKey(a => a.BankConnectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
