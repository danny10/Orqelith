namespace OrqelithCommon.Contracts.Clientes;

public static class ClienteFieldLimits
{
    public const int Nombres = 120;
    public const int Apellidos = 120;
    public const int RazonSocial = 240;
    public const int NombreDisplay = Nombres + Apellidos + 1;
}
