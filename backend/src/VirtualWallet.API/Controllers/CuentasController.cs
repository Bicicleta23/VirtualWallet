using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VirtualWallet.Application.Interfaces;
using VirtualWallet.Domain.Entities;
using VirtualWallet.Infrastructure.Persistence;

namespace VirtualWallet.API.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController(
    ICuentaService service,
    VirtualWalletDbContext db) : ControllerBase
{
    // POST: api/cuentas
    [HttpPost]
    public async Task<ActionResult<Cuenta>> Crear(
        CrearCuentaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Nombre))
            return BadRequest("El nombre es obligatorio.");

        var cuenta = await service.CrearAsync(request.Nombre);

        return CreatedAtAction(
            nameof(Obtener),
            new { id = cuenta.Id },
            cuenta);
    }

    // GET: api/cuentas
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentas = await db.Cuentas
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => new
            {
                id = c.Id,
                nombre = c.Nombre
            })
            .ToListAsync();

        return Ok(cuentas);
    }

    // GET: api/cuentas/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Cuenta>> Obtener(Guid id)
    {
        var cuenta = await service.ObtenerPorIdAsync(id);

        if (cuenta is null)
            return NotFound();

        return Ok(cuenta);
    }
}

public class CrearCuentaRequest
{
    [Required, StringLength(100)]
    public string Nombre { get; set; } = string.Empty;
}