
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Resilience.Api/Resilience.Api.csproj", "Resilience.Api/"]
RUN dotnet restore "Resilience.Api/Resilience.Api.csproj"

COPY . .
WORKDIR "/src/Resilience.Api"
RUN dotnet publish "Resilience.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Resilience.Api.dll"]
