
using Microsoft.EntityFrameworkCore;
using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Infrastructure.Persistence;

public class VirtualWalletDbContext : DbContext
{
    public VirtualWalletDbContext(
        DbContextOptions<VirtualWalletDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    public DbSet<Cuenta> Cuentas => Set<Cuenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Movimiento>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Descripcion)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(m => m.Monto)
                .HasPrecision(18, 2);

            entity.Property(m => m.Tipo)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(m => m.Categoria)
                .HasMaxLength(100);
        });
    }
}
