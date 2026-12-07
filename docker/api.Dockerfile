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
# OCR of medicine packs: the Tesseract NuGet package only ships Windows libraries, so on Linux it uses the system
# ones under the file names it looks for, with the English language data from the same package set.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libtesseract5 liblept5 tesseract-ocr-eng \
    && rm -rf /var/lib/apt/lists/*
# Uploads (and the optional OCR language file) and the keys that sign email links live here; compose mounts volumes
# on both so they survive restarts.
RUN mkdir -p /home/app/.local/share/Shefaa/uploads /home/app/.local/share/Shefaa/tessdata /home/app/.aspnet \
    && chown -R app:app /home/app/.local /home/app/.aspnet
COPY --from=build /out .
RUN L=/usr/lib/x86_64-linux-gnu \
    && ln -sf $L/liblept.so.5 /app/x64/libleptonica-1.82.0.so \
    && ln -sf $L/libtesseract.so.5 /app/x64/libtesseract50.so \
    && ln -sf $L/libdl.so.2 $L/libdl.so
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    Ocr__TessdataPath=/usr/share/tesseract-ocr/5/tessdata
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shefaa.API.dll"]
