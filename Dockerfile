
# Stage 1: Build the application
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["Player-Avoid-List.csproj", "./"]

# Restore NuGet packages
RUN dotnet restore "Player-Avoid-List.csproj"

# Copy the remaining source code
COPY . .

# Publish the application
RUN dotnet publish "Player-Avoid-List.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Run the application
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "Player-Avoid-List.dll"]
