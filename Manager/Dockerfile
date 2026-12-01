FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY Manager/Manager.csproj Manager/
RUN dotnet restore Manager/Manager.csproj
COPY Manager/ Manager/
RUN dotnet publish Manager/Manager.csproj -c Release -o /app/publish --no-restore
FROM nginx:1.29-alpine
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
COPY Manager/nginx.conf /etc/nginx/conf.d/default.conf
