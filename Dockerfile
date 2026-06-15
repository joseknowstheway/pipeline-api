# --- Build stage: compile and publish with the full SDK ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish PipelineAPI -c Release -o /app

# --- Runtime stage: only the ASP.NET runtime, no SDK/build tools ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "PipelineAPI.dll"]
