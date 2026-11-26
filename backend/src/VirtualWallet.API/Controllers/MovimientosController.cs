
using Microsoft.AspNetCore.Mvc;
using VirtualWallet.Application.Interfaces;
using VirtualWallet.Domain.Entities;

namespace VirtualWallet.API.Controllers;

[NonController]
[ApiController]
[Route("api/movimientos")]
public class MovimientosController : ControllerBase
{
    private readonly IMovimientoService _service;

    public MovimientosController(IMovimientoService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerTodos()
    {
        return Ok(await _service.ObtenerTodosAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Agregar(
        [FromBody] Movimiento movimiento)
    {
        try
        {
            var resultado = await _service.AgregarAsync(movimiento);
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("saldo")]
    public async Task<IActionResult> ObtenerSaldo()
    {
        var saldo = await _service.ObtenerSaldoAsync();
        return Ok(new { saldo });
    }
}
