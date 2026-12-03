namespace OrqelithAuth.Modules.Flujos.Entities;

internal static class FlujoStatus
{
    internal const string Pending = "pendiente";
    internal const string Approved = "aprobada";
    internal const string Rejected = "rechazada";
    internal const string Cancelled = "cancelada";
}

internal static class FlujoAction
{
    internal const string Approve = "aprobar";
    internal const string Reject = "rechazar";
    internal const string Cancel = "cancelar";
    internal const string Reassign = "reasignar";
    internal const string ApproveStage = "aprobar.etapa";
}
