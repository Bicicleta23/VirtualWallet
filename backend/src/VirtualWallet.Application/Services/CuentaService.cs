using VirtualWallet.Application.Interfaces;
using VirtualWallet.Domain.Entities;

namespace VirtualWallet.Application.Services;

public class CuentaService(ICuentaRepository repository) : ICuentaService
{
    public Task<Cuenta> CrearAsync(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            throw new ArgumentException("Nombre inválido.");

        return repository.CrearAsync(new Cuenta { Nombre = nombre.Trim() });
    }

    public Task<Cuenta?> ObtenerPorIdAsync(Guid id) =>
        repository.ObtenerPorIdAsync(id);
}
