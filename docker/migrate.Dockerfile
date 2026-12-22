# Builds an EF Core migrations bundle and runs it: it applies the pending migrations and exits.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source

COPY dotnet-tools.json ./
RUN dotnet tool restore

COPY src/ src/
RUN dotnet restore src/ValMati.SkillsPlayground.Api
RUN dotnet ef migrations bundle --project src/ValMati.SkillsPlayground.Api --output /bundle/efbundle

# The bundle needs the ASP.NET Core runtime, because it starts from the web project.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /bundle
COPY --from=build /bundle/efbundle ./
ENTRYPOINT ["./efbundle"]
