# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["bb.api/bb.api.csproj", "bb.api/"]
COPY ["bb.queue/bb.queue.csproj", "bb.queue/"]
COPY ["bb.db/bb.db.csproj", "bb.db/"]
COPY ["bb.domain/bb.domain.csproj", "bb.domain/"]
RUN dotnet restore "bb.api/bb.api.csproj"

COPY . .
WORKDIR "/src/bb.api"
RUN dotnet publish "bb.api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "bb.api.dll"]
