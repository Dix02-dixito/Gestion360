FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src
COPY Directory.Build.props global.json ./
COPY Gestion360.Domain/*.csproj Gestion360.Domain/
COPY Gestion360.Application/*.csproj Gestion360.Application/
COPY Gestion360.Infrastructure/*.csproj Gestion360.Infrastructure/
COPY Gestion360.Api/*.csproj Gestion360.Api/
RUN dotnet restore Gestion360.Api/Gestion360.Api.csproj
COPY Gestion360.Domain/ Gestion360.Domain/
COPY Gestion360.Application/ Gestion360.Application/
COPY Gestion360.Infrastructure/ Gestion360.Infrastructure/
COPY Gestion360.Api/ Gestion360.Api/
ARG CONFIGURATION=Debug
RUN --mount=type=secret,id=sixlabors \
    if [ -s /run/secrets/sixlabors ]; then export SixLaborsLicenseFile=/run/secrets/sixlabors; fi && \
    dotnet publish Gestion360.Api/Gestion360.Api.csproj --no-restore -c "$CONFIGURATION" -o /salida -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS final
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core curl \
    && apt-get clean && mkdir -p /app/wwwroot/uploads /app/logs && chown -R app:app /app
COPY --from=build --chown=app:app /salida/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet","Gestion360.Api.dll"]
