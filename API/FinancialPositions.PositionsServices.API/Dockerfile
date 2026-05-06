FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["API/FinancialPositions.PositionsServices.API/FinancialPositions.PositionsServices.API.csproj", "API/FinancialPositions.PositionsServices.API/"]
COPY ["Models/FinancialPositions.Core/FinancialPositions.Core.csproj", "Models/FinancialPositions.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/FinancialPositions.Infrastructure.MessageBus.Core.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/FinancialPositions.Infrastructure.MessageBus.RabbitMq.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/"]
COPY ["Repositories/FiancialPositions.Repositories.Core/FiancialPositions.Repositories.Core.csproj", "Repositories/FiancialPositions.Repositories.Core/"]
COPY ["Repositories/FinancialPositions.PositionsServices.Repositories.EF/FinancialPositions.PositionsServices.Repositories.EF.csproj", "Repositories/FinancialPositions.PositionsServices.Repositories.EF/"]
COPY ["Services/FinancialPositions.PositionsServices.Services.Core/FinancialPositions.PositionsServices.Services.Core.csproj", "Services/FinancialPositions.PositionsServices.Services.Core/"]
COPY ["Services/FinancialPositions.PositionsServices.Services/FinancialPositions.PositionsServices.Services.csproj", "Services/FinancialPositions.PositionsServices.Services/"]
RUN dotnet restore "./API/FinancialPositions.PositionsServices.API/FinancialPositions.PositionsServices.API.csproj"
COPY . .
WORKDIR "/src/API/FinancialPositions.PositionsServices.API"
RUN dotnet build "./FinancialPositions.PositionsServices.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FinancialPositions.PositionsServices.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinancialPositions.PositionsServices.API.dll"]
