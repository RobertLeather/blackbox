# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["bb.engine/bb.engine.csproj", "bb.engine/"]
COPY ["bb.db/bb.db.csproj", "bb.db/"]
COPY ["bb.domain/bb.domain.csproj", "bb.domain/"]
RUN dotnet restore "bb.engine/bb.engine.csproj"

COPY . .
WORKDIR "/src/bb.engine"
RUN dotnet publish "bb.engine.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "bb.engine.dll"]
