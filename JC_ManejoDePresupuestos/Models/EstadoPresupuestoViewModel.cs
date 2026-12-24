namespace ManejoDePresupuestos.Models;

public class EstadoPresupuestoViewModel
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public string Categoria { get; set; }
    public int Mes { get; set; }
    public int Año { get; set; }
    public decimal MontoLimite { get; set; }
    public decimal GastoActual { get; set; }
    public decimal Disponible { get; set; }
    public decimal Porcentaje { get; set; }
    public string Estado { get; set; }
    public bool TienePresupuesto { get; set; }
}
