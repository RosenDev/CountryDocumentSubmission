FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so that restored packages stay cached until a dependency changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Common/CountrySubmission.Common.Configuration/*.csproj src/Common/CountrySubmission.Common.Configuration/
COPY src/Common/CountrySubmission.Common.Infrastructure/*.csproj src/Common/CountrySubmission.Common.Infrastructure/
COPY src/Application/CountrySubmission.Submissions.Contracts/*.csproj src/Application/CountrySubmission.Submissions.Contracts/
COPY src/Application/CountrySubmission.Submissions/*.csproj src/Application/CountrySubmission.Submissions/
COPY src/Api/CountrySubmission.Api/*.csproj src/Api/CountrySubmission.Api/
RUN dotnet restore src/Api/CountrySubmission.Api

COPY src/ src/
RUN dotnet publish src/Api/CountrySubmission.Api --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CountrySubmission.Api.dll"]
