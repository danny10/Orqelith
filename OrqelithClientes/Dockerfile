ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0
ARG DOTNET_RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0
FROM ${DOTNET_SDK_IMAGE} AS build
WORKDIR /src
COPY Directory.Packages.props ./
COPY OrqelithCommon/OrqelithCommon.csproj OrqelithCommon/
COPY OrqelithClientes/OrqelithClientes.csproj OrqelithClientes/
RUN dotnet restore OrqelithClientes/OrqelithClientes.csproj
COPY OrqelithCommon/ OrqelithCommon/
COPY OrqelithClientes/ OrqelithClientes/
RUN dotnet publish OrqelithClientes/OrqelithClientes.csproj -c Release --no-restore -o /app/publish

FROM ${DOTNET_RUNTIME_IMAGE} AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=4 CMD ["bash", "-ec", "exec 3<>/dev/tcp/127.0.0.1/8080; printf 'GET /health HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3; read -r line <&3; [[ \"$line\" == 'HTTP/1.1 200 '* ]]"]
ENTRYPOINT ["dotnet", "OrqelithClientes.dll"]
