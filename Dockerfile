 # --- runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# --- build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# 1) Skopiuj cały moduł (eliminuje 'partial restore')
COPY . .

# 2) Restore na kompletnym drzewie projektu
WORKDIR "/src/ProjektZespolowy.SplitPayment/src/ProjektZespolowy.SplitPayment"
RUN dotnet restore "ProjektZespolowy.SplitPayment.csproj"

# 3) Publish (kompilacja + trymowanie hosta)
RUN dotnet publish "ProjektZespolowy.SplitPayment.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

# --- final
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProjektZespolowy.SplitPayment.dll"]

