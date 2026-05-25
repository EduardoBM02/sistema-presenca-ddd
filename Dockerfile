# 1. ETAPA DE BUILD (Usa o SDK completo para compilar o código)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
# Define o path de trabalho DENTRO do container
WORKDIR /src

# Copia o arquivo de projeto e restaura as dependências
COPY ["AttendanceApi/AttendanceApi.csproj", "AttendanceApi/"]
RUN dotnet restore "AttendanceApi/AttendanceApi.csproj"

# Copia o resto do código da sua máquina para dentro do path /src no container
COPY . .

# Muda o path de trabalho para a pasta do projeto
WORKDIR "/src/AttendanceApi"
# Compila o projeto
RUN dotnet build "AttendanceApi.csproj" -c Release -o /app/build

# 2. ETAPA DE PUBLICAÇÃO (Prepara os arquivos finais otimizados)
FROM build AS publish
RUN dotnet publish "AttendanceApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# 3. ETAPA DE PRODUÇÃO (Usa uma imagem super leve apenas para rodar o app)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
# Define o path final onde o app vai rodar
WORKDIR /app

# Expõe a porta padrão que o .NET 8 usa em containers
EXPOSE 8080

# Copia os arquivos gerados no path /app/publish da etapa anterior para cá
COPY --from=publish /app/publish .

# Comando de inicialização do sistema
ENTRYPOINT ["dotnet", "AttendanceApi.dll"]