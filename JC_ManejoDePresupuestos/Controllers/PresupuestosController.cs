using ManejoDePresupuestos.Models;
using ManejoDePresupuestos.Servicios;
using ManejoDePresupuestos.Utilidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ManejoDePresupuestos.Controllers;

[Authorize]
public class PresupuestosController : Controller
{
    private readonly IRepositorioPresupuestos repositorioPresupuestos;
    private readonly IRepositorioCategorias repositorioCategorias;
    private readonly IGetUserInfo getUserInfo;

    public PresupuestosController(IRepositorioPresupuestos repositorioPresupuestos,
        IRepositorioCategorias repositorioCategorias,
        IGetUserInfo getUserInfo)
    {
        this.repositorioPresupuestos = repositorioPresupuestos;
        this.repositorioCategorias = repositorioCategorias;
        this.getUserInfo = getUserInfo;
    }

    [HttpGet]
    public async Task<ActionResult> Index(int month, int year, int categoriaId = 0)
    {
        var (mes, año) = NormalizarFecha(month, year);
        var UsuarioId = await getUserInfo.GetId();
        var estados = await repositorioPresupuestos.ObtenerEstados(mes, año, UsuarioId);
        var categorias = await repositorioCategorias.ObtenerListado(UsuarioId, TipoOperacionViewModel.Gasto);

        var modelo = new PresupuestosIndexViewModel
        {
            Mes = mes,
            Año = año,
            Presupuestos = estados,
            Formulario = new PresupuestoFormularioViewModel
            {
                CategoriaId = categorias.Any(c => c.Id == categoriaId) ? categoriaId : 0,
                Mes = mes,
                Año = año,
                Categorias = categorias.Select(x => new SelectListItem(x.Nombre, x.Id.ToString()))
            }
        };

        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Guardar(PresupuestoFormularioViewModel formulario)
    {
        var (mes, año) = NormalizarFecha(formulario.Mes, formulario.Año);
        formulario.Mes = mes;
        formulario.Año = año;

        if (!ModelState.IsValid)
        {
            return await PrepararIndex(mes, año, formulario);
        }

        var UsuarioId = await getUserInfo.GetId();
        var categoria = await repositorioCategorias.ObtenerPorId(formulario.CategoriaId, UsuarioId);
        if (categoria is null || categoria.TipoOperacionId != TipoOperacionViewModel.Gasto)
        {
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Seleccione una categoría de gasto válida");
            return await PrepararIndex(mes, año, formulario);
        }

        var duplicado = await repositorioPresupuestos.ExisteParaCategoria(
            formulario.CategoriaId, mes, año, UsuarioId,
            formulario.Id > 0 ? formulario.Id : null);
        if (duplicado)
        {
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Ya existe un presupuesto para esta categoría en el mes seleccionado");
            return await PrepararIndex(mes, año, formulario);
        }

        await repositorioPresupuestos.Guardar(formulario, UsuarioId);
        TempData["MensajePresupuesto"] = "Presupuesto guardado correctamente";
        return RedirectToAction("Index", new { month = mes, year = año });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Borrar(int Id)
    {
        var UsuarioId = await getUserInfo.GetId();
        var presupuesto = await repositorioPresupuestos.ObtenerPorId(Id, UsuarioId);
        if (presupuesto is null)
        {
            return View("ErrorGenerico");
        }

        await repositorioPresupuestos.Borrar(presupuesto);
        TempData["MensajePresupuesto"] = "Presupuesto eliminado";
        return RedirectToAction("Index", new { month = presupuesto.Mes, year = presupuesto.Año });
    }

    private async Task<ActionResult> PrepararIndex(int mes, int año, PresupuestoFormularioViewModel formulario)
    {
        var UsuarioId = await getUserInfo.GetId();
        var estados = await repositorioPresupuestos.ObtenerEstados(mes, año, UsuarioId);
        var categorias = await repositorioCategorias.ObtenerListado(UsuarioId, TipoOperacionViewModel.Gasto);
        formulario.Categorias = categorias.Select(x => new SelectListItem(x.Nombre, x.Id.ToString()));

        return View("Index", new PresupuestosIndexViewModel
        {
            Mes = mes,
            Año = año,
            Presupuestos = estados,
            Formulario = formulario
        });
    }

    private static (int Mes, int Año) NormalizarFecha(int mes, int año)
    {
        if (mes <= 0 || mes > 12 || año < 1900)
        {
            var hoy = DateTime.Today;
            return (hoy.Month, hoy.Year);
        }
        return (mes, año);
    }
}
