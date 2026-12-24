using ManejoDePresupuestos.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ManejoDePresupuestos.Utilidades;

/// <summary>
/// Crea roles y, con credenciales externas, la cuenta inicial de administración.
/// También bloquea la cuenta de demostración creada por versiones anteriores.
/// </summary>
public static class SeedData
{
    private const string LegacyAdminEmail = "admin@admin.com";
    public const string RequirePasswordChangeClaim = "urn:jc-manejodepresupuestos:require-password-change";
    public const string RolAdmin = "Admin";
    public const string RolUser = "User";

    public static async Task Inicializar(IServiceProvider serviceProvider)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<NewIdentityUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();

        await AsegurarRol(roleManager, RolUser);
        await AsegurarRol(roleManager, RolAdmin);
        await DesactivarAdministradorDeDemostracion(userManager);
        var admin = await AsegurarUsuarioAdmin(userManager, configuration);

        if (admin is not null && !await context.TipoCuentas.AnyAsync(x => x.UsuarioId == admin.Id))
        {
            await SembrarDatosEjemplo(context, admin.Id);
        }
    }

    private static async Task AsegurarRol(RoleManager<IdentityRole> roleManager, string nombre)
    {
        if (!await roleManager.RoleExistsAsync(nombre))
        {
            VerificarResultado(await roleManager.CreateAsync(new IdentityRole(nombre)), "No se pudo crear el rol");
        }
    }

    private static async Task DesactivarAdministradorDeDemostracion(UserManager<NewIdentityUser> userManager)
    {
        var legacyAdmin = await userManager.FindByEmailAsync(LegacyAdminEmail);
        if (legacyAdmin is null || legacyAdmin.LockoutEnabled && legacyAdmin.LockoutEnd == DateTimeOffset.MaxValue)
        {
            return;
        }

        VerificarResultado(await userManager.SetLockoutEnabledAsync(legacyAdmin, true), "No se pudo bloquear la cuenta de demostración");
        VerificarResultado(await userManager.SetLockoutEndDateAsync(legacyAdmin, DateTimeOffset.MaxValue), "No se pudo bloquear la cuenta de demostración");
        VerificarResultado(await userManager.UpdateSecurityStampAsync(legacyAdmin), "No se pudieron invalidar las sesiones de la cuenta de demostración");
    }

    private static async Task<NewIdentityUser> AsegurarUsuarioAdmin(
        UserManager<NewIdentityUser> userManager,
        IConfiguration configuration)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Configure ambos valores SeedAdmin:Email y SeedAdmin:Password mediante secretos de despliegue.");
        }

        if (string.Equals(email, LegacyAdminEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La dirección admin@admin.com está reservada y no puede usarse para la cuenta inicial.");
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is not null)
        {
            if (await userManager.IsInRoleAsync(admin, RolAdmin))
            {
                return admin;
            }

            throw new InvalidOperationException("El correo configurado para la cuenta inicial ya pertenece a un usuario que no es administrador.");
        }

        admin = new NewIdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Dni = "00000000A",
            FirstName = "Administrador",
            FirstSurName = "Sistema",
            Country = "Colombia",
            Address = "Sede principal",
            Age = 30,
            PhoneNumber = "3000000000"
        };

        VerificarResultado(await userManager.CreateAsync(admin, password), "No se pudo crear el usuario administrador");
        VerificarResultado(await userManager.AddToRoleAsync(admin, RolAdmin), "No se pudo asignar el rol de administrador");
        VerificarResultado(await userManager.AddClaimAsync(admin, new Claim(ClaimTypes.Role, RolAdmin)), "No se pudo asignar la autorización de administrador");
        VerificarResultado(await userManager.AddClaimAsync(admin, new Claim(RequirePasswordChangeClaim, "true")), "No se pudo requerir el cambio inicial de contraseña");

        return admin;
    }

    private static void VerificarResultado(IdentityResult resultado, string mensaje)
    {
        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(mensaje + ": " + string.Join("; ", resultado.Errors.Select(e => e.Description)));
        }
    }

    private static async Task SembrarDatosEjemplo(ApplicationDbContext context, string usuarioId)
    {
        var hoy = DateTime.Today;
        var mes = hoy.Month;
        var año = hoy.Year;
        int Dia(int d) => Math.Min(d, hoy.Day);

        var tiposCuenta = new List<TipoCuenta>
        {
            new() { Nombre = "Efectivo", Orden = 1, UsuarioId = usuarioId },
            new() { Nombre = "Cuenta Bancaria", Orden = 2, UsuarioId = usuarioId },
            new() { Nombre = "Tarjeta de Crédito", Orden = 3, UsuarioId = usuarioId }
        };
        context.TipoCuentas.AddRange(tiposCuenta);

        var cuentas = new List<Cuenta>
        {
            new() { Nombre = "Efectivo", Descripcion = "Bolsillo y caja", TipoCuentas = tiposCuenta[0], Balance = 300m, UsuarioId = usuarioId },
            new() { Nombre = "Cuenta Principal", Descripcion = "Cuenta de ahorros", TipoCuentas = tiposCuenta[1], Balance = 1200m, UsuarioId = usuarioId },
            new() { Nombre = "Visa", Descripcion = "Tarjeta de crédito", TipoCuentas = tiposCuenta[2], Balance = 0m, UsuarioId = usuarioId }
        };
        context.Cuentas.AddRange(cuentas);

        var categorias = new List<Categoria>
        {
            new() { Nombre = "Salario", TipoOperacionId = 1, UsuarioId = usuarioId },
            new() { Nombre = "Freelance", TipoOperacionId = 1, UsuarioId = usuarioId },
            new() { Nombre = "Alimentación", TipoOperacionId = 2, UsuarioId = usuarioId },
            new() { Nombre = "Vivienda", TipoOperacionId = 2, UsuarioId = usuarioId },
            new() { Nombre = "Transporte", TipoOperacionId = 2, UsuarioId = usuarioId },
            new() { Nombre = "Entretenimiento", TipoOperacionId = 2, UsuarioId = usuarioId },
            new() { Nombre = "Salud", TipoOperacionId = 2, UsuarioId = usuarioId }
        };
        context.Categorias.AddRange(categorias);

        var presupuestos = new (string Categoria, decimal Limite)[]
        {
            ("Alimentación", 400m),      // ~95% -> Alerta
            ("Transporte", 100m),        // >100% -> Excedido
            ("Vivienda", 700m),          // ~93% -> Alerta
            ("Entretenimiento", 200m),   // Normal
            ("Salud", 100m)              // Normal
        };

        foreach (var p in presupuestos)
        {
            context.Presupuestos.Add(new Presupuesto
            {
                UsuarioId = usuarioId,
                Categoria = categorias.First(x => x.Nombre == p.Categoria),
                Mes = mes,
                Año = año,
                MontoLimite = p.Limite
            });
        }

        await context.SaveChangesAsync();

        // El modelo C# no expone Transacciones.TipoOperacionId (obligatorio en la BD),
        // por eso se inserta mediante el mismo SP que usa la aplicación: calcula el tipo
        // a partir de la categoría y ajusta Cuentas.Balance de forma atómica.
        var porNombreCuenta = cuentas.ToDictionary(x => x.Nombre, x => x.Id);
        var porNombreCategoria = categorias.ToDictionary(x => x.Nombre, x => x.Id);

        var transacciones = new (int Dia, string Cuenta, string Categoria, decimal Monto, string Nota)[]
        {
            (1, "Cuenta Principal", "Salario", 3500m, "Nómina del mes"),
            (3, "Efectivo", "Alimentación", -85.50m, "Supermercado"),
            (5, "Cuenta Principal", "Vivienda", -650m, "Arriendo"),
            (7, "Visa", "Transporte", -45m, "Gasolina"),
            (10, "Cuenta Principal", "Freelance", 480m, "Proyecto web"),
            (12, "Visa", "Entretenimiento", -62m, "Cine y cena"),
            (14, "Efectivo", "Alimentación", -120m, "Compra semanal"),
            (16, "Cuenta Principal", "Salud", -35m, "Farmacia"),
            (18, "Visa", "Transporte", -70m, "Transporte público"),
            (20, "Efectivo", "Alimentación", -175m, "Mercado del mes")
        };

        foreach (var t in transacciones)
        {
            var parametros = new[]
            {
                new SqlParameter("@UsuarioId", usuarioId),
                new SqlParameter("@FechaTransaccion", new DateTime(año, mes, Dia(t.Dia))),
                new SqlParameter("@Monto", t.Monto),
                new SqlParameter("@CategoriaId", porNombreCategoria[t.Categoria]),
                new SqlParameter("@CuentaId", porNombreCuenta[t.Cuenta]),
                new SqlParameter("@Nota", t.Nota)
            };

            await context.Database.ExecuteSqlRawAsync(
                "EXEC CrearTransaccion @UsuarioId, @FechaTransaccion, @Monto, @CategoriaId, @CuentaId, @Nota",
                parametros);
        }
    }
}
