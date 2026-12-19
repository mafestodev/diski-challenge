FROM node:22-alpine AS web-build
WORKDIR /src/web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /src/DiskiChallenge
COPY DiskiChallenge/DiskiChallenge.Core/DiskiChallenge.Core.csproj DiskiChallenge.Core/
COPY DiskiChallenge/DiskiChallenge.API/DiskiChallenge.API.csproj DiskiChallenge.API/
RUN dotnet restore DiskiChallenge.API/DiskiChallenge.API.csproj
COPY DiskiChallenge/DiskiChallenge.Core/ DiskiChallenge.Core/
COPY DiskiChallenge/DiskiChallenge.API/ DiskiChallenge.API/
RUN dotnet publish DiskiChallenge.API/DiskiChallenge.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=api-build /app/publish ./
COPY --from=web-build /src/web/dist ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
ENV RUN_MIGRATIONS=true
EXPOSE 8080
ENTRYPOINT ["dotnet", "DiskiChallenge.API.dll"]
