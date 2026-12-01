FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY Admin/Admin.csproj Admin/
RUN dotnet restore Admin/Admin.csproj
COPY Admin/ Admin/
RUN dotnet publish Admin/Admin.csproj -c Release -o /app/publish --no-restore
FROM nginx:1.29-alpine
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
COPY Admin/nginx.conf /etc/nginx/conf.d/default.conf
