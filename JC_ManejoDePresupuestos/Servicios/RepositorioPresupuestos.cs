using ManejoDePresupuestos.Models;
using Microsoft.EntityFrameworkCore;

namespace ManejoDePresupuestos.Servicios;

public interface IRepositorioPresupuestos
{
    Task<IEnumerable<EstadoPresupuestoViewModel>> ObtenerEstados(int mes, int año, string UsuarioId);
    Task<EstadoPresupuestoViewModel> ObtenerEstadoCategoria(int categoriaId, int mes, int año, string UsuarioId);
    Task<Presupuesto> ObtenerPorId(int Id, string UsuarioId);
    Task<bool> ExisteParaCategoria(int categoriaId, int mes, int año, string UsuarioId, int? idExcluir = null);
    Task Guardar(PresupuestoFormularioViewModel formulario, string UsuarioId);
    Task Borrar(Presupuesto presupuesto);
}

public class RepositorioPresupuestos : IRepositorioPresupuestos
{
    private readonly ApplicationDbContext context;

    public RepositorioPresupuestos(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<IEnumerable<EstadoPresupuestoViewModel>> ObtenerEstados(int mes, int año, string UsuarioId)
    {
        var (fechaInicio, fechaFin) = ObtenerRangoFechas(mes, año);

        // Se listan todas las categorías de gasto del usuario, tengan o no presupuesto
        // asignado en el mes seleccionado.
        var categoriasGasto = await context.Categorias
            .Where(c => c.UsuarioId == UsuarioId && c.TipoOperacionId == (int)TipoOperacionViewModel.Gasto)
            .ToListAsync();

        var presupuestos = await context.Presupuestos
            .Include(p => p.Categoria)
            .Where(p => p.UsuarioId == UsuarioId && p.Mes == mes && p.Año == año)
            .ToListAsync();

        var gastos = await ObtenerGastosPorCategoria(UsuarioId, fechaInicio, fechaFin);

        return categoriasGasto
            .OrderBy(c => c.Nombre)
            .Select(c =>
            {
                var presupuesto = presupuestos.FirstOrDefault(p => p.CategoriaId == c.Id);
                var gasto = gastos.GetValueOrDefault(c.Id);
                return presupuesto is null
                    ? ConstruirSinPresupuesto(c, gasto, mes, año)
                    : ConstruirEstado(presupuesto, gasto);
            })
            .ToList();
    }

    public async Task<EstadoPresupuestoViewModel> ObtenerEstadoCategoria(int categoriaId, int mes, int año, string UsuarioId)
    {
        var presupuesto = await context.Presupuestos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.UsuarioId == UsuarioId && p.CategoriaId == categoriaId
                && p.Mes == mes && p.Año == año);

        if (presupuesto is null)
        {
            return null;
        }

        var (fechaInicio, fechaFin) = ObtenerRangoFechas(mes, año);
        var gasto = await context.Transacciones
            .Where(t => t.UsuarioId == UsuarioId && t.CategoriaId == categoriaId
                && t.Monto < 0
                && t.FechaTransaccion >= fechaInicio && t.FechaTransaccion <= fechaFin)
            .SumAsync(t => -t.Monto);

        return ConstruirEstado(presupuesto, gasto);
    }

    public async Task<Presupuesto> ObtenerPorId(int Id, string UsuarioId)
    {
        return await context.Presupuestos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == Id && p.UsuarioId == UsuarioId);
    }

    public async Task<bool> ExisteParaCategoria(int categoriaId, int mes, int año, string UsuarioId, int? idExcluir = null)
    {
        return await context.Presupuestos.AnyAsync(p => p.UsuarioId == UsuarioId
            && p.CategoriaId == categoriaId && p.Mes == mes && p.Año == año
            && (!idExcluir.HasValue || p.Id != idExcluir.Value));
    }

    public async Task Guardar(PresupuestoFormularioViewModel formulario, string UsuarioId)
    {
        var presupuesto = formulario.Id > 0
            ? await context.Presupuestos.FirstOrDefaultAsync(p => p.Id == formulario.Id && p.UsuarioId == UsuarioId)
            : await context.Presupuestos.FirstOrDefaultAsync(p => p.UsuarioId == UsuarioId
                && p.CategoriaId == formulario.CategoriaId && p.Mes == formulario.Mes && p.Año == formulario.Año);

        if (presupuesto is null)
        {
            presupuesto = new Presupuesto { UsuarioId = UsuarioId };
            context.Presupuestos.Add(presupuesto);
        }

        presupuesto.CategoriaId = formulario.CategoriaId;
        presupuesto.Mes = formulario.Mes;
        presupuesto.Año = formulario.Año;
        presupuesto.MontoLimite = formulario.MontoLimite;

        await context.SaveChangesAsync();
    }

    public async Task Borrar(Presupuesto presupuesto)
    {
        context.Presupuestos.Remove(presupuesto);
        await context.SaveChangesAsync();
    }

    private async Task<Dictionary<int, decimal>> ObtenerGastosPorCategoria(string UsuarioId, DateTime fechaInicio, DateTime fechaFin)
    {
        var gastos = await context.Transacciones
            .Where(t => t.UsuarioId == UsuarioId
                && t.Monto < 0
                && t.FechaTransaccion >= fechaInicio && t.FechaTransaccion <= fechaFin)
            .GroupBy(t => t.CategoriaId)
            .Select(g => new { CategoriaId = g.Key, Total = g.Sum(t => -t.Monto) })
            .ToListAsync();

        return gastos.ToDictionary(x => x.CategoriaId, x => x.Total);
    }

    private static (DateTime FechaInicio, DateTime FechaFin) ObtenerRangoFechas(int mes, int año)
    {
        var fechaInicio = new DateTime(año, mes, 1);
        return (fechaInicio, fechaInicio.AddMonths(1).AddDays(-1));
    }

    private static EstadoPresupuestoViewModel ConstruirEstado(Presupuesto presupuesto, decimal gastoActual)
    {
        var gasto = Math.Max(0, gastoActual);
        var porcentaje = presupuesto.MontoLimite > 0
            ? Math.Round(gasto / presupuesto.MontoLimite * 100, 1)
            : 0;

        var estado = gasto > presupuesto.MontoLimite ? "Excedido"
            : porcentaje >= 80 ? "Alerta"
            : "Normal";

        return new EstadoPresupuestoViewModel
        {
            Id = presupuesto.Id,
            CategoriaId = presupuesto.CategoriaId,
            Categoria = presupuesto.Categoria?.Nombre ?? string.Empty,
            Mes = presupuesto.Mes,
            Año = presupuesto.Año,
            MontoLimite = presupuesto.MontoLimite,
            GastoActual = gasto,
            Disponible = presupuesto.MontoLimite - gasto,
            Porcentaje = porcentaje,
            Estado = estado,
            TienePresupuesto = true
        };
    }

    private static EstadoPresupuestoViewModel ConstruirSinPresupuesto(
        Categoria categoria, decimal gastoActual, int mes, int año)
    {
        return new EstadoPresupuestoViewModel
        {
            CategoriaId = categoria.Id,
            Categoria = categoria.Nombre,
            Mes = mes,
            Año = año,
            MontoLimite = 0,
            GastoActual = Math.Max(0, gastoActual),
            Disponible = 0,
            Porcentaje = 0,
            Estado = "Sin presupuesto",
            TienePresupuesto = false
        };
    }
}
