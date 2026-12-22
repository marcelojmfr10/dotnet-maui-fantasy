# AGENTS.md

Guía para agentes de código. La documentación para personas está en `README.md`.

## Comandos

```bash
dotnet build FantasyMobile.sln
dotnet test tests/Fantasy.Mobile.Tests
dotnet build src/Fantasy.Mobile -t:Run    # requiere un emulador abierto
```

## Reglas

- La lógica y los ViewModels van en `Fantasy.Mobile.Core`, sin referencias a MAUI, y con pruebas. La app solo contiene XAML, navegación y código de plataforma.
- No referenciar `Fantasy.Shared` del repositorio del backend: arrastra Identity y EF Core. Se copian solo los modelos necesarios.
- `global.json` fija el SDK 9.0.3xx: los paquetes de Android de .NET 10 no están instalados.
- Nunca subir secretos ni llaves de firma (`*.keystore`, `*.jks`).
- El HTTP sin cifrar solo se permite en Debug.
- Textos: clave en `Strings.resx` (inglés) y `Strings.es.resx`; `{l:Translate Clave}` en XAML y `Localizer.Get` en código.
- Peticiones: siempre con `IApiClient`. Los fallos vuelven en `ApiResult.Error` con el texto ya traducido; no capturar excepciones de red en los ViewModels.
- El token solo lo lee y escribe `Session`. Los claims sirven para la interfaz; los permisos los decide el API.
- El API guarda las fechas en UTC y las envía sin zona horaria.
