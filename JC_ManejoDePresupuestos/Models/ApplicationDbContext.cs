using System;
using System.Collections.Generic;
using System.Data;
using ManejoDePresupuestos.Utilidades;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ManejoDePresupuestos.Models;

public partial class ApplicationDbContext : IdentityDbContext<NewIdentityUser>
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
    
    public virtual DbSet<Categoria> Categorias { get; set; }

    public virtual DbSet<Cuenta> Cuentas { get; set; }

    public virtual DbSet<TipoCuenta> TipoCuentas { get; set; }

    public virtual DbSet<TipoOperacion> TiposOperaciones { get; set; }

    public virtual DbSet<Transaccion> Transacciones { get; set; }
    public virtual DbSet<TransaccionesSemanalesViewModel> TransaccionesPorSemana { get; set; }
    public virtual DbSet<TransaccionesMensuales> TransaccionesPorMes { get; set; }

    public virtual DbSet<Presupuesto> Presupuestos { get; set; }




    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        
        modelBuilder.Entity<Transaccion>()
            .Property(p => p.Monto)
            .HasColumnType("decimal(18,2)");
        modelBuilder.Entity<Cuenta>()
            .Property(p => p.Balance)
            .HasColumnType("decimal(18,2)");
        modelBuilder.Entity<Presupuesto>()
            .Property(p => p.MontoLimite)
            .HasColumnType("decimal(18,2)");
        modelBuilder.Entity<Presupuesto>()
            .HasIndex(p => new { p.UsuarioId, p.CategoriaId, p.Año, p.Mes })
            .IsUnique();
        modelBuilder.Entity<Presupuesto>()
            .HasOne(p => p.Categoria)
            .WithMany()
            .HasForeignKey(p => p.CategoriaId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Presupuesto>()
            .HasOne(p => p.Usuario)
            .WithMany()
            .HasForeignKey(p => p.UsuarioId);

        // Borrado en cascada alineado con la base de datos:
        // al eliminar un tipo de cuenta, cuenta o categoría se eliminan sus dependientes
        modelBuilder.Entity<Cuenta>()
            .HasOne(c => c.TipoCuentas)
            .WithMany(t => t.Cuenta)
            .HasForeignKey(c => c.TipoCuentasId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Transaccion>()
            .HasOne(t => t.Cuenta)
            .WithMany(c => c.Transacciones)
            .HasForeignKey(t => t.CuentaId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Transaccion>()
            .HasOne(t => t.Categoria)
            .WithMany(c => c.Transacciones)
            .HasForeignKey(t => t.CategoriaId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TransaccionesSemanalesViewModel>().HasNoKey()
            .Property(p => p.Monto)
            .HasColumnType("decimal(18,2)");
        modelBuilder.Entity<TransaccionesMensuales>().HasNoKey()
            .Property(p => p.Monto)
            .HasColumnType("decimal(18,2)");

        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Conventions.Add(_ => new BlankTriggerAddingConvention());
    }


}
