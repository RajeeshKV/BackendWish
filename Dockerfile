# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY .editorconfig ./
COPY src/WishlistBackend.Domain/WishlistBackend.Domain.csproj src/WishlistBackend.Domain/
COPY src/WishlistBackend.Application/WishlistBackend.Application.csproj src/WishlistBackend.Application/
COPY src/WishlistBackend.Infrastructure/WishlistBackend.Infrastructure.csproj src/WishlistBackend.Infrastructure/
COPY src/WishlistBackend.Api/WishlistBackend.Api.csproj src/WishlistBackend.Api/
RUN dotnet restore src/WishlistBackend.Api/WishlistBackend.Api.csproj

COPY src/ src/
RUN dotnet publish src/WishlistBackend.Api/WishlistBackend.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://0.0.0.0:10000
ENV PORT=10000

USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["dotnet", "WishlistBackend.Api.dll"]