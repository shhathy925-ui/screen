# SMARTCLASS Local Offline Protocol Specification (v1)

## 1. Transport Overview
All communication runs strictly over the classroom local network (LAN Wi-Fi or Direct Hotspot). Zero internet endpoints, STUN/TURN servers, or cloud services are used.

| Channel | Default Port | Transport | Purpose |
| :--- | :---: | :--- | :--- |
| Discovery | `8767` | UDP Broadcast (`255.255.255.255`) | Offline smartboard discovery when mDNS is blocked |
| Signaling | `8765` | WebSocket (`ws://<host>:8765/signal`) | Auth handshake, WebRTC SDP/ICE exchange, heartbeat, fallback control |
| File Transfer | `8766` | HTTP (`http://<host>:8766/assets`) | Streamed PDF and image upload with `X-SmartClass-Session` & `X-SmartClass-Pin` headers |
| Media & Sync | Ephemeral LAN UDP | WebRTC (`iceServers = []`) | H.264 screen stream (Phase 5) + `DataChannel` for normalized ink/remote sync (Phase 6) |

## 2. QR Code Pairing Payload (JSON)
Generated offline by Windows Smartboard and scanned offline by Android Tablet:

```json
{
  "v": 1,
  "host": "192.168.137.1",
  "wsPort": 8765,
  "httpPort": 8766,
  "discoveryPort": 8767,
  "sessionId": "550e8400-e29b-41d4-a716-446655440000",
  "pin": "482915",
  "boardName": "Classroom-Board-01"
}
```

## 3. Envelope Schema
Every WebSocket and DataChannel message uses this canonical UTF-8 JSON envelope:

```json
{
  "v": 1,
  "type": "AUTH_REQUEST",
  "sessionId": "550e8400-e29b-41d4-a716-446655440000",
  "seq": 1,
  "timestampUtcMs": 1734521840120,
  "payload": {}
}
```

## 4. Coordinate Normalization Contract
To guarantee pixel-accurate synchronization between Samsung tablets (e.g., 16:10) and Windows smartboards (e.g., 16:9 4K):
- All ink stroke points `(x, y)`, shape bounds `(startX, startY, endX, endY)`, and image placements are normalized to `[0.0, 1.0]` relative to the active page/document viewport.
- Stroke thickness is normalized relative to the page width (`normalizedThickness = px / 1000.0`).
- Pressure values from Samsung S Pen or Windows Ink styluses are normalized to `[0.0, 1.0]`.

## 5. Message Types
- **Session & Health:** `AUTH_REQUEST`, `AUTH_SUCCESS`, `AUTH_ERROR`, `PING`, `PONG`, `SESSION_END`
- **WebRTC Signaling (Phase 4/5):** `SDP_OFFER`, `SDP_ANSWER`, `ICE_CANDIDATE`
- **Screen Sharing Control (Phase 5):** `STREAM_STARTED`, `STREAM_PAUSED`, `STREAM_RESUMED`, `STREAM_STOPPED`, `STREAM_QUALITY_CHANGED`
- **Whiteboard Sync (Phase 6):** `STROKE_ADD`, `STROKE_REMOVE`, `SHAPE_ADD`, `SHAPE_REMOVE`, `IMAGE_ADD`, `CANVAS_UNDO`, `CANVAS_REDO`, `CANVAS_CLEAR`
- **Remote & Classroom Control (Phase 6/7):** `PAGE_NAVIGATE`, `REMOTE_TOOL_SELECT`, `PRESENTATION_COMMAND`, `DOCUMENT_UPLOADED`
