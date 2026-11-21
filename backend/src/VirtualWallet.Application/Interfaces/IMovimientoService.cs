
using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Application.Interfaces;

public interface IMovimientoService
{
    Task<List<Movimiento>> ObtenerTodosAsync();
    Task<Movimiento> AgregarAsync(Movimiento movimiento);
    Task<decimal> ObtenerSaldoAsync();
}
