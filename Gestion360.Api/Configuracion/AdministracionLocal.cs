using System.Text;
using Gestion360.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Gestion360.Api.Configuracion;

internal static class AdministracionLocal
{
    public static async Task Ejecutar(IServiceProvider servicios, string comando, CancellationToken ct)
    {
        if (comando == "--migrar")
        {
            await servicios.GetRequiredService<GestionDbContext>().Database.MigrateAsync(ct);
            return;
        }

        var administradores = servicios.GetRequiredService<Administradores>();
        try
        {
            if (comando == "--retirar-demo")
            {
                var conexion = servicios.GetRequiredService<GestionDbContext>().Database.GetDbConnection();
                Console.WriteLine($"Servidor {conexion.DataSource}, base {conexion.Database}.");
                Console.Write("Se archivará el acceso de NeoGear Perú y se revocarán sus sesiones. Escribe RETIRAR para continuar: ");
                if (Console.ReadLine() != "RETIRAR") throw new ArgumentException("Operación cancelada.");
                Console.WriteLine(await administradores.RetirarDemostracion(ct)
                    ? "Acceso de demostración archivado." : "No hay una cuenta de demostración activa.");
                return;
            }

            Console.Write("Nombre del administrador: ");
            var nombre = Console.ReadLine() ?? "";
            Console.Write("Correo: ");
            var correo = Console.ReadLine() ?? "";
            var clave = Clave("Contraseña: ");
            if (clave != Clave("Repite la contraseña: ")) throw new ArgumentException("Las contraseñas no coinciden.");
            await administradores.Crear(nombre, correo, clave, ct);
            Console.WriteLine("Administrador creado. Inicia sesión para configurar tu negocio.");
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Environment.ExitCode = 1;
        }
    }

    private static string Clave(string mensaje)
    {
        Console.Write(mensaje);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var texto = new StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return texto.ToString();
            }
            if (tecla.Key == ConsoleKey.Backspace && texto.Length > 0) texto.Length--;
            else if (!char.IsControl(tecla.KeyChar)) texto.Append(tecla.KeyChar);
        }
    }
}
