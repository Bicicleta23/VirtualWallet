namespace VirtualWallet.Domain.Entities;

public class Movimiento
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? CuentaId { get; set; }
    public Cuenta? Cuenta { get; set; }

    public string Descripcion { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}