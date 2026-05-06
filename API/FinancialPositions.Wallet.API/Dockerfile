FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["API/FinancialPositions.Wallet.API/FinancialPositions.Wallet.API.csproj", "API/FinancialPositions.Wallet.API/"]
COPY ["Models/FinancialPositions.Core/FinancialPositions.Core.csproj", "Models/FinancialPositions.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/FinancialPositions.Infrastructure.MessageBus.Core.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.Core/"]
COPY ["Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/FinancialPositions.Infrastructure.MessageBus.RabbitMq.csproj", "Infrastructure/FinancialPositions.Infrastructure.MessageBus.RabbitMq/"]
COPY ["Repositories/FiancialPositions.Repositories.Core/FiancialPositions.Repositories.Core.csproj", "Repositories/FiancialPositions.Repositories.Core/"]
COPY ["Repositories/FinancialPositions.Wallet.Repositories.EF/FinancialPositions.Wallet.Repositories.EF.csproj", "Repositories/FinancialPositions.Wallet.Repositories.EF/"]
COPY ["Services/FinancialPositions.Wallet.Services.Core/FinancialPositions.Wallet.Services.Core.csproj", "Services/FinancialPositions.Wallet.Services.Core/"]
COPY ["Services/FinancialPositions.Wallet.Services/FinancialPositions.Wallet.Services.csproj", "Services/FinancialPositions.Wallet.Services/"]
RUN dotnet restore "./API/FinancialPositions.Wallet.API/FinancialPositions.Wallet.API.csproj"
COPY . .
WORKDIR "/src/API/FinancialPositions.Wallet.API"
RUN dotnet build "./FinancialPositions.Wallet.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FinancialPositions.Wallet.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinancialPositions.Wallet.API.dll"]
