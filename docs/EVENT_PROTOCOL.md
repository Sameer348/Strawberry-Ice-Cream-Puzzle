# Flutter ⇄ Unity event protocol (v1)

All messages are UTF-8 JSON strings sent through `flutter_embed_unity`.
Nothing leaves the device.

## Flutter → Unity

Delivered with `sendToUnity("FlutterBridge", "OnFlutterMessage", json)`.

| Field      | Type   | Notes                                          |
|------------|--------|------------------------------------------------|
| `v`        | int    | Protocol version, currently `1`                |
| `seq`      | int    | Strictly increasing per app run; Unity ignores a `seq` at or below the last one it handled |
| `event`    | string | One of the commands below                      |
| `gameMode` | string | `strawberry_lab`, `cone_studio`, `cup_studio`, `sundae_studio`, `popsicle_factory`, `gelato_truck` |
| `level`    | int    | 1-based                                        |
| `enabled`  | bool   | For audio toggles                              |
| `ownedItems` | string[] | Unlocked item ids (flavours, toppings, cones, cups, shop/truck decor) |
| `optionId` | string | Id of a step option the child tapped           |

| `event`           | Extra fields          |
|-------------------|-----------------------|
| `startGame`       | –                     |
| `startLevel`      | `gameMode`, `level`, `ownedItems` |
| `changeGameMode`  | `gameMode`            |
| `pauseGame`       | –                     |
| `resumeGame`      | –                     |
| `restartLevel`    | –                     |
| `setMusicEnabled` | `enabled`             |
| `setSoundEnabled` | `enabled`             |
| `chooseOption`    | `optionId`            |

Flutter queues commands until Unity reports `gameReady`, then sends them in order.

## Unity → Flutter

Sent with `SendToFlutter.Send(json)` (wrapped by `FlutterBridge.cs`).
Every event carries a unique `eventId` (GUID). Flutter ignores repeats.

| `event`           | Required fields                          |
|-------------------|------------------------------------------|
| `gameReady`       | `eventId`                                |
| `levelCompleted`  | `eventId`, `gameMode`, `level` (1–999), `stars` (0–3) |
| `recipeCompleted` | `eventId`, `gameMode`, `recipeId`        |
| `rewardUnlocked`  | `eventId`, `rewardId`                    |
| `gamePaused`      | `eventId`                                |
| `gameError`       | `eventId`, `message` (optional)          |
| `stepChanged`     | `eventId`, `stepIndex`, `totalSteps` (1–99), `prompt`, `options` (list of `{id, label, emoji}`) |

`stepChanged` drives the Flutter HUD: the progress bar, the instruction text
and the big option buttons. It is sent when a step starts and again when its
options change (for example after a topping is placed, a **Done!** option
appears). Tapping an option sends `chooseOption` back to Unity.

`levelCompleted` is preceded by `recipeCompleted` with `recipeId` =
`<gameMode>_<level>`. Unity does not decide rewards: Flutter applies the
progression rules and saves progress locally.

Example:

```json
{"event":"levelCompleted","eventId":"4f1c…","gameMode":"strawberry_lab","level":1,"stars":3}
```

## Failure handling

* Malformed or unknown messages are logged and dropped on both sides.
* If `gameReady` does not arrive within 25 s, or a `gameError` arrives, or the
  native send throws, Flutter shows a friendly error screen with **Try again**
  and **Back**. The app itself does not crash.
* App backgrounding pauses Unity (`pauseUnity()` and `pauseGame`).
