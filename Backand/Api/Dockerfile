FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY Backand/Domain/Domain.csproj Backand/Domain/
COPY Backand/Application/Application.csproj Backand/Application/
COPY Backand/Infrastructure/Infrastructure.csproj Backand/Infrastructure/
COPY Backand/Api/Api.csproj Backand/Api/
RUN dotnet restore Backand/Api/Api.csproj
COPY Backand/ Backand/
RUN dotnet publish Backand/Api/Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app
RUN addgroup -S omuz && adduser -S omuz -G omuz && mkdir -p /app/data /app/logs && chown -R omuz:omuz /app
COPY --from=build --chown=omuz:omuz /app/publish .
USER omuz
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
