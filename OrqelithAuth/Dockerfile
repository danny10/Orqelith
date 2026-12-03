ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0
ARG DOTNET_RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0
FROM ${DOTNET_SDK_IMAGE} AS build
WORKDIR /src
COPY Directory.Packages.props ./
COPY OrqelithCommon/OrqelithCommon.csproj OrqelithCommon/
COPY OrqelithAuth/OrqelithAuth.csproj OrqelithAuth/
RUN dotnet restore OrqelithAuth/OrqelithAuth.csproj
COPY OrqelithCommon/ OrqelithCommon/
COPY OrqelithAuth/ OrqelithAuth/
RUN dotnet publish OrqelithAuth/OrqelithAuth.csproj -c Release --no-restore -o /app/publish

FROM ${DOTNET_RUNTIME_IMAGE} AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
# Both default Identity and dedicated Auth/MFA key rings must survive recreation.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /home/app/.local/share/Orqelith/MfaKeys \
    && chown -R app:app /home/app \
    && chmod 700 /home/app/.aspnet/DataProtection-Keys /home/app/.local/share/Orqelith/MfaKeys
ENV HOME=/home/app
ENV Security__MfaKeyDirectory=/home/app/.local/share/Orqelith/MfaKeys
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=4 CMD ["bash", "-ec", "exec 3<>/dev/tcp/127.0.0.1/8080; printf 'GET /health HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3; read -r line <&3; [[ \"$line\" == 'HTTP/1.1 200 '* ]]"]
ENTRYPOINT ["dotnet", "OrqelithAuth.dll"]
