# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["bb.worker/bb.worker.csproj", "bb.worker/"]
RUN dotnet restore "bb.worker/bb.worker.csproj"

COPY . .
WORKDIR "/src/bb.worker"
RUN dotnet publish "bb.worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "bb.worker.dll"]
