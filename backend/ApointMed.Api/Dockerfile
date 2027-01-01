FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Packages.props global.json ./
COPY backend/ApointMed.Api/ApointMed.Api.csproj backend/ApointMed.Api/
RUN dotnet restore backend/ApointMed.Api/ApointMed.Api.csproj

COPY backend/ApointMed.Api/ backend/ApointMed.Api/
RUN dotnet publish backend/ApointMed.Api/ApointMed.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "ApointMed.Api.dll"]
