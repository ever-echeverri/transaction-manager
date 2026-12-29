# Build context: AntiFraudService/
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY AntiFraudService.sln ./
COPY src/AntiFraud.Worker/AntiFraud.Worker.csproj src/AntiFraud.Worker/

RUN dotnet restore src/AntiFraud.Worker/AntiFraud.Worker.csproj

COPY . .
RUN dotnet publish src/AntiFraud.Worker/AntiFraud.Worker.csproj \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
ENV DOTNET_ENVIRONMENT=Production
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AntiFraud.Worker.dll"]
