using System.ComponentModel.DataAnnotations;

namespace ManejoDePresupuestos.Models;

public class Presupuesto
{
    public int Id { get; set; }

    [Required]
    public string UsuarioId { get; set; }
    public NewIdentityUser Usuario { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [Range(1900, 9999)]
    public int Año { get; set; }

    [Required]
    [Range(typeof(decimal), "0.01", "1000000000")]
    [Display(Name = "Monto límite")]
    public decimal MontoLimite { get; set; }
}
