# Codex Barra

Indicador portable para Windows que muestra el **porcentaje restante de Codex de 5 horas y semanal** junto al reloj.

```text
┌──────────────────────────┐
│ 5 h  72%  │  Sem.  45%  │  ← Ejemplo, no datos de una cuenta
└──────────────────────────┘
```

**[Descargar para Windows x64](https://github.com/yelsoft-media/codex-barra/releases/latest)** · [Reportar un problema](https://github.com/yelsoft-media/codex-barra/issues)

## Instalación

1. Usa Windows 11 de 64 bits y una cuenta con acceso a Codex. Esta versión se ha probado en Windows 11 x64.
2. Instala **Codex CLI oficial** si no lo tienes. Consulta las [instrucciones de OpenAI](https://github.com/openai/codex#installing-and-running-codex-cli). Si ya tienes Node.js/npm, puedes usar:

   ```powershell
   npm install -g @openai/codex
   codex login
   ```

3. Inicia sesión en el navegador con **tu propia cuenta de ChatGPT**. Puedes comprobarla con `codex login status`. El indicador necesita una sesión de ChatGPT; una clave API no proporciona los límites de tu suscripción.
4. Descarga el ZIP desde **Releases**, extráelo a una carpeta permanente y abre `CodexBarra.exe`. No necesitas instalar .NET ni ejecutar como administrador.

La aplicación no incluye cuentas, tokens ni datos del autor. Lee la sesión de Codex CLI del usuario de Windows que la ejecuta, respetando `CODEX_HOME` si está configurado. Si el CLI y la aplicación de escritorio están en cuentas distintas, el indicador muestra **la cuenta del CLI**.

## Uso

- **Clic izquierdo o derecho** en los porcentajes: detalles y fechas de reinicio, en la zona horaria de Windows.
- **Actualizar ahora**: consulta inmediata; normalmente se actualiza cada minuto.
- **Iniciar sesión en Codex CLI…**: abre el inicio de sesión oficial. La aplicación no pide ni recibe tu contraseña.
- **Posición en la barra**: mueve el indicador para evitar solapamientos con tus aplicaciones.
- **Iniciar con Windows**: opcional y desactivado al principio. No muevas el ejecutable después de activarlo.
- **Salir**: cierra el indicador. Para volver, abre el ejecutable.

También aparece un icono de información en la bandeja, posiblemente dentro de los iconos ocultos, desde el que se accede al menú.

`--` significa que Codex no informó ese límite. No todos los planes o cuentas tienen ambas ventanas. Si una consulta falla, se conservan los últimos valores en amarillo, con un punto y un aviso de datos sin actualizar; no son una nueva lectura.

## Configuración de Codex CLI

Detecta la instalación nativa oficial, npm y ejecutables en `PATH`, incluidos prefijos npm personalizados. Si tu instalación está en otra carpeta, configura una ruta completa al ejecutable nativo:

```powershell
[Environment]::SetEnvironmentVariable('CODEX_CLI_PATH', 'D:\Herramientas\codex.exe', 'User')
```

Vuelve a abrir la aplicación desde una terminal nueva o una sesión que tenga esa variable. Debe ser un `.exe`, no el lanzador `.ps1` o `.cmd` de npm. Si no quieres configurar variables, instala el CLI mediante uno de los métodos oficiales detectados automáticamente.

Para cambiar de cuenta, administra la sesión con los comandos oficiales del CLI (`codex logout`, seguido de `codex login`) y pulsa **Actualizar ahora**. Cerrar sesión también afecta a otras herramientas que compartan esa sesión de Codex.

## Privacidad y funcionamiento

Usa el protocolo documentado de [Codex App Server](https://learn.chatgpt.com/docs/app-server): `initialize`, `initialized` y `account/rateLimits/read`. No inicia chats ni ejecuta tareas de IA. No consume créditos de reinicio ni compra saldo. Codex CLI administra su autenticación y las conexiones con OpenAI; esta aplicación no copia ni lee directamente su archivo de credenciales.

No hay telemetría propia, servicios de terceros ni almacenamiento del historial de porcentajes. Solo se guarda la posición en `%LOCALAPPDATA%\CodexBarra\preferences.json`. El inicio automático, si lo activas, añade una entrada en `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

El menú de ayuda abre este repositorio en el navegador. El modo de diagnóstico es explícito y escribe únicamente estado, porcentajes y reinicios en el archivo que indiques:

```powershell
.\CodexBarra.exe --check "$env:TEMP\codex-barra-diagnostico.json"
```

El diagnóstico puede contener información de tu uso: revísalo antes de compartirlo.

## Compatibilidad y límites conocidos

- Es una **ventana superpuesta** a la barra principal horizontal, no una extensión interna de Explorer. No reserva espacio frente a los botones de otras aplicaciones.
- Oculta el indicador al detectar pantalla completa o la barra oculta. Se recalcula la posición periódicamente. Esas situaciones, múltiples monitores, escalas DPI distintas y personalizaciones de la barra requieren más pruebas en otros equipos.
- Actualiza cada 60 segundos; no es un contador en tiempo real. Los porcentajes pertenecen a las ventanas de 300 y 10 080 minutos que devuelva Codex, no a un conteo de mensajes ni a saldo de la API.
- Esta versión se probó con Codex CLI 0.146.0. Cambios futuros del protocolo pueden requerir actualizarla.
- El ejecutable no tiene firma de código. El ZIP incluye un SHA-256 para comprobar la integridad de la descarga.

## Compilar y probar

Necesitas Windows y [.NET SDK 10](https://dotnet.microsoft.com/download). No necesitas ninguna cuenta para ejecutar las pruebas.

```powershell
git clone https://github.com/yelsoft-media/codex-barra.git
cd codex-barra
dotnet run --project tests/CodexBarra.Tests
powershell -File scripts/Build.ps1
```

La compilación genera `artifacts/CodexBarra-<version>-win-x64.zip` y su checksum. El código está en `src/CodexBarra`; las pruebas verifican ventanas de uso, datos ausentes, valores inválidos y detección del CLI con rutas de usuarios diferentes. CI ejecuta las mismas pruebas y compila el ejecutable en Windows, sin autenticarse en Codex.

## Desinstalar

Desactiva **Iniciar con Windows**, elige **Salir** y borra la carpeta extraída. Si lo deseas, elimina `%LOCALAPPDATA%\CodexBarra`. No desinstala Codex ni cambia su cuenta.

## Licencia

MIT. Proyecto independiente de yelsoft-media; no es una aplicación oficial de OpenAI.

---

**English:** A portable Windows 11 x64 taskbar overlay showing your remaining Codex 5-hour and weekly allowances. Install the official Codex CLI, run `codex login` with your own ChatGPT account, then download the latest release and run `CodexBarra.exe`. It uses the local CLI session, does not ship credentials, and does not require an API key. The UI is currently in Spanish.
