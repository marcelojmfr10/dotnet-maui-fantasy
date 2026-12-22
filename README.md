# Fantasy Mobile

App Android de Fantasy (pronósticos de fútbol por grupos). Consume la API .NET de [Fantasy](https://github.com/marcelojmfr10/Fantasy).

- .NET MAUI 9, XAML + MVVM, solo Android (API 24 o superior).
- Funciones de usuario y, para un `Admin`, cierre de partidos. El resto de la administración está en la web.

## Estructura

| Proyecto | Qué es |
|---|---|
| `src/Fantasy.Mobile.Core` | Lógica sin dependencias de MAUI: API, modelos, ViewModels |
| `src/Fantasy.Mobile` | App: páginas XAML, recursos y código de Android |
| `tests/Fantasy.Mobile.Tests` | Pruebas MSTest de Core |

## Ejecutar en local

**Requisitos:** SDK .NET 9.0.3xx con el workload de MAUI para Android, Android SDK 35 y un emulador.

1. En el repositorio `Fantasy`, arrancar el backend con el perfil **`http`**:

```bash
dotnet run --project Fantasy/Fantasy.Backend --launch-profile http
```

Con el perfil `https` el backend redirige a `https://localhost:7135`, que no existe dentro del emulador.

2. Abrir el emulador y lanzar la app:

```bash
dotnet build src/Fantasy.Mobile -t:Run
```

| Configuración | API |
|---|---|
| Debug | `http://10.0.2.2:5202/` (el `localhost` del PC visto desde el emulador) |
| Release | Azure, por HTTPS |

Las URL están en `src/Fantasy.Mobile.Core/Api/ApiSettings.cs`. El HTTP sin cifrar solo se permite en Debug.

## Cuenta

Desde la app se puede registrar, iniciar y cerrar sesión, reenviar la confirmación y pedir la recuperación de contraseña. Los enlaces de los correos se abren en la web.

## Pruebas

```bash
dotnet test tests/Fantasy.Mobile.Tests
```
