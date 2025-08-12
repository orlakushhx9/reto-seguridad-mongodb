# Script de configuración para el Reto de Seguridad
# PowerShell script para configurar el entorno de desarrollo

Write-Host "=== Configuración del Reto de Seguridad ===" -ForegroundColor Green

# Verificar si Docker está instalado
Write-Host "Verificando Docker..." -ForegroundColor Yellow
try {
    docker --version | Out-Null
    Write-Host "✓ Docker encontrado" -ForegroundColor Green
} catch {
    Write-Host "✗ Docker no encontrado. Por favor instale Docker Desktop." -ForegroundColor Red
    exit 1
}

# Verificar si .NET 7 está instalado
Write-Host "Verificando .NET 7..." -ForegroundColor Yellow
try {
    $dotnetVersion = dotnet --version
    if ($dotnetVersion -like "7.*") {
        Write-Host "✓ .NET 7 encontrado: $dotnetVersion" -ForegroundColor Green
    } else {
        Write-Host "✗ .NET 7 no encontrado. Versión actual: $dotnetVersion" -ForegroundColor Red
        Write-Host "Por favor instale .NET 7 SDK." -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "✗ .NET no encontrado. Por favor instale .NET 7 SDK." -ForegroundColor Red
    exit 1
}

# Levantar MongoDB con Docker
Write-Host "Levantando MongoDB..." -ForegroundColor Yellow
try {
    docker-compose up -d
    Write-Host "✓ MongoDB iniciado" -ForegroundColor Green
} catch {
    Write-Host "✗ Error al levantar MongoDB" -ForegroundColor Red
    exit 1
}

# Esperar a que MongoDB esté listo
Write-Host "Esperando a que MongoDB esté listo..." -ForegroundColor Yellow
Start-Sleep -Seconds 10

# Restaurar dependencias
Write-Host "Restaurando dependencias..." -ForegroundColor Yellow
try {
    dotnet restore
    Write-Host "✓ Dependencias restauradas" -ForegroundColor Green
} catch {
    Write-Host "✗ Error al restaurar dependencias" -ForegroundColor Red
    exit 1
}

# Configurar user secrets
Write-Host "Configurando user secrets..." -ForegroundColor Yellow
try {
    cd src/RetoSeguridadConsole
    dotnet user-secrets init
    dotnet user-secrets set "MongoDB:ConnectionString" "mongodb://admin:admin123@localhost:27017"
    dotnet user-secrets set "Jwt:SecretKey" "your-super-secret-key-with-at-least-32-characters-for-jwt-signing"
    cd ../..
    Write-Host "✓ User secrets configurados" -ForegroundColor Green
} catch {
    Write-Host "✗ Error al configurar user secrets" -ForegroundColor Red
    exit 1
}

# Ejecutar tests
Write-Host "Ejecutando tests..." -ForegroundColor Yellow
try {
    dotnet test
    Write-Host "✓ Tests ejecutados exitosamente" -ForegroundColor Green
} catch {
    Write-Host "✗ Error al ejecutar tests" -ForegroundColor Red
    exit 1
}

Write-Host "`n=== Configuración completada ===" -ForegroundColor Green
Write-Host "Para ejecutar la aplicación:" -ForegroundColor Cyan
Write-Host "  cd src/RetoSeguridadConsole" -ForegroundColor White
Write-Host "  dotnet run" -ForegroundColor White
Write-Host "`nPara detener MongoDB:" -ForegroundColor Cyan
Write-Host "  docker-compose down" -ForegroundColor White
