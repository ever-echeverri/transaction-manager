# Build context: TransactionService/
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY TransactionService.sln ./
COPY src/TransactionService.Domain/TransactionService.Domain.csproj src/TransactionService.Domain/
COPY src/TransactionService.Application/TransactionService.Application.csproj src/TransactionService.Application/
COPY src/TransactionService.Infrastructure/TransactionService.Infrastructure.csproj src/TransactionService.Infrastructure/
COPY src/TransactionService.Api/TransactionService.Api.csproj src/TransactionService.Api/

RUN dotnet restore src/TransactionService.Api/TransactionService.Api.csproj

COPY . .
RUN dotnet publish src/TransactionService.Api/TransactionService.Api.csproj \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TransactionService.Api.dll"]
