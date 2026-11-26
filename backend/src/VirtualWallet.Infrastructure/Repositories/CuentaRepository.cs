using Microsoft.EntityFrameworkCore;
using VirtualWallet.Application.Interfaces;
using VirtualWallet.Domain.Entities;
using VirtualWallet.Infrastructure.Persistence;

namespace VirtualWallet.Infrastructure.Repositories;

public class CuentaRepository(VirtualWalletDbContext db) : ICuentaRepository
{
    public async Task<Cuenta> CrearAsync(Cuenta cuenta)
    {
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync();
        return cuenta;
    }

    public Task<Cuenta?> ObtenerPorIdAsync(Guid id) =>
        db.Cuentas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
}
