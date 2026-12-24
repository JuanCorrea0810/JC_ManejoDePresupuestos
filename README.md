# JC ManejoDePresupuestos

![.NET](https://img.shields.io/badge/.NET-10.0-5C2D91?style=for-the-badge&logo=dotnet)
![ASP.NET](https://img.shields.io/badge/ASP.NET-Core-5C2D91?style=for-the-badge&logo=asp.net)
![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)

Aplicación web moderna y responsiva diseñada para gestionar de manera ágil e interactiva todas tus finanzas personales, proporcionando una vista comprehensiva de tu salud financiera actual.

## 📋 Descripción general

JC ManejoDePresupuestos es una aplicación web completa que te permite:

- **Gestionar cuentas bancarias** y seguir el movimiento de tus transacciones
- **Crear y seguir presupuestos** mensuales y semanales
- **Categorizar gastos e ingresos** para una mejor organización financiera
- **Generar reportes detallados** visuales de tus finanzas
- **Monitorear tu salud financiera** con métricas y tendencias

## 🛠️ Tecnologías principales

| Tecnología | Versión |
|------------|---------|
| .NET | 10.0 |
| ASP.NET Core | |
| Entity Framework Core | |
| AutoMapper | 17.0.0 |
| ClosedXML | 0.105.1 |
| Microsoft.AspNetCore.Identity | |

## ✨ Características destacadas

- **Autenticación segura** con ASP.NET Identity y soporte para user secrets
- **Auditoría de dependencias** automatizada mediante GitHub Actions
- **Seguridad en la cadena de suministro** con NuGet audit a nivel de moderate
- **Gestión completa de transacciones** (crear, editar, borrar, importar Excel)
- **Sistema de presupuestos** con seguimiento semanal y mensual
- **Reportes financieros** visuales usando ClosedXML
- **Interfaz responsiva** compatible con desktop y móvil
- **Códigos de seguridad** bootstrap que deben ser cambiados en el primer inicio

## 📦 Instalación y configuración

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (o SQL Express)

### Pasos de instalación

1. **Clona el repositorio**
   ```bash
   git clone https://github.com/tu-usuario/JC_ManejoDePresupuestos.git
   cd JC_ManejoDePresupuestos
   ```

2. **Restaura las dependencias**
   ```bash
   dotnet restore
   ```

3. **Configura las variables de entorno**
   
   Para crear la cuenta administradora inicial, configura las siguientes variables en el almacén de secretos del entorno de despliegue:

   ```bash
   dotnet user-secrets set SeedAdmin__Email "tu-email@dominio.com"
   dotnet user-secrets set SeedAdmin__Password "tu-password-seguro"
   ```

   **⚠️ Importante:** Nunca guardes estas credenciales en `appsettings.json` ni en el repositorio. Ambas variables son obligatorias; si no están definidas, la aplicación no creará una cuenta administradora ni datos de demostración.

4. **Aplica las migraciones de la base de datos**
   ```bash
   dotnet ef database update
   ```

5. **Ejecuta la aplicación**
   ```bash
   dotnet run
   ```

   La aplicación estará disponible en `https://localhost:5001` (o el puerto configurado).

## 🔒 Seguridad

- La cuenta administradora bootstrap debe cambiar su contraseña antes de usar el resto de la aplicación
- La cuenta de demostración heredada `admin@admin.com` queda bloqueada al iniciar la aplicación
- Utiliza un correo electrónico diferente para el bootstrap en lugar de la cuenta bloqueada
- Las credenciales sensibles deben gestionarse través de User Secrets o variables de entorno del entorno de despliegue

## 📊 Flujo de trabajo de seguridad

El proyecto incluye auditoría automatizada de dependencias:

- **GitHub Actions** (`/.github/workflows/dependency-security.yml`)
- Se ejecuta en cada push, pull request y semanalmente (lunes a las 6:17 UTC)
- Compila el proyecto y ejecuta auditoría de vulnerabilidades de NuGet
- Las advertencias moderadas o superiores hacen fallar la compilación

## 📁 Estructura del proyecto

```
JC_ManejoDePresupuestos/
├── .github/                # Flujos de trabajo de CI/CD
├── JC_ManejoDePresupuestos/        # Proyecto principal
│   ├── Controllers/      # Controladores MVC
│   ├── Services/         # Servicios de negocio
│   ├── Repositories/     # Acceso a datos
│   ├── Migrations/       # Migraciones Entity Framework
│   ├── wwwroot/          # Recursos estáticos
│   └── Programs.cs       # Punto de entrada
├── JC_ManejoDePresupuestos.sln # Solución de Visual Studio
└── README.md             # Esta documentación
```

## 🤝 Contribuir

1. Haz fork del repositorio
2. Crea una rama para tu característica (`git checkout -b feature/AmazingFeature`)
3. Commit tus cambios (`git commit -m 'Add some AmazingFeature'`)
4. Push a la rama (`git push origin feature/AmazingFeature`)
5. Abre un Pull Request

## 📄 Licencia

Este proyecto está bajo la licencia [MIT](LICENSE). Consulta el archivo `LICENSE` para más detalles.

## 📞 Contacto

- **GitHub:** [@JuanCorrea0810](https://github.com/JuanCorrea0810)
- **Proyecto:** JC ManejoDePresupuestos

---

*Desarrollado con ❤️ usando .NET 10.0 y ASP.NET Core*