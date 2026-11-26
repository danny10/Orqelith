using System;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Auth.Services;

public sealed class RecoveryTokenOptions : DataProtectionTokenProviderOptions
{
    public RecoveryTokenOptions()
    {
        Name = "Orqelith.PasswordRecovery.v1";
        TokenLifespan = TimeSpan.FromMinutes(30);
    }
}
public sealed class RecoveryTokenProvider : DataProtectorTokenProvider<Usuario>
{
    public const string ProviderName = "OrqelithPasswordRecovery";
    public RecoveryTokenProvider(IDataProtectionProvider provider, IOptions<RecoveryTokenOptions> options,
        ILogger<DataProtectorTokenProvider<Usuario>> logger) : base(provider, options, logger) { }
}
