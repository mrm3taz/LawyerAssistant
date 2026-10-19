# Disposable Render Free demo; API/Blazor Web share a single container.
# Docker build context: project repository root (NOT deploy/render).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS publish
WORKDIR /src
COPY . .
RUN dotnet publish deploy/render/launcher/LawyerAssistant.RenderLauncher.csproj \
      -c Release -o /out/launcher /p:UseAppHost=false \
 && dotnet publish src/LawyerAssistant.Api/LawyerAssistant.Api.csproj \
      -c Release -o /out/api /p:UseAppHost=false \
 && dotnet publish src/LawyerAssistant.Web/LawyerAssistant.Web.csproj \
      -c Release -o /out/web /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=publish /out/launcher /app/launcher
COPY --from=publish /out/api /app/api
COPY --from=publish /out/web /app/web
ENV ASPNETCORE_ENVIRONMENT=Staging \
    DOTNET_ENVIRONMENT=Staging \
    PORT=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "/app/launcher/LawyerAssistant.RenderLauncher.dll"]
