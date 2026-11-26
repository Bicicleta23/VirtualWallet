using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VirtualWallet.Domain.Entities;
using VirtualWallet.Infrastructure.Persistence;

namespace VirtualWallet.API.Controllers;

[ApiController]
[Route("api/cuentas/{cuentaId:guid}")]
public class OperacionesController(VirtualWalletDbContext db) : ControllerBase
{
    private IQueryable<Movimiento> Movimientos(Guid cuentaId) =>
        db.Movimientos.Where(m => m.CuentaId == cuentaId);

        private async Task<decimal> CalcularSaldo(Guid cuentaId)
    {
        return await Movimientos(cuentaId)
            .SumAsync(m =>
                m.Tipo == "Ingreso" ||
                m.Tipo == "TransferenciaEntrada" ||
                m.Tipo == "AhorroRetiro"
                    ? m.Monto
                    : m.Tipo == "Gasto" ||
                      m.Tipo == "TransferenciaSalida" ||
                      m.Tipo == "AhorroDeposito"
                        ? -m.Monto
                        : 0m);
    }
        private async Task<decimal> CalcularAhorro(Guid cuentaId)
    {
        return await Movimientos(cuentaId)
            .SumAsync(m =>
                m.Tipo == "AhorroDeposito"
                    ? m.Monto
                    : m.Tipo == "AhorroRetiro"
                        ? -m.Monto
                        : 0m);
    }

    // GET: api/cuentas/{cuentaId}/saldo
    [HttpGet("saldo")]
    public async Task<IActionResult> Saldo(Guid cuentaId)
    {
        if (!await db.Cuentas.AnyAsync(c => c.Id == cuentaId))
            return NotFound(new { mensaje = "Cuenta no encontrada." });

        return Ok(new
        {
            cuentaId,
            saldo = await CalcularSaldo(cuentaId),
            moneda = "COP"
        });
    }

    // GET: api/cuentas/{cuentaId}/movimientos
    [HttpGet("movimientos")]
    public async Task<IActionResult> Historial(Guid cuentaId)
    {
        if (!await db.Cuentas.AnyAsync(c => c.Id == cuentaId))
            return NotFound(new { mensaje = "Cuenta no encontrada." });

        var historial = await Movimientos(cuentaId)
            .AsNoTracking()
            .OrderByDescending(m => m.Fecha)
            .Select(m => new
            {
                m.Id,
                m.Tipo,
                m.Monto,
                m.Descripcion,
                m.Categoria,
                m.Fecha
            })
            .ToListAsync();

        return Ok(historial);
    }

    // POST: api/cuentas/{cuentaId}/ingresos
    [HttpPost("ingresos")]
    public Task<IActionResult> Ingresar(
        Guid cuentaId,
        OperacionRequest request) =>
        Registrar(cuentaId, request, esRetiro: false);

    // POST: api/cuentas/{cuentaId}/retiros
    [HttpPost("retiros")]
    public Task<IActionResult> Retirar(
        Guid cuentaId,
        OperacionRequest request) =>
        Registrar(cuentaId, request, esRetiro: true);

    // POST: api/cuentas/{cuentaId}/envios
    [HttpPost("envios")]
    public async Task<IActionResult> Enviar(
        Guid cuentaId,
        EnvioRequest request)
    {
        if (request.CuentaDestinoId == Guid.Empty)
            return BadRequest(new { mensaje = "La cuenta destino es obligatoria." });

        if (cuentaId == request.CuentaDestinoId)
            return BadRequest(new
            {
                mensaje = "No puedes enviarte dinero a la misma cuenta."
            });

        if (!MontoValido(request.Monto))
            return BadRequest(new
            {
                mensaje = "El monto debe ser positivo y tener máximo 2 decimales."
            });

        await using var tx = await db.Database.BeginTransactionAsync();

        // Bloquea ambas cuentas en un orden consistente.
        var cuentas = await db.Cuentas
            .FromSqlInterpolated($@"
                SELECT * FROM ""Cuentas""
                WHERE ""Id"" IN ({cuentaId}, {request.CuentaDestinoId})
                ORDER BY ""Id""
                FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();

        if (cuentas.Count != 2)
            return NotFound(new
            {
                mensaje = "Cuenta de origen o destino no encontrada."
            });

        var saldoOrigen = await CalcularSaldo(cuentaId);

        if (request.Monto > saldoOrigen)
            return BadRequest(new
            {
                mensaje = "Saldo insuficiente.",
                saldoDisponible = saldoOrigen
            });

        var referencia = Guid.NewGuid();
        var fecha = DateTime.UtcNow;

        var salida = new Movimiento
        {
            Id = Guid.NewGuid(),
            CuentaId = cuentaId,
            Tipo = "TransferenciaSalida",
            Monto = request.Monto,
            Categoria = "Transferencia",
            Descripcion = $"Envío a {request.CuentaDestinoId} | Ref: {referencia}",
            Fecha = fecha
        };

        var entrada = new Movimiento
        {
            Id = Guid.NewGuid(),
            CuentaId = request.CuentaDestinoId,
            Tipo = "TransferenciaEntrada",
            Monto = request.Monto,
            Categoria = "Transferencia",
            Descripcion = $"Recibido de {cuentaId} | Ref: {referencia}",
            Fecha = fecha
        };

        db.Movimientos.AddRange(salida, entrada);

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new
        {
            referencia,
            cuentaOrigenId = cuentaId,
            cuentaDestinoId = request.CuentaDestinoId,
            monto = request.Monto,
            saldoDisponible = saldoOrigen - request.Monto,
            moneda = "COP"
        });
    }

    private async Task<IActionResult> Registrar(
        Guid cuentaId,
        OperacionRequest request,
        bool esRetiro)
    {
        if (!MontoValido(request.Monto))
            return BadRequest(new
            {
                mensaje = "El monto debe ser positivo y tener máximo 2 decimales."
            });

        if (string.IsNullOrWhiteSpace(request.Descripcion))
            return BadRequest(new
            {
                mensaje = "La descripción es obligatoria."
            });

        if (esRetiro && string.IsNullOrWhiteSpace(request.Categoria))
            return BadRequest(new
            {
                mensaje = "La categoría es obligatoria."
            });

        await using var tx = await db.Database.BeginTransactionAsync();

        // Serializa las operaciones que modifican el saldo de esta cuenta.
        var cuentas = await db.Cuentas
            .FromSqlInterpolated(
                $"SELECT * FROM \"Cuentas\" WHERE \"Id\" = {cuentaId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();

        if (cuentas.Count == 0)
            return NotFound(new { mensaje = "Cuenta no encontrada." });

        var saldo = await CalcularSaldo(cuentaId);

        if (esRetiro && request.Monto > saldo)
            return BadRequest(new
            {
                mensaje = "Saldo insuficiente.",
                saldoDisponible = saldo
            });

        var movimiento = new Movimiento
        {
            Id = Guid.NewGuid(),
            CuentaId = cuentaId,
            Monto = request.Monto,
            Tipo = esRetiro ? "Gasto" : "Ingreso",
            Descripcion = request.Descripcion.Trim(),
            Categoria = esRetiro ? request.Categoria.Trim() : "Ingreso",
            Fecha = DateTime.UtcNow
        };

        db.Movimientos.Add(movimiento);

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new
        {
            movimientoId = movimiento.Id,
            cuentaId,
            movimiento.Tipo,
            movimiento.Monto,
            saldo = esRetiro ? saldo - request.Monto : saldo + request.Monto
        });
    }
    // GET: api/cuentas/{cuentaId}/bolsillo
    [HttpGet("bolsillo")]
    public async Task<IActionResult> ConsultarBolsillo(Guid cuentaId)
    {
        if (!await db.Cuentas.AnyAsync(c => c.Id == cuentaId))
            return NotFound(new { mensaje = "Cuenta no encontrada." });

        return Ok(new
        {
            cuentaId,
            ahorro = await CalcularAhorro(cuentaId),
            moneda = "COP"
        });
    }

    // POST: api/cuentas/{cuentaId}/bolsillo/depositos
    [HttpPost("bolsillo/depositos")]
    public Task<IActionResult> DepositarEnBolsillo(
        Guid cuentaId,
        BolsilloRequest request) =>
        MoverAhorro(cuentaId, request.Monto, esDeposito: true);

    // POST: api/cuentas/{cuentaId}/bolsillo/retiros
    [HttpPost("bolsillo/retiros")]
    public Task<IActionResult> RetirarDelBolsillo(
        Guid cuentaId,
        BolsilloRequest request) =>
        MoverAhorro(cuentaId, request.Monto, esDeposito: false);

    private async Task<IActionResult> MoverAhorro(
        Guid cuentaId,
        decimal monto,
        bool esDeposito)
    {
        if (!MontoValido(monto) || monto > 9999999999999999.99m)
            return BadRequest(new
            {
                mensaje = "El monto debe ser positivo, tener máximo 2 decimales y estar dentro del límite permitido."
            });

        await using var tx = await db.Database.BeginTransactionAsync();

        var cuentas = await db.Cuentas
            .FromSqlInterpolated(
                $"SELECT * FROM \"Cuentas\" WHERE \"Id\" = {cuentaId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();

        if (cuentas.Count == 0)
            return NotFound(new { mensaje = "Cuenta no encontrada." });

        var disponible = await CalcularSaldo(cuentaId);
        var ahorro = await CalcularAhorro(cuentaId);

        if (esDeposito && monto > disponible)
            return BadRequest(new
            {
                mensaje = "Saldo disponible insuficiente.",
                saldoDisponible = disponible
            });

        if (!esDeposito && monto > ahorro)
            return BadRequest(new
            {
                mensaje = "Saldo del bolsillo insuficiente.",
                ahorroDisponible = ahorro
            });

        var movimiento = new Movimiento
        {
            CuentaId = cuentaId,
            Tipo = esDeposito ? "AhorroDeposito" : "AhorroRetiro",
            Monto = monto,
            Categoria = "Ahorro",
            Descripcion = esDeposito
                ? "Dinero apartado en el bolsillo"
                : "Dinero devuelto del bolsillo al saldo disponible",
            Fecha = DateTime.UtcNow
        };

        db.Movimientos.Add(movimiento);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new
        {
            movimientoId = movimiento.Id,
            cuentaId,
            movimiento.Tipo,
            monto,
            saldoDisponible = esDeposito
                ? disponible - monto
                : disponible + monto,
            ahorro = esDeposito
                ? ahorro + monto
                : ahorro - monto,
            moneda = "COP"
        });
    }
    private static bool MontoValido(decimal monto) =>
        monto > 0 && decimal.Round(monto, 2) == monto;
}

public class OperacionRequest
{
    public decimal Monto { get; set; }

    [Required, StringLength(200)]
    public string Descripcion { get; set; } = string.Empty;

    [StringLength(80)]
    public string Categoria { get; set; } = string.Empty;
}

public class EnvioRequest
{
    public Guid CuentaDestinoId { get; set; }

    public decimal Monto { get; set; }
}

public class BolsilloRequest
{
    public decimal Monto { get; set; }
}
