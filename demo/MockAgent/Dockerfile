FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MockAgent.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 5002
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-5002} dotnet MockAgent.dll"]
