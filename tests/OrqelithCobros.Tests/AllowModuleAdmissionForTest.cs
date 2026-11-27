using OrqelithCommon.Security;

namespace OrqelithCobros.Tests;

internal sealed class AllowModuleAdmissionForTest : IModuleAdmission
{
    public Task RequireNewOperationAsync(string code) => Task.CompletedTask;
}
