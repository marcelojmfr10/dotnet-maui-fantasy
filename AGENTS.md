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
- Login y app son dos Shell distintos (`AuthShell`, `AppShell`). `App` cambia de uno a otro al escuchar `Session.Changed`; los ViewModels no navegan al entrar o salir.
- Los ViewModels heredan de `ViewModelBase` y envuelven sus acciones en `RunAsync`. Las validaciones están en `InputRules`; las de contraseña copian las de Identity en el backend.
- Página nueva: ruta en `Routes`, ViewModel en `AddFantasyCore`, página y `Routing.RegisterRoute` en `MauiProgram`.
- Las páginas heredan de `AppPage`: pasa los parámetros a `ViewModelBase.Receive` y avisa con `OnAppearingAsync`. No repetirlo en el code-behind.
- Listas: heredar de `PagedListViewModel` (páginas, búsqueda, texto de lista vacía).
- Imágenes: `{StaticResource Image}` acepta URL o bytes y pone la imagen por defecto. Las fotos se eligen con `IPhotoPicker`, que corrige el giro y reduce el tamaño.
- Bloqueo de partidos: siempre con `LockTimer` (10 minutos, igual que el API). Detenerlo en `OnDisappearing`.
- La hora se lee de `TimeProvider`, no de `DateTime.Now`; en las pruebas se usa `FakeTimeProvider`.
- Marcadores: control `Controls/MatchScoreView` y textos con `Score`.
- Tiempo real: el ViewModel redefine `Listen()` con `IRealtimeService.Listen`; `ViewModelBase` lo activa al mostrarse la página y lo libera al ocultarse. Los avisos solo traen Ids: volver a pedir los datos.
- Tratar siempre `RealtimeKind.Reconnected` como «pudo cambiar todo».
- Para actualizar una lista ya visible, `ReloadAsync` (conserva la posición); `RefreshAsync` vuelve al principio.
- Cerrar un partido (`CloseMatchViewModel`): `PUT api/matches/full` reemplaza el partido entero. Volver a leerlo justo antes y devolver `Date` tal como llegó (UTC sin zona), nunca `LocalDate`.
- La pestaña `Partidos` se quita en `AppShell` si el usuario no es `Admin`. Es solo interfaz: el permiso lo aplica el API.
- Casillas de goles: `Controls/ScoreEditorView` y `Score.Read`, compartidos con el pronóstico.
- El nombre y la foto del usuario salen del token. Tras `PUT api/accounts` hay que guardar el token nuevo con `Session.SignInAsync`.
- Fotos e imágenes al guardar: base64 si es nueva, `null` si no cambió. Nunca devolver la URL.
