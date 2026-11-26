using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Application.Interfaces;

public interface ICuentaRepository
{
    Task<Cuenta> CrearAsync(Cuenta cuenta);
    Task<Cuenta?> ObtenerPorIdAsync(Guid id);
}