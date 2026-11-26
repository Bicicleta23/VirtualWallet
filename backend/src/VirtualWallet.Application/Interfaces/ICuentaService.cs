using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Application.Interfaces;

public interface ICuentaService
{
    Task<Cuenta> CrearAsync(string nombre);
    Task<Cuenta?> ObtenerPorIdAsync(Guid id);
}
