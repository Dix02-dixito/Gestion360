using Gestion360.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Gestion360.Infrastructure.Persistencia;

public sealed class FabricaDiseno : IDesignTimeDbContextFactory<GestionDbContext>
{
    public GestionDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Gestion360");
        var options = new DbContextOptionsBuilder<GestionDbContext>().UseSqlServer(connection).Options;
        return new GestionDbContext(options, new UsuarioActual(null), TimeProvider.System);
    }
}
