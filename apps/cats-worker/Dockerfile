FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["apps/common/CatCafe.Contracts/CatCafe.Contracts.csproj", "apps/common/CatCafe.Contracts/"]
COPY ["apps/cats-worker/src/CatCafe.CatsWorker.Domain/CatCafe.CatsWorker.Domain.csproj", "apps/cats-worker/src/CatCafe.CatsWorker.Domain/"]
COPY ["apps/cats-worker/src/CatCafe.CatsWorker.Application/CatCafe.CatsWorker.Application.csproj", "apps/cats-worker/src/CatCafe.CatsWorker.Application/"]
COPY ["apps/cats-worker/src/CatCafe.CatsWorker.Infrastructure/CatCafe.CatsWorker.Infrastructure.csproj", "apps/cats-worker/src/CatCafe.CatsWorker.Infrastructure/"]
COPY ["apps/cats-worker/src/CatCafe.CatsWorker.Host/CatCafe.CatsWorker.Host.csproj", "apps/cats-worker/src/CatCafe.CatsWorker.Host/"]

RUN dotnet restore "apps/cats-worker/src/CatCafe.CatsWorker.Host/CatCafe.CatsWorker.Host.csproj"

COPY ["apps/common/CatCafe.Contracts/", "apps/common/CatCafe.Contracts/"]
COPY ["apps/cats-worker/src/", "apps/cats-worker/src/"]

WORKDIR "/src/apps/cats-worker/src/CatCafe.CatsWorker.Host"
RUN dotnet publish "CatCafe.CatsWorker.Host.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

RUN apt-get update && apt-get install -y --no-install-recommends curl libcap2-bin \
    && setcap 'cap_net_bind_service=+ep' /usr/share/dotnet/dotnet \
    && rm -rf /var/lib/apt/lists/*

USER app
ENV ASPNETCORE_URLS=http://0.0.0.0:80 \
    ASPNETCORE_HTTP_PORTS=80
EXPOSE 80

ENTRYPOINT ["dotnet", "CatCafe.CatsWorker.Host.dll"]
