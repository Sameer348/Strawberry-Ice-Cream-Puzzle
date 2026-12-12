import 'dart:async';

import 'package:flutter/foundation.dart';

import '../core/constants/app_config.dart';
import 'game_events.dart';
import 'unity_bridge/unity_transport.dart';

enum UnityStatus { notStarted, loading, ready, paused, failed }

/// Owns the Flutter <-> Unity conversation.
///
/// * Queues commands until Unity reports `gameReady`.
/// * Validates every incoming message and drops malformed ones.
/// * Ignores duplicate events (same `eventId`).
/// * Times out if Unity never becomes ready, so the UI can show an error
///   instead of crashing or spinning forever.
class GameController extends ChangeNotifier {
  GameController({
    UnityTransport? transport,
    Duration readyTimeout = AppConfig.unityReadyTimeout,
  }) : _transport = transport ?? const EmbedUnityTransport(),
       _readyTimeout = readyTimeout; // ignore: prefer_initializing_formals

  final UnityTransport _transport;
  final Duration _readyTimeout;

  UnityStatus _status = UnityStatus.notStarted;
  UnityStatus get status => _status;

  String? _lastError;
  String? get lastError => _lastError;

  final _events = StreamController<UnityEvent>.broadcast();

  /// Validated, de-duplicated events from Unity.
  Stream<UnityEvent> get events => _events.stream;

  final List<FlutterMessage> _pending = [];
  int _seq = 0;
  Timer? _readyTimer;

  static const _maxRemembered = 256;
  final _seenIds = <String>{};

  /// Call when the EmbedUnity widget is first shown.
  void attach() {
    if (_status == UnityStatus.ready || _status == UnityStatus.paused) {
      return;
    }
    _setStatus(UnityStatus.loading);
    _readyTimer?.cancel();
    _readyTimer = Timer(_readyTimeout, () {
      if (_status == UnityStatus.loading) {
        _fail('The 3D kitchen took too long to open.');
      }
    });
  }

  /// Entry point for raw strings from `EmbedUnity.onMessageFromUnity`.
  void handleRawMessage(String raw) {
    final UnityEvent event;
    try {
      event = UnityEvent.parse(raw);
    } on UnityEventFormatException catch (e) {
      debugPrint('[GameController] dropped message: $e');
      return;
    }
    if (!_seenIds.add(event.eventId)) {
      debugPrint('[GameController] duplicate ${event.eventId} ignored');
      return;
    }
    if (_seenIds.length > _maxRemembered) {
      _seenIds.remove(_seenIds.first);
    }

    switch (event.type) {
      case UnityEventType.gameReady:
        _readyTimer?.cancel();
        _setStatus(UnityStatus.ready);
        _flush();
      case UnityEventType.gamePaused:
        _setStatus(UnityStatus.paused);
      case UnityEventType.gameError:
        _fail(event.errorMessage ?? 'Unknown Unity error');
      case UnityEventType.levelCompleted:
      case UnityEventType.recipeCompleted:
      case UnityEventType.rewardUnlocked:
      case UnityEventType.stepChanged:
        break;
    }
    _events.add(event);
  }

  /// Sends now if Unity is ready, otherwise queues until `gameReady`.
  void send(FlutterMessage message) {
    if (_status == UnityStatus.failed) return;
    if (_status == UnityStatus.ready || _status == UnityStatus.paused) {
      _write(message);
    } else {
      _pending.add(message);
    }
  }

  void startLevel(
    GameMode mode,
    int level, {
    List<String> ownedItems = const [],
  }) => send(FlutterMessage.startLevel(mode, level, ownedItems: ownedItems));

  void chooseOption(String optionId) =>
      send(FlutterMessage.chooseOption(optionId));

  void restartLevel() => send(FlutterMessage(FlutterCommand.restartLevel));

  void setMusicEnabled(bool on) => send(FlutterMessage.setMusic(on));

  void setSoundEnabled(bool on) => send(FlutterMessage.setSound(on));

  void pause() {
    if (_status != UnityStatus.ready) return;
    send(FlutterMessage(FlutterCommand.pauseGame));
    _transport.pause();
    _setStatus(UnityStatus.paused);
  }

  void resume() {
    if (_status != UnityStatus.paused) return;
    _transport.resume();
    send(FlutterMessage(FlutterCommand.resumeGame));
    _setStatus(UnityStatus.ready);
  }

  /// Lets the user try again after a failure (e.g. timeout).
  void retry() {
    _lastError = null;
    _status = UnityStatus.notStarted;
    attach();
  }

  void _flush() {
    final queued = List.of(_pending);
    _pending.clear();
    queued.forEach(_write);
  }

  void _write(FlutterMessage message) {
    try {
      _transport.send(
        AppConfig.unityBridgeObject,
        AppConfig.unityBridgeMethod,
        message.encode(protocolVersion: AppConfig.protocolVersion, seq: ++_seq),
      );
    } catch (e) {
      // A native failure must never take down the Flutter app.
      _fail('Could not talk to the 3D kitchen ($e).');
    }
  }

  void _fail(String message) {
    _readyTimer?.cancel();
    _lastError = message;
    _pending.clear();
    _setStatus(UnityStatus.failed);
  }

  void _setStatus(UnityStatus s) {
    if (_status == s) return;
    _status = s;
    notifyListeners();
  }

  @override
  void dispose() {
    _readyTimer?.cancel();
    _events.close();
    super.dispose();
  }
}
