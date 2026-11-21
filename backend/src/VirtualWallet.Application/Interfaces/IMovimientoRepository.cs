
using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Application.Interfaces;

public interface IMovimientoRepository
{
    Task<List<Movimiento>> ObtenerTodosAsync();
    Task<Movimiento> AgregarAsync(Movimiento movimiento);
    Task<decimal> ObtenerSaldoAsync();
}
