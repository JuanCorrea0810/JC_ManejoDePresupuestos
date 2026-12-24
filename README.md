# JC_ManejoDePresupuestos
Aplicación web que nos permite gestionar de una manera ágil e interactiva todas nuestras finanzas y así obtener una vista general de que tan saludables estamos financieramente.

## Configuración segura del administrador inicial

Para crear la cuenta administradora inicial, configura `SeedAdmin__Email` y `SeedAdmin__Password` en el almacén de secretos del entorno de despliegue. No guardes estas credenciales en `appsettings*.json` ni en el repositorio. Deben configurarse ambas variables; si ninguna está definida, la aplicación no crea una cuenta administradora ni datos de demostración.

Una cuenta administradora nueva debe cambiar la contraseña de bootstrap antes de usar el resto de la aplicación. La cuenta de demostración heredada `admin@admin.com` queda bloqueada al iniciar la aplicación; utiliza otro correo para el bootstrap.

## Auditoría de dependencias

El flujo `.github/workflows/dependency-security.yml` compila el proyecto y ejecuta la auditoría de vulnerabilidades de NuGet al hacer push, abrir un pull request y semanalmente. Los avisos moderados o superiores hacen fallar la compilación.
