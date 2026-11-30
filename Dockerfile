FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY EduControl.Server.csproj ./
RUN dotnet restore EduControl.Server.csproj

COPY . ./
RUN dotnet publish EduControl.Server.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080

EXPOSE 8080

COPY --from=build /app/publish ./

USER app

CMD ["sh", "-c", "dotnet EduControl.Server.dll --urls http://0.0.0.0:${PORT:-8080}"]
