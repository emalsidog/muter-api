MuterApi is a lightweight C# console application that acts as the native Windows audio bridge. The Electron main process spawns it as a child process and communicates with it over stdin/stdout using a line-delimited JSON protocol.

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

`RequestId` is a UUID generated per request and echoed back in the response so the caller can match async replies.

### Commands

| Action | Description |
|---|---|
| `GET_PROCESSES_LIST` | Returns all running processes that have a visible window, grouped by process name, with icon (base64 PNG) and file version info. |
| `GET_ACTIVE_PROCESS` | Returns the process name of the currently focused window via `GetForegroundWindow`. |
| `MUTE_PROCESS <name>` | Toggles mute on all Windows audio sessions belonging to the named process. Matches by session identifier path first, falls back to PID lookup. |
| `MUTE_PID <pid>` | Toggles mute on the audio session for a specific process ID. |
| `EXIT` | Shuts down the process cleanly. |
