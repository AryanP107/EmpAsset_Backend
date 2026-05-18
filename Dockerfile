# Use the official .NET SDK image to build and publish the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the project files and restore dependencies
COPY ["EmpAsset.API/EmpAsset.API.csproj", "EmpAsset.API/"]
COPY ["EmpAsset.Core/EmpAsset.Core.csproj", "EmpAsset.Core/"]
COPY ["EmpAsset.Infrastructure/EmpAsset.Infrastructure.csproj", "EmpAsset.Infrastructure/"]
RUN dotnet restore "EmpAsset.API/EmpAsset.API.csproj"

# Copy the remaining source code and build the application
COPY . .
WORKDIR "/src/EmpAsset.API"
RUN dotnet build "EmpAsset.API.csproj" -c Release -o /app/build
RUN dotnet publish "EmpAsset.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use the ASP.NET runtime image to run the app
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Expose port and configure ASP.NET 
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "EmpAsset.API.dll"]





## Use the official .NET SDK image to build and publish the app
#FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
#WORKDIR /src
#
## Copy the project files and restore dependencies
#COPY ["EmpAsset.API/EmpAsset.API.csproj", "EmpAsset.API/"]
#COPY ["EmpAsset.Core/EmpAsset.Core.csproj", "EmpAsset.Core/"]
#COPY ["EmpAsset.Infrastructure/EmpAsset.Infrastructure.csproj", "EmpAsset.Infrastructure/"]
#RUN dotnet restore "EmpAsset.API/EmpAsset.API.csproj"
#
## Copy the remaining source code and build the application
#COPY . .
#WORKDIR "/src/EmpAsset.API"
#RUN dotnet build "EmpAsset.API.csproj" -c Release -o /app/build
#RUN dotnet publish "EmpAsset.API.csproj" -c Release -o /app/publish /p:UseAppHost=false
#
## Use the ASP.NET runtime image to run the app
#FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
#WORKDIR /app
#
## Ensure it uses port 8080 or whichever you configured
#EXPOSE 8080
#ENV ASPNETCORE_URLS=http://+:8080
#
#COPY --from=build /app/publish .
#
#ENTRYPOINT ["dotnet", "EmpAsset.API.dll"]