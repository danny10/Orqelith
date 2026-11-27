using OrqelithCommon.Security;

namespace OrqelithClientes.Tests;

internal sealed class AllowModuleAdmissionForTest : IModuleAdmission
{
    public Task RequireNewOperationAsync(string code) => Task.CompletedTask;
}
