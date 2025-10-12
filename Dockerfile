# --- runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# --- build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# 1) Copy tylko csproj (lepszy cache)
COPY src/ProjektZespolowy.SplitPayment/ProjektZespolowy.SplitPayment.csproj ./ProjektZespolowy.SplitPayment/

# 2) Restore na poprawnej ścieżce (bez custom nuget.config)
RUN dotnet restore "./ProjektZespolowy.SplitPayment/ProjektZespolowy.SplitPayment.csproj"

# 3) Dociągamy resztę źródeł
COPY src/ ./

# 4) Publish (kompilacja)
WORKDIR /src/ProjektZespolowy.SplitPayment
RUN dotnet publish "ProjektZespolowy.SplitPayment.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    /p:UseAppHost=false \
    --no-restore

# --- final
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProjektZespolowy.SplitPayment.dll"]
