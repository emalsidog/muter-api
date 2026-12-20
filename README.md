MuterApi is a lightweight C# console application that acts as the native Windows audio bridge for [Muter](https://github.com/emalsidog/muter). The Electron main process spawns it as a child process and communicates with it over stdin/stdout using a line-delimited JSON protocol.

### Protocol

Every message in both directions is a single JSON object followed by a newline.

**Command** (Electron → MuterApi):
```json
{ "RequestId": "<uuid>", "Action": "<action>" }
```

**Response** (MuterApi → Electron):
```json
{ "RequestId": "<uuid>", "Action": "<action>", "Status": "SUCCESS|FAILURE", "Data": ... }
```

`RequestId` is a UUID generated per request and echoed back in the response so the caller can match async replies. Commands run concurrently, so responses can arrive out of order.

If a command fails, `Data` contains an `error` message. Check for `Data.error` as well as `Status`: unhandled errors are currently returned with `Status: "SUCCESS"`. Invalid JSON and unknown actions get no response.

### Commands

| Action | Description |
|---|---|
| `GET_PROCESSES_LIST` | Returns processes that have an audio session on the default output device, one entry per session, in `Data.processes`. |
| `GET_ACTIVE_PROCESS` | Returns the process name of the currently focused window in `Data.processName`, via `GetForegroundWindow`. |
| `MUTE_PROCESS <name>` | Toggles mute on every audio session on the default output device that belongs to a process with the given name. Use the name without `.exe`. Names containing spaces are not supported. |
| `EXIT` | Shuts down the process cleanly. No response is sent. |

### Process fields

Each entry in `Data.processes` contains:

| Field | Type | Description |
|---|---|---|
| `Id` | number | Process ID that owns the audio session. |
| `ProcessName` | string | Process name without `.exe`. |
| `MainWindowTitle` | string | Main window title. Empty if the process has no window. |
| `Product` | string \| null | Product name from the file version info, or `null` if unavailable. |
| `Muted` | boolean | Whether the process is muted. |
| `Icon` | string \| null | Window icon as a base64 PNG, taken from a process with the same name that has a window. |
| `Volume` | number | Audio session volume, from `0.0` to `1.0`. |

### Build

Requires Windows and the .NET 8 SDK or later.

```bash
dotnet publish MuterApi/MuterApi.csproj -c Release -r win-x64
```

This creates a self-contained executable at `MuterApi/bin/Release/net8.0-windows/win-x64/publish/MuterApi.exe`. Copy it to `bin/MuterApi.exe` in the Muter repository.
