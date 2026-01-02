FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["FileStorageService.csproj", "./"]
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
# Создаем папку для загрузок
RUN mkdir -p /app/uploads 
EXPOSE 8080
ENTRYPOINT ["dotnet", "FileStorageService.dll"]