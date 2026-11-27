FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["apps/common/CatCafe.Contracts/CatCafe.Contracts.csproj", "apps/common/CatCafe.Contracts/"]
COPY ["apps/cats-brain/src/CatCafe.CatsBrain.Domain/CatCafe.CatsBrain.Domain.csproj", "apps/cats-brain/src/CatCafe.CatsBrain.Domain/"]
COPY ["apps/cats-brain/src/CatCafe.CatsBrain.Application/CatCafe.CatsBrain.Application.csproj", "apps/cats-brain/src/CatCafe.CatsBrain.Application/"]
COPY ["apps/cats-brain/src/CatCafe.CatsBrain.Infrastructure/CatCafe.CatsBrain.Infrastructure.csproj", "apps/cats-brain/src/CatCafe.CatsBrain.Infrastructure/"]
COPY ["apps/cats-brain/src/CatCafe.CatsBrain.Host/CatCafe.CatsBrain.Host.csproj", "apps/cats-brain/src/CatCafe.CatsBrain.Host/"]

RUN dotnet restore "apps/cats-brain/src/CatCafe.CatsBrain.Host/CatCafe.CatsBrain.Host.csproj"

COPY ["apps/common/CatCafe.Contracts/", "apps/common/CatCafe.Contracts/"]
COPY ["apps/cats-brain/src/", "apps/cats-brain/src/"]

WORKDIR "/src/apps/cats-brain/src/CatCafe.CatsBrain.Host"
RUN dotnet publish "CatCafe.CatsBrain.Host.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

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

ENTRYPOINT ["dotnet", "CatCafe.CatsBrain.Host.dll"]
