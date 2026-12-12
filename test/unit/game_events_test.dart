import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:strawberry_ice_cream/game/game_events.dart';

void main() {
  group('UnityEvent.parse', () {
    test('parses levelCompleted', () {
      final e = UnityEvent.parse(
        jsonEncode({
          'event': 'levelCompleted',
          'eventId': 'a1',
          'gameMode': 'strawberry_lab',
          'level': 1,
          'stars': 3,
        }),
      );
      expect(e.type, UnityEventType.levelCompleted);
      expect(e.gameMode, GameMode.strawberryLab);
      expect(e.level, 1);
      expect(e.stars, 3);
    });

    test('parses gameReady', () {
      final e = UnityEvent.parse('{"event":"gameReady","eventId":"r"}');
      expect(e.type, UnityEventType.gameReady);
    });

    for (final bad in [
      'not json',
      '[]',
      '{"event":"gameReady"}',
      '{"event":"nope","eventId":"x"}',
      '{"event":"levelCompleted","eventId":"x","gameMode":"strawberry_lab","level":1,"stars":5}',
      '{"event":"levelCompleted","eventId":"x","gameMode":"moon","level":1,"stars":1}',
      '{"event":"recipeCompleted","eventId":"x","gameMode":"cone_studio"}',
    ]) {
      test('rejects $bad', () {
        expect(
          () => UnityEvent.parse(bad),
          throwsA(isA<UnityEventFormatException>()),
        );
      });
    }
  });

  test('FlutterMessage encodes version, seq and payload', () {
    final raw = FlutterMessage.startLevel(
      GameMode.coneStudio,
      2,
    ).encode(protocolVersion: 1, seq: 7);
    expect(jsonDecode(raw), {
      'v': 1,
      'seq': 7,
      'event': 'startLevel',
      'gameMode': 'cone_studio',
      'level': 2,
      'ownedItems': <String>[],
    });
  });
}
