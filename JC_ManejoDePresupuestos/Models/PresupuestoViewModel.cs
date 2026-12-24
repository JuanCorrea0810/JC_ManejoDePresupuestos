using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace ManejoDePresupuestos.Models;

public class PresupuestoFormularioViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar una categoría")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una categoría")]
    [Display(Name = "Categoría")]
    public int CategoriaId { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [Range(1900, 9999)]
    public int Año { get; set; }

    [Required(ErrorMessage = "Debe proporcionar un monto límite")]
    [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "El monto límite debe ser mayor a 0")]
    [Display(Name = "Monto límite")]
    public decimal MontoLimite { get; set; }

    public IEnumerable<SelectListItem> Categorias { get; set; } = new List<SelectListItem>();
}

public class PresupuestosIndexViewModel
{
    public int Mes { get; set; }
    public int Año { get; set; }
    public IEnumerable<EstadoPresupuestoViewModel> Presupuestos { get; set; } = new List<EstadoPresupuestoViewModel>();
    public PresupuestoFormularioViewModel Formulario { get; set; } = new();
}
