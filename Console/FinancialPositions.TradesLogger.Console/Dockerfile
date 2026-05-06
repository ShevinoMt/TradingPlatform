FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Console/FinancialPositions.TradesLogger.Console/FinancialPositions.TradesLogger.Console.csproj", "Console/FinancialPositions.TradesLogger.Console/"]
COPY ["Models/FinancialPositions.Core/FinancialPositions.Core.csproj", "Models/FinancialPositions.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/FinancialPositions.Infrastructure.MessageBus.Core.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/FinancialPositions.Infrastructure.MessageBus.RabbitMq.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/"]
RUN dotnet restore "./Console/FinancialPositions.TradesLogger.Console/FinancialPositions.TradesLogger.Console.csproj"
COPY . .
WORKDIR "/src/Console/FinancialPositions.TradesLogger.Console"
RUN dotnet build "./FinancialPositions.TradesLogger.Console.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FinancialPositions.TradesLogger.Console.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinancialPositions.TradesLogger.dll"]
