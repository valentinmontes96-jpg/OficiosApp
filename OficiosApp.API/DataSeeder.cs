using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OficiosApp.Domain.Entities;
using OficiosApp.Infrastructure.Data;
using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.API;

public static class DataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IConfiguration config)
    {
        // 1. Roles del Sistema (1 = Admin, 2 = Cliente, 3 = Profesional)
        if (!await context.Roles.AnyAsync())
        {
            var roles = new List<Rol>
            {
                new() { Nombre = "Admin", Descripcion = "Administrador del sistema" },
                new() { Nombre = "Cliente", Descripcion = "Cliente que contrata servicios" },
                new() { Nombre = "Profesional", Descripcion = "Trabajador u oficio verificado" }
            };

            await context.Roles.AddRangeAsync(roles);
            await context.SaveChangesAsync();
        }
        else
        {
            // Asegurar alineación de nombres con la convención de toda la plataforma (2 = Cliente, 3 = Profesional)
            var rol2 = await context.Roles.FirstOrDefaultAsync(r => r.IdRol == 2);
            var rol3 = await context.Roles.FirstOrDefaultAsync(r => r.IdRol == 3);
            if (rol2 != null && rol3 != null && rol2.Nombre == "Profesional" && rol3.Nombre == "Cliente")
            {
                rol2.Nombre = "Cliente";
                rol2.Descripcion = "Cliente que contrata servicios";
                rol3.Nombre = "Profesional";
                rol3.Descripcion = "Trabajador u oficio verificado";
                await context.SaveChangesAsync();
            }
        }

        // 2. Estados de Citas / Solicitudes
        if (!await context.EstadosCita.AnyAsync()) // Cambiá EstadosCita por el nombre de tu DbSet si es distinto
        {
            var estados = new List<EstadoCita>
            {
                new() { Nombre = "Pendiente", Descripcion = "Esperando confirmación del profesional" },
                new() { Nombre = "Confirmada", Descripcion = "Aceptada y agendada" },
                new() { Nombre = "Cancelada", Descripcion = "Cancelada por alguna de las partes" },
                new() { Nombre = "Completada", Descripcion = "Trabajo finalizado con éxito" }
            };

            await context.EstadosCita.AddRangeAsync(estados);
            await context.SaveChangesAsync();
        }

        // 3. Categorías de Oficios
        if (!await context.Categorias.AnyAsync())
        {
            var categorias = new List<Categoria>
            {
                new() { Nombre = "Plomería", Descripcion = "Instalaciones de agua, desagües, grifería y sanitarios" },
                new() { Nombre = "Electricidad", Descripcion = "Cableados, tableros eléctricos, tomas e iluminación" },
                new() { Nombre = "Gasista", Descripcion = "Instalaciones de gas matriculado, estufas y calefones" },
                new() { Nombre = "Pintura", Descripcion = "Pintura interior, exterior, impermeabilizaciones" },
                new() { Nombre = "Carpintería", Descripcion = "Muebles a medida, aberturas y arreglos en madera" },
                new() { Nombre = "Albañilería", Descripcion = "Reformas, revoques, colocación de cerámicos y pisos" },
                new() { Nombre = "Climatización", Descripcion = "Instalación y service de aire acondicionado y calefacción" }
            };

            await context.Categorias.AddRangeAsync(categorias);
            await context.SaveChangesAsync();
        }

        // 4. Provincias y Ciudades (Zonas)
        await SeedProvinciasYCiudadesAsync(context);

        // 5. Sembrado Seguro de Administrador
        var adminEmail = config["AdminSeed:Email"];
        var adminPassword = config["AdminSeed:Password"];

        // Si las credenciales no están presentes en la configuración/secretos, no se crea ningún usuario
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var adminRol = await context.Roles.FirstOrDefaultAsync(r => r.Nombre == "Admin");

            if (adminRol != null && !await context.Usuarios.AnyAsync(u => u.Email == adminEmail))
            {
                var adminUser = new Usuario
                {
                    Email = adminEmail,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword), // Cambiar a 'Clave' o 'Contrasena' según tu entidad
                    Nombre = config["AdminSeed:Nombre"] ?? "Super",
                    Apellido = config["AdminSeed:Apellido"] ?? "Admin",
                    IdRol = adminRol.IdRol,
                    FechaRegistro = DateTime.UtcNow, // Cambiar a 'FechaAlta' o similar si usaste otro
                    Activo = true // Cambiar a 'Estado' si es necesario
                };

                await context.Usuarios.AddAsync(adminUser);
                await context.SaveChangesAsync();
            }
        }
    }

    // ---------------------------------------------------------------------
    // Provincias de Argentina y ciudades iniciales (La Pampa completa).
    // Para sumar otra provincia: agregar sus ciudades a CiudadesPorProvincia.
    // ---------------------------------------------------------------------
    private static readonly Dictionary<string, string[]> CiudadesPorProvincia = new()
    {
        ["La Pampa"] = CatalogoArgentina.CiudadesLaPampa
    };

    private static async Task SeedProvinciasYCiudadesAsync(ApplicationDbContext context)
    {
        // Provincias (agrega solo las que faltan)
        var existentes = await context.Provincias.Select(p => p.Nombre).ToListAsync();
        var faltantes = CatalogoArgentina.Provincias
            .Where(n => !existentes.Contains(n, StringComparer.OrdinalIgnoreCase))
            .Select(n => new Provincia { Nombre = n, Activa = true })
            .ToList();

        if (faltantes.Count > 0)
        {
            await context.Provincias.AddRangeAsync(faltantes);
            await context.SaveChangesAsync();
        }

        // Ciudades por provincia (agrega solo las que faltan)
        foreach (var (nombreProvincia, ciudades) in CiudadesPorProvincia)
        {
            var provincia = await context.Provincias.FirstOrDefaultAsync(p => p.Nombre == nombreProvincia);
            if (provincia == null)
                continue;

            var ciudadesExistentes = await context.Zonas
                .Where(z => z.IdProvincia == provincia.IdProvincia)
                .Select(z => z.Nombre)
                .ToListAsync();

            var nuevas = ciudades
                .Where(c => !ciudadesExistentes.Contains(c, StringComparer.OrdinalIgnoreCase))
                .Select(c => new Zona { Nombre = c, IdProvincia = provincia.IdProvincia, Activa = true })
                .ToList();

            if (nuevas.Count > 0)
            {
                await context.Zonas.AddRangeAsync(nuevas);
                await context.SaveChangesAsync();
            }
        }
    }
}