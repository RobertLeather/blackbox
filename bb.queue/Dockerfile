# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["bb.queue/bb.queue.csproj", "bb.queue/"]
COPY ["bb.db/bb.db.csproj", "bb.db/"]
COPY ["bb.domain/bb.domain.csproj", "bb.domain/"]
RUN dotnet restore "bb.queue/bb.queue.csproj"

COPY . .
WORKDIR "/src/bb.queue"
RUN dotnet publish "bb.queue.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "bb.queue.dll"]
