using Clientes.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clientes.Infrastructure.Persistence;

public sealed class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Nome).HasColumnType("varchar(150)").IsRequired();
        builder.Property(c => c.Cpf).HasColumnType("char(11)").IsRequired();
        builder.Property(c => c.Email).HasColumnType("varchar(254)").IsRequired();
        builder.Property(c => c.CriadoEm).HasColumnType("timestamptz").IsRequired();
        builder.HasIndex(c => c.Cpf).IsUnique();
    }
}
