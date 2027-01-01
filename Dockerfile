FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY Ploc.Ploud.Library/Ploc.Ploud.Library.csproj Ploc.Ploud.Library/
COPY Ploc.Ploud.Api/Ploc.Ploud.Api.csproj Ploc.Ploud.Api/
RUN dotnet restore Ploc.Ploud.Api/Ploc.Ploud.Api.csproj
COPY Ploc.Ploud.Library/ Ploc.Ploud.Library/
COPY Ploc.Ploud.Api/ Ploc.Ploud.Api/
COPY sdk/js/src/ sdk/js/src/
RUN dotnet publish Ploc.Ploud.Api/Ploc.Ploud.Api.csproj -c Release --no-restore -o /out \
    && rm -rf /out/runtimes/win* /out/runtimes/osx* /out/runtimes/linux-musl* \
    && mkdir -p /out/data /out/config

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build --chown=1654:1654 /out ./
USER 1654
EXPOSE 8080
VOLUME ["/app/data", "/app/config"]
ENTRYPOINT ["dotnet", "Ploc.Ploud.Api.dll"]
