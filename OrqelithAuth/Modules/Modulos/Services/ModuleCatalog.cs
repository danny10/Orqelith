using System;
using System.Collections.Generic;
using System.Linq;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Modulos.Services;

// The catalog describes implemented capabilities, not subscriptions or tenant entitlements.
// Stable identifiers must never be renamed once persisted by a later increment.
internal sealed record ModuleAction(string Code, string Name, string Policy, bool IsWrite, bool RequiresAdmission = false);

internal sealed record ModuleDefinition(string Code, string Domain, string Name, string Description)
{
    // Existing functional prerequisites; a pause does not disable access to existing records.
    public IReadOnlyList<string> Dependencies => Code switch
    {
        BusinessModules.Cobros => Array.AsReadOnly(new[] { BusinessModules.Clientes }),
        BusinessModules.Pagos => Array.AsReadOnly(new[] { BusinessModules.Cobros }),
        _ => Array.Empty<string>()
    };
    public IReadOnlyList<ModuleAction> Actions => Code switch
    {
        BusinessModules.Clientes => new ModuleAction[]
        {
            new("consultar", "Consultar clientes", Permissions.ClientesRead, false),
            new("crear", "Crear clientes", Permissions.ClientesWrite, true, true),
            new("modificar", "Modificar clientes", Permissions.ClientesWrite, true)
        },
        BusinessModules.Cobros => new ModuleAction[]
        {
            new("consultar", "Consultar cobros", Permissions.CobrosRead, false),
            new("crear", "Crear cobros", Permissions.CobrosCreate, true, true),
            new("modificar", "Modificar cobros", Permissions.CobrosUpdate, true)
        },
        BusinessModules.Pagos => new ModuleAction[]
        {
            new("consultar", "Consultar pagos", Permissions.PagosRead, false),
            new("pago-total", "Registrar pago total", Permissions.PagosTotal, true),
            new("abono", "Registrar abono", Permissions.PagosAbono, true)
        },
        BusinessModules.Flujos => new ModuleAction[]
        {
            new("consultar", "Consultar solicitudes autorizadas", Permissions.FlujosAccess, false),
            new("solicitar", "Crear solicitudes", Permissions.FlujosSolicitar, true, true),
            new("resolver", "Resolver solicitudes asignadas", Permissions.FlujosResolver, true),
            new("configurar", "Configurar reglas y reasignar", Permissions.UsuariosManage, true)
        },
        "estructura-empresarial" => new ModuleAction[]
        {
            new("consultar", "Consultar estructura", Permissions.UsuariosManage, false),
            new("crear", "Crear unidades", Permissions.UsuariosManage, true),
            new("modificar", "Modificar unidades", Permissions.UsuariosManage, true),
            new("asignar-sucursal", "Administrar asignaciones de sucursal", Permissions.UsuariosManage, true)
        },
        _ => Array.Empty<ModuleAction>()
    };
    public bool BackendAvailable => Actions.Count != 0;
    public bool SupportsAdmission => Actions.Any(action => action.RequiresAdmission);
}

internal static class ModuleCatalog
{
    public static string? AdmissionPolicy(string code) => All.FirstOrDefault(module =>
        string.Equals(module.Code, code, StringComparison.Ordinal))?.Actions
        .FirstOrDefault(action => action.RequiresAdmission)?.Policy;

    public static bool SupportsAdmission(string code) => AdmissionPolicy(code) is not null;

    public static IReadOnlyList<ModuleDefinition> All
    {
        get;
    } = Array.AsReadOnly(new ModuleDefinition[]
    {
        new(BusinessModules.Clientes, "comercial", "Clientes", "Personas y empresas vinculadas a la organización."),
        new(BusinessModules.Cobros, "finanzas", "Cobros", "Obligaciones, saldos y seguimiento de cobros."),
        new(BusinessModules.Pagos, "finanzas", "Pagos y abonos", "Registro y consulta de pagos y abonos."),
        new("estructura-empresarial", "administracion", "Estructura empresarial", "Catálogo de sucursales, departamentos y centros de costos."),
        new(BusinessModules.Flujos, "administracion", "Flujos de aprobación", "Reglas administrativas, solicitudes y decisiones de uno o dos responsables en secuencia."),
        new("ventas-crm", "comercial", "Ventas y CRM", "Prospectos, cotizaciones, pedidos, ventas y punto de venta."),
        new("inventario", "inventario", "Inventario y logística", "Productos, stock, bodegas, kardex, lotes y despachos."),
        new("compras", "compras", "Compras y proveedores", "Abastecimiento, órdenes de compra y recepción."),
        new("tesoreria", "finanzas", "Tesorería", "Ingresos, egresos, cajas, bancos, conciliación y presupuestos."),
        new("contabilidad", "contabilidad", "Contabilidad", "Partida doble, libros, estados financieros y patrimonio."),
        new("facturacion", "facturacion", "Facturación", "Documentos comerciales, notas y facturación electrónica."),
        new("cooperativas", "cooperativas", "Cooperativas y crédito", "Asociados, aportes, préstamos y ahorro autorizado."),
        new("proyectos", "proyectos", "Proyectos e interventoría", "Contratos, cronogramas, actas y avances."),
        new("recursos-humanos", "recursos-humanos", "Recursos humanos", "Empleados, nómina, bienestar, ahorro y relaciones laborales."),
        new("pqrs", "pqrs", "PQRS y calidad", "Reclamaciones comerciales, garantías y resolución de casos."),
        new("finanzas-personales", "personal", "Finanzas personales", "Presupuestos, gastos, metas de ahorro y patrimonio personal."),
        new("analitica", "analitica", "Analítica e integraciones", "Indicadores, exportaciones, automatización e integraciones.")
    });
}
