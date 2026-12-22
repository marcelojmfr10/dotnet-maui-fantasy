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

## Perfil

Foto, nombre, país y teléfono se editan en **Perfil**; el correo no se puede cambiar. Desde ahí también se cambia la contraseña. Cambiar de país necesita un backend que incluya el arreglo de `fix/profile-country`.

## Grupos

- **Mis grupos:** lista con búsqueda y carga por páginas de 20.
- **Crear y editar:** solo edita quien administra el grupo. La imagen se reduce a 800 px y se envía en JPG.
- **Unirse:** con el código de 6 caracteres o pegando el enlace de invitación. La persona queda inactiva hasta que se la active en **Miembros**.
- **Compartir:** envía el código y el enlace de la web. En Debug el enlace apunta a `https://localhost:7036/`.

Para ver en el emulador las imágenes guardadas en Azurite: `adb reverse tcp:10000 tcp:10000`.

## Pronósticos

- **Predicciones:** tus marcadores en el grupo. Se editan hasta 10 minutos antes del partido y solo si estás activo en el grupo. La pantalla se bloquea sola al llegar la hora.
- **Ver predicciones:** con el partido bloqueado se ven los marcadores de todo el grupo.
- **Posiciones:** suma de puntos; los empatados comparten puesto. Al pulsar una persona se ve su resumen.

## Cerrar partidos

Los administradores ven la pestaña **Partidos**: torneo activo, partido y resultado. Al confirmar, el API cierra el partido y asigna los puntos. La app no permite corregir un resultado ya cargado. El resto de la administración sigue en la web.

## Tiempo real

La app se conecta por SignalR a `/hubs/fantasy` mientras está abierta y con sesión. Se actualizan solos los grupos, los miembros, las predicciones, las posiciones y el formulario de pronóstico. En segundo plano se desconecta; al volver, o tras perder la red, se conecta de nuevo y recarga lo que se ve.

El aviso al ser añadido a un grupo necesita un backend que incluya el arreglo de `fix/hub-user-identity`.

## Pruebas

```bash
dotnet test tests/Fantasy.Mobile.Tests
```
