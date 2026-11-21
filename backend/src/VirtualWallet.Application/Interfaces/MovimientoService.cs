
using VirtualWallet.Application.Interfaces;
using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Application.Services;

public class MovimientoService : IMovimientoService
{
    private readonly IMovimientoRepository _repository;

    public MovimientoService(IMovimientoRepository repository)
    {
        _repository = repository;
    }

    public Task<List<Movimiento>> ObtenerTodosAsync()
    {
        return _repository.ObtenerTodosAsync();
    }

    public async Task<Movimiento> AgregarAsync(Movimiento movimiento)
    {
        if (movimiento.Monto <= 0)
            throw new ArgumentException(
                "El monto debe ser mayor que cero.");

        if (movimiento.Tipo != "Ingreso" &&
            movimiento.Tipo != "Gasto")
            throw new ArgumentException(
                "El tipo debe ser Ingreso o Gasto.");

        if (string.IsNullOrWhiteSpace(movimiento.Descripcion))
            throw new ArgumentException(
                "La descripcion es obligatoria.");

        movimiento.Id = Guid.NewGuid();
        movimiento.Fecha = DateTime.UtcNow;

        return await _repository.AgregarAsync(movimiento);
    }

    public Task<decimal> ObtenerSaldoAsync()
    {
        return _repository.ObtenerSaldoAsync();
    }
}
