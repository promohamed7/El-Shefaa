# The API for running Wasla on your own machine (docker compose up). Not used in CI.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Shefaa.slnx ./
COPY src/Shefaa.Core/Shefaa.Core.csproj src/Shefaa.Core/
COPY src/Shefaa.Data/Shefaa.Data.csproj src/Shefaa.Data/
COPY src/Shefaa.Services/Shefaa.Services.csproj src/Shefaa.Services/
COPY src/Shefaa.API/Shefaa.API.csproj src/Shefaa.API/
RUN dotnet restore src/Shefaa.API/Shefaa.API.csproj
COPY src/ src/
RUN dotnet publish src/Shefaa.API/Shefaa.API.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
# Uploads (and the optional OCR language file) and the keys that sign email links live here; compose mounts volumes
# on both so they survive restarts.
RUN mkdir -p /home/app/.local/share/Shefaa/uploads /home/app/.local/share/Shefaa/tessdata /home/app/.aspnet \
    && chown -R app:app /home/app/.local /home/app/.aspnet
COPY --from=build /out .
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shefaa.API.dll"]
