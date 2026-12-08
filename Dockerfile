FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so that restored packages stay cached until a dependency changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/CountrySubmission.Domain/*.csproj src/CountrySubmission.Domain/
COPY src/CountrySubmission.Application/*.csproj src/CountrySubmission.Application/
COPY src/CountrySubmission.Infrastructure/*.csproj src/CountrySubmission.Infrastructure/
COPY src/CountrySubmission.Api/*.csproj src/CountrySubmission.Api/
RUN dotnet restore src/CountrySubmission.Api

COPY src/ src/
RUN dotnet publish src/CountrySubmission.Api --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CountrySubmission.Api.dll"]
