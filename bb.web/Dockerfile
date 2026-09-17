# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["bb.web/bb.web.csproj", "bb.web/"]
COPY ["bb.domain/bb.domain.csproj", "bb.domain/"]
RUN dotnet restore "bb.web/bb.web.csproj"

COPY . .
WORKDIR "/src/bb.web"
RUN dotnet publish "bb.web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "bb.web.dll"]
