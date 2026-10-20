FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/GoodNightApp.SharedCore/*.csproj src/GoodNightApp.SharedCore/
COPY src/GoodNightApp.Domain/*.csproj src/GoodNightApp.Domain/
COPY src/GoodNightApp.Application/*.csproj src/GoodNightApp.Application/
COPY src/GoodNightApp.Infrastructure/*.csproj src/GoodNightApp.Infrastructure/
COPY src/GoodNightApp.Api/*.csproj src/GoodNightApp.Api/

RUN dotnet restore "src/GoodNightApp.Api/GoodNightApp.Api.csproj"

COPY src/ src/
RUN dotnet publish "src/GoodNightApp.Api/GoodNightApp.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

RUN apt-get update && apt-get install -y ca-certificates curl && update-ca-certificates && rm -rf /var/lib/apt/lists/*

EXPOSE 8080

ENTRYPOINT ["dotnet", "GoodNightApp.Api.dll"]
