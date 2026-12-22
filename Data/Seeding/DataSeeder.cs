using Microsoft.EntityFrameworkCore;

namespace Backend.Data.Seeding;

/// <summary>
/// Punto de entrada del seeding de datos ficticios (Fase 3).
/// Es 100% idempotente: cada registro se busca por su clave natural (email, slug, SKU, código, NIT,
/// número de pedido, etc.) y solo se inserta si no existe. Ejecutarlo N veces no duplica datos.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        bool propagarErrores = false,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Backend.DataSeeder");

        try
        {
            if (!await context.Database.CanConnectAsync(cancellationToken))
            {
                logger.LogWarning("Seeding omitido: no fue posible conectarse a la base de datos.");
                return;
            }

            var pendientes = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            if (pendientes.Count > 0)
            {
                logger.LogWarning(
                    "Seeding omitido: existen migraciones pendientes ({Migraciones}). Ejecutá 'dotnet ef database update' primero.",
                    string.Join(", ", pendientes));
                return;
            }

            var runner = new DataSeederRunner(context, logger);
            await runner.RunAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error durante el seeding de datos ficticios. Se revirtió la transacción.");
            if (propagarErrores)
                throw;
        }
    }
}
