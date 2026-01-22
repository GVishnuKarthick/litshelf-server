# Stage 1: Build the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["BookLibraryApi.csproj", "."]
RUN dotnet restore "BookLibraryApi.csproj"
COPY . .
WORKDIR "/src"
RUN dotnet publish "BookLibraryApi.csproj" -c Release -o /app/publish

# Stage 2: Run the app
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "BookLibraryApi.dll"]