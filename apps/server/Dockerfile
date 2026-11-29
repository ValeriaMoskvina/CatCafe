FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["apps/common/CatCafe.Contracts/CatCafe.Contracts.csproj", "apps/common/CatCafe.Contracts/"]
COPY ["apps/server/src/CatCafe.Server.Domain/CatCafe.Server.Domain.csproj", "apps/server/src/CatCafe.Server.Domain/"]
COPY ["apps/server/src/CatCafe.Server.Application/CatCafe.Server.Application.csproj", "apps/server/src/CatCafe.Server.Application/"]
COPY ["apps/server/src/CatCafe.Server.Infrastructure/CatCafe.Server.Infrastructure.csproj", "apps/server/src/CatCafe.Server.Infrastructure/"]
COPY ["apps/server/src/CatCafe.Server.Api/CatCafe.Server.Api.csproj", "apps/server/src/CatCafe.Server.Api/"]

RUN dotnet restore "apps/server/src/CatCafe.Server.Api/CatCafe.Server.Api.csproj"

COPY ["apps/common/CatCafe.Contracts/", "apps/common/CatCafe.Contracts/"]
COPY ["apps/server/src/", "apps/server/src/"]

WORKDIR "/src/apps/server/src/CatCafe.Server.Api"
RUN dotnet publish "CatCafe.Server.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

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

ENTRYPOINT ["dotnet", "CatCafe.Server.Api.dll"]
