FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY TekniTek.Api/TekniTek.Api.csproj TekniTek.Api/
RUN dotnet restore TekniTek.Api/TekniTek.Api.csproj

COPY TekniTek.Api/ TekniTek.Api/
WORKDIR /src/TekniTek.Api
RUN dotnet publish TekniTek.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Staging
EXPOSE 10000

COPY --from=build /app/publish .

# Render proporciona PORT en runtime; no se fija un puerto de producción en el código.
ENTRYPOINT ["sh", "-c", "dotnet TekniTek.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
