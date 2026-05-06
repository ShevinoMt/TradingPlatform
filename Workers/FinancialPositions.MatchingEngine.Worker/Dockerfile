FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Workers/FinancialPositions.MatchingEngine.Worker/FinancialPositions.MatchingEngine.Worker.csproj", "Workers/FinancialPositions.MatchingEngine.Worker/"]
COPY ["Models/FinancialPositions.Core/FinancialPositions.Core.csproj", "Models/FinancialPositions.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/FinancialPositions.Infrastructure.MessageBus.Core.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/FinancialPositions.Infrastructure.MessageBus.RabbitMq.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/"]
COPY ["Services/FinancialPositions.MatchingEngine.Services.Core/FinancialPositions.MatchingEngine.Services.Core.csproj", "Services/FinancialPositions.MatchingEngine.Services.Core/"]
COPY ["Services/FinancialPositions.MatchingEngine.Services/FinancialPositions.MatchingEngine.Services.csproj", "Services/FinancialPositions.MatchingEngine.Services/"]
RUN dotnet restore "./Workers/FinancialPositions.MatchingEngine.Worker/FinancialPositions.MatchingEngine.Worker.csproj"
COPY . .
WORKDIR "/src/Workers/FinancialPositions.MatchingEngine.Worker"
RUN dotnet build "./FinancialPositions.MatchingEngine.Worker.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FinancialPositions.MatchingEngine.Worker.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinancialPositions.MatchingEngine.Worker.dll"]
