using Gestion360.Domain;

namespace Gestion360.Infrastructure.Seed;

internal sealed partial class EscenarioDemo
{
    private Cliente[] CrearClientes()
    {
        (string Nombre, string Distrito)[] datos =
        [
            ("Arena Lima LAN Center", "Lince"), ("Cóndor eSports", "San Miguel"),
            ("Pixel Norte Gaming", "Los Olivos"), ("Club Inka GG", "Surco"),
            ("Camila Torres", "Breña"), ("Luis Salazar", "Pueblo Libre"),
            ("Andrea Quispe", "Lima"), ("Diego Flores", "Miraflores"),
            ("Valeria Ramos", "San Borja"), ("Mateo Huamán", "Jesús María"),
            ("Lucía Paredes", "La Molina"), ("Alonso Silva", "Barranco")
        ];
        return datos.Select((d, i) => Agregar(new Cliente
        {
            Nombre = d.Nombre,
            Distrito = d.Distrito,
            Tipo = i < 4 ? TipoCliente.Empresa : TipoCliente.Persona,
            Telefono = $"900360{i:000}",
            Correo = $"cliente{i + 1}@example.com"
        })).ToArray();
    }

    private Proveedor[] CrearProveedores()
    {
        (string Nombre, string Rubro, string Contacto)[] datos =
        [
            ("Importaciones Andinas Tech SAC", "Periféricos ATK", "Daniel Rojas"),
            ("Logitech Distribución Perú", "Mouses", "Sofía Castro"),
            ("Ajazz Perú Mayorista", "Teclados", "Renato Peña"),
            ("Pacific Gaming Imports", "Accesorios", "Fabiola Díaz"),
            ("Textiles Gamarra SAC", "Polos y poleras", "Rosa Bravo"),
            ("Color DTF Lima", "Estampado", "Jaime Soto")
        ];
        string[] rucs = ["20603501005", "20603501013", "20603501021", "20603501030", "20603501048", "20603501056"];
        return datos.Select((d, i) => Agregar(new Proveedor
        {
            RazonSocial = d.Nombre,
            Rubro = d.Rubro,
            Contacto = d.Contacto,
            Telefono = $"901360{i:000}",
            Ruc = rucs[i]
        })).ToArray();
    }

    private Producto[] CrearProductos(Proveedor[] proveedores)
    {
        (string Nombre, string Color)[] grupos =
        [
            ("Mouses", "#1E40AF"), ("Teclados", "#0891B2"), ("Mousepads", "#0F766E"),
            ("Accesorios", "#B45309"), ("Audio", "#7C3AED"), ("Controles", "#BE185D"),
            ("Polos DTF", "#475569"), ("Poleras DTF", "#C2410C")
        ];
        var categorias = grupos.Select(g => Agregar(new Categoria { Nombre = g.Nombre, Color = g.Color })).ToArray();
        (string Sku, string Nombre, int Categoria, int Proveedor, decimal Costo, decimal Precio, int Inicial)[] datos =
        [
            ("MOU-ATK-PH", "ATK Phantom", 0, 0, 145, 219.90m, 12),
            ("MOU-LOG-GPX2", "Logitech G Pro X Superlight 2", 0, 1, 398, 549, 7),
            ("MOU-AS-R5", "Attack Shark R5 Ultra", 0, 3, 129, 199, 8),
            ("TEC-AJ-820", "Ajazz AK820 Max HE", 1, 2, 175, 269, 9),
            ("TEC-AJ-680", "Ajazz AK680 Max", 1, 2, 138, 209, 6),
            ("TEC-ATK-68", "ATK 68 HE", 1, 0, 162, 249, 5),
            ("PAD-NG-XL", "Mousepad Neo XL 90 × 40", 2, 3, 24, 59.90m, 19),
            ("PAD-ATK-SKY", "Mousepad ATK Sky Pro", 2, 0, 39, 84, 14),
            ("ACC-GRIP", "Grips antideslizantes Superlight", 3, 3, 8, 25, 15),
            ("AUD-HYP-C2", "HyperX Cloud II", 4, 3, 177, 269, 7),
            ("PAD-8BIT-2C", "8BitDo Ultimate 2C", 5, 3, 76, 139, 3),
            ("POL-DRG-M", "Polo DTF Dragón M", 6, 4, 26, 55, 6),
            ("POL-NEO-L", "Polo DTF Neon L", 6, 4, 26, 59, 5),
            ("HOD-PIX-M", "Polera DTF Pixel M", 7, 4, 52, 109, 6),
            ("HOD-ATK-L", "Polera DTF Arcade L", 7, 4, 52, 119, 5)
        ];
        return datos.Select((d, i) => Agregar(new Producto
        {
            Sku = d.Sku,
            Nombre = d.Nombre,
            CategoriaId = categorias[d.Categoria].Id,
            ProveedorId = proveedores[d.Proveedor].Id,
            Costo = d.Costo,
            Precio = d.Precio,
            StockInicial = d.Inicial,
            StockMinimo = 5,
            Ubicacion = $"Estante {i / 5 + 1}-{i % 5 + 1}"
        })).ToArray();
    }
}
