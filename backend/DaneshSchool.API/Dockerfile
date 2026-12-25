FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore backend/DaneshSchool.API/DaneshSchool.API.csproj
RUN dotnet publish backend/DaneshSchool.API/DaneshSchool.API.csproj -c Release -o /app/publish --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 ASPNETCORE_ENVIRONMENT=Production DataProtection__KeyRingPath=/var/danesh/keys
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DaneshSchool.API.dll"]
