# Firmeza

Sistema web en ASP.NET Core para administrar productos, clientes y ventas de un negocio de materiales de construcción. La solución actual está compuesta por cuatro proyectos de aplicación, un proyecto de pruebas y una orquestación Docker pensada para despliegue real.

## Solución

- `Firmeza`: panel administrativo Razor Pages
- `Firmeza.Api`: API REST para productos, clientes, ventas y autenticación JWT
- `Firmeza.Frontend`: cliente web ligero servido como sitio estático ASP.NET Core
- `Firmeza.Tests`: pruebas automatizadas con xUnit
- `Firmeza.sln`: solución raíz

## Stack

- .NET 10
- ASP.NET Core Razor Pages
- ASP.NET Core Web API
- PostgreSQL
- Entity Framework Core
- ASP.NET Core Identity
- JWT
- xUnit
- AutoMapper
- EPPlus
- QuestPDF

## Puertos

- API: `http://localhost:5101`
- Admin: `http://localhost:5201`
- Cliente: `http://localhost:5202`

Cuando ejecutes `docker compose up --build`, accede a estas URLs:

| Servicio | URL |
| --- | --- |
| API | `http://localhost:5101` |
| API health | `http://localhost:5101/api/health/database` |
| Admin | `http://localhost:5201` |
| Cliente | `http://localhost:5202` |

Si cambias los puertos en `docker-compose.yml`, esas URLs cambian con ellos.

## Docker

Cada proyecto de aplicación tiene su propio `Dockerfile` de producción:

- [Firmeza/Dockerfile](Firmeza/Dockerfile)
- [Firmeza.Api/Dockerfile](Firmeza.Api/Dockerfile)
- [Firmeza.Frontend/Dockerfile](Firmeza.Frontend/Dockerfile)
- [Firmeza.Tests/Dockerfile](Firmeza.Tests/Dockerfile)

El archivo [docker-compose.yml](docker-compose.yml) orquesta todo el entorno:

1. ejecuta `tests`
2. levanta PostgreSQL
3. levanta la API
4. levanta el admin
5. levanta el cliente

Si `tests` falla, el despliegue se detiene.

## Arranque completo

Comando único:

```bash
docker compose up --build
```

Ese comando ejecuta las pruebas, crea las imágenes y levanta toda la solución.

## Pruebas

Ejecutar pruebas localmente:

```bash
dotnet test Firmeza.Tests/Firmeza.Tests.csproj -c Release
```

Ejecutar pruebas dentro del contenedor:

```bash
docker build -f Firmeza.Tests/Dockerfile .
```

## Desarrollo local

Restaurar y ejecutar cada proyecto:

```bash
dotnet run --project Firmeza/Firmeza.csproj
dotnet run --project Firmeza.Api/Firmeza.Api.csproj
dotnet run --project Firmeza.Frontend/Firmeza.Frontend.csproj
```

La cadena de conexión por defecto usa PostgreSQL en `localhost:5432` con base `FirmezaDb`.

## Acceso inicial

La semilla de inicio está definida en el proyecto `Firmeza` y se alimenta por variables de entorno en Docker Compose.

- Usuario: `admin@firmeza.local`
- Clave: `Admin123!`
- También crea 3 productos y 3 clientes de ejemplo en una base nueva.
- Cuentas de cliente de ejemplo:
  - `cliente1@firmeza.local` / `Cliente123!`
  - `cliente2@firmeza.local` / `Cliente123!`
  - `cliente3@firmeza.local` / `Cliente123!`

## Documentación técnica

La documentación del dominio está en `docs/`:

- [Modelo entidad-relación](docs/modelo-entidad-relacion.md)
- [Diagrama de clases](docs/diagrama-clases.md)

## Notas operativas

- La API y el admin ejecutan migraciones al arrancar.
- El frontend consume la API usando `Api:BaseUrl`.
- Los recibos PDF se almacenan en `Firmeza/wwwroot/recibos/`.
- `Firmeza.Tests` usa referencias directas a los proyectos fuente, no binarios copiados.

## Revisar la base de datos

La base de datos usada por `docker compose up --build` es PostgreSQL y queda en el volumen `firmeza_v5_firmeza-db-data`.

Formas de verla:

- Desde el contenedor:

```bash
docker compose exec db psql -U postgres -d FirmezaDb
```

- Consultando tablas puntuales:

```bash
docker compose exec db psql -U postgres -d FirmezaDb -c "\dt"
docker compose exec db psql -U postgres -d FirmezaDb -c "select * from \"Products\";"
docker compose exec db psql -U postgres -d FirmezaDb -c "select * from \"Customers\";"
docker compose exec db psql -U postgres -d FirmezaDb -c "select * from \"Sales\";"
```

- Con un cliente gráfico externo:
  - Host: `localhost`
  - Puerto: `5432`
  - Base de datos: `FirmezaDb`
  - Usuario: `postgres`
  - Clave: `postgres`

Si levantas el entorno por primera vez, la base estará vacía salvo por migraciones y roles/usuario administrador creados por la semilla.
