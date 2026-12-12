import 'dart:convert';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:strawberry_ice_cream/game/game_controller.dart';
import 'package:strawberry_ice_cream/game/game_events.dart';
import 'package:strawberry_ice_cream/game/unity_bridge/unity_transport.dart';

class FakeTransport implements UnityTransport {
  final sent = <Map<String, Object?>>[];
  int pauses = 0;
  int resumes = 0;
  bool throwOnSend = false;

  @override
  void send(String gameObject, String method, String data) {
    if (throwOnSend) throw StateError('native boom');
    expect(gameObject, 'FlutterBridge');
    expect(method, 'OnFlutterMessage');
    sent.add(jsonDecode(data) as Map<String, Object?>);
  }

  @override
  void pause() => pauses++;
  @override
  void resume() => resumes++;
}

const ready = '{"event":"gameReady","eventId":"ready-1"}';

void main() {
  late FakeTransport t;
  late GameController c;

  setUp(() {
    t = FakeTransport();
    c = GameController(transport: t);
  });

  test('queues commands until gameReady, then flushes in order', () {
    c.attach();
    c.startLevel(GameMode.strawberryLab, 1);
    c.setMusicEnabled(false);
    expect(t.sent, isEmpty);
    c.handleRawMessage(ready);
    expect(c.status, UnityStatus.ready);
    expect(t.sent.map((m) => m['event']), ['startLevel', 'setMusicEnabled']);
    expect(t.sent.map((m) => m['seq']), [1, 2]);
  });

  test('drops duplicate and malformed events', () async {
    c.attach();
    final got = <UnityEvent>[];
    c.events.listen(got.add);
    const done =
        '{"event":"levelCompleted","eventId":"L1","gameMode":"strawberry_lab","level":1,"stars":2}';
    c.handleRawMessage(ready);
    c.handleRawMessage(done);
    c.handleRawMessage(done);
    c.handleRawMessage('garbage');
    await Future<void>.delayed(Duration.zero);
    expect(got.map((e) => e.type), [
      UnityEventType.gameReady,
      UnityEventType.levelCompleted,
    ]);
  });

  test('times out to failed state instead of hanging', () {
    fakeAsync((async) {
      final ctl = GameController(
        transport: t,
        readyTimeout: const Duration(seconds: 5),
      );
      ctl.attach();
      async.elapse(const Duration(seconds: 6));
      expect(ctl.status, UnityStatus.failed);
      expect(ctl.lastError, isNotNull);
      ctl.retry();
      expect(ctl.status, UnityStatus.loading);
    });
  });

  test('gameError moves to failed', () {
    c.attach();
    c.handleRawMessage(
      '{"event":"gameError","eventId":"e1","message":"scene missing"}',
    );
    expect(c.status, UnityStatus.failed);
    expect(c.lastError, 'scene missing');
  });

  test('pause/resume call native and notify Unity', () {
    c.attach();
    c.handleRawMessage(ready);
    c.pause();
    expect(c.status, UnityStatus.paused);
    expect(t.pauses, 1);
    c.resume();
    expect(c.status, UnityStatus.ready);
    expect(t.resumes, 1);
    expect(t.sent.map((m) => m['event']), ['pauseGame', 'resumeGame']);
  });

  test('native send failure does not throw out of controller', () {
    c.attach();
    c.handleRawMessage(ready);
    t.throwOnSend = true;
    expect(() => c.startLevel(GameMode.coneStudio, 1), returnsNormally);
    expect(c.status, UnityStatus.failed);
  });
}
