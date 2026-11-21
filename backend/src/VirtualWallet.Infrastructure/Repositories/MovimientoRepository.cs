
using Microsoft.EntityFrameworkCore;
using VirtualWallet.Application.Interfaces;
using VirtualWallet.Domain.Entities;
using VirtualWallet.Infrastructure.Persistence;

namespace VirtualWallet.Infrastructure.Repositories;

public class MovimientoRepository : IMovimientoRepository
{
    private readonly VirtualWalletDbContext _context;

    public MovimientoRepository(VirtualWalletDbContext context)
    {
        _context = context;
    }

    public async Task<List<Movimiento>> ObtenerTodosAsync()
    {
        return await _context.Movimientos
            .AsNoTracking()
            .OrderByDescending(m => m.Fecha)
            .ToListAsync();
    }

    public async Task<Movimiento> AgregarAsync(Movimiento movimiento)
    {
        _context.Movimientos.Add(movimiento);
        await _context.SaveChangesAsync();
        return movimiento;
    }

    public async Task<decimal> ObtenerSaldoAsync()
    {
        var ingresos = await _context.Movimientos
            .Where(m => m.Tipo == "Ingreso")
            .SumAsync(m => m.Monto);

        var gastos = await _context.Movimientos
            .Where(m => m.Tipo == "Gasto")
            .SumAsync(m => m.Monto);

        return ingresos - gastos;
    }
}
