import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:strawberry_ice_cream/features/unity_view/unity_game_screen.dart';
import 'package:strawberry_ice_cream/game/game_controller.dart';
import 'package:strawberry_ice_cream/game/game_events.dart';

import 'test_app.dart';

void main() {
  late void Function(String) fromUnity;
  var n = 0;
  String id() => 'e${n++}';

  Future<TestHarness> pumpGame(WidgetTester tester) async {
    await tester.binding.setSurfaceSize(const Size(430, 932));
    final h = await TestHarness.create();
    await tester.pumpWidget(
      h.app(
        home: UnityGameScreen(
          mode: GameMode.strawberryLab,
          level: 1,
          embedBuilder: (onMessage) {
            fromUnity = onMessage;
            return const ColoredBox(color: Colors.pink);
          },
        ),
      ),
    );
    await tester.pump();
    return h;
  }

  testWidgets('shows loading, then HUD after gameReady; sends queued level', (
    tester,
  ) async {
    final h = await pumpGame(tester);
    expect(find.text('Opening the kitchen…'), findsOneWidget);
    expect(h.transport.sent, isEmpty);

    fromUnity('{"event":"gameReady","eventId":"${id()}"}');
    await tester.pump();
    expect(h.game.status, UnityStatus.ready);
    expect(find.byKey(const Key('pauseButton')), findsOneWidget);
    final events = h.transport.sent
        .map((s) => (jsonDecode(s) as Map)['event'])
        .toList();
    expect(events, contains('startLevel'));
    final start = h.transport.sent
        .map((s) => jsonDecode(s) as Map)
        .firstWhere((m) => m['event'] == 'startLevel');
    expect(start['ownedItems'], contains('flavor_vanilla'));
    expect(start['ownedItems'], isNot(contains('flavor_strawberry')));
  });

  testWidgets('step prompt and options; tapping sends chooseOption', (
    tester,
  ) async {
    final h = await pumpGame(tester);
    fromUnity('{"event":"gameReady","eventId":"${id()}"}');
    await tester.pump();
    fromUnity(
      jsonEncode({
        'event': 'stepChanged',
        'eventId': id(),
        'stepIndex': 0,
        'totalSteps': 16,
        'prompt': 'Pick fresh strawberries!',
        'options': [
          {'id': 'basket_small', 'label': 'Small basket', 'emoji': '🧺'},
          {'id': 'basket_big', 'label': 'Big basket', 'emoji': '🍓'},
        ],
      }),
    );
    await tester.pump(const Duration(milliseconds: 400));
    expect(find.text('Pick fresh strawberries!'), findsOneWidget);
    await tester.tap(find.byKey(const Key('option_basket_big')));
    await tester.pump();
    final last = jsonDecode(h.transport.sent.last) as Map;
    expect(last['event'], 'chooseOption');
    expect(last['optionId'], 'basket_big');
  });

  testWidgets('pause card: resume and restart', (tester) async {
    final h = await pumpGame(tester);
    fromUnity('{"event":"gameReady","eventId":"${id()}"}');
    await tester.pump();
    await tester.tap(find.byKey(const Key('pauseButton')));
    await tester.pump();
    expect(find.text('Paused'), findsOneWidget);
    await tester.tap(find.byKey(const Key('resumeButton')));
    await tester.pump(const Duration(milliseconds: 500));
    expect(h.game.status, UnityStatus.ready);

    await tester.tap(find.byKey(const Key('pauseButton')));
    await tester.pump();
    await tester.tap(find.byKey(const Key('restartButton')));
    await tester.pump(const Duration(milliseconds: 500));
    final events = h.transport.sent
        .map((s) => (jsonDecode(s) as Map)['event'])
        .toList();
    expect(events.last, 'restartLevel');
  });

  testWidgets('levelCompleted saves progress and opens completion screen', (
    tester,
  ) async {
    final h = await pumpGame(tester);
    fromUnity('{"event":"gameReady","eventId":"${id()}"}');
    await tester.pump();
    fromUnity(
      jsonEncode({
        'event': 'levelCompleted',
        'eventId': id(),
        'gameMode': 'strawberry_lab',
        'level': 1,
        'stars': 3,
      }),
    );
    await tester.pump();
    await tester.pump(const Duration(seconds: 3));
    expect(h.progress.progress.starsFor('strawberry_lab', 1), 3);
    expect(find.byKey(const Key('cheer')), findsOneWidget);
    expect(find.text('Perfect!'), findsOneWidget);
    expect(find.byKey(const Key('rewardList')), findsOneWidget);
    expect(find.byKey(const Key('nextLevelButton')), findsOneWidget);
  });

  testWidgets('stale levelCompleted for another level is ignored', (
    tester,
  ) async {
    final h = await pumpGame(tester);
    fromUnity('{"event":"gameReady","eventId":"${id()}"}');
    await tester.pump();
    fromUnity(
      jsonEncode({
        'event': 'levelCompleted',
        'eventId': id(),
        'gameMode': 'cone_studio',
        'level': 2,
        'stars': 3,
      }),
    );
    await tester.pump(const Duration(seconds: 1));
    expect(h.progress.progress.totalStars, 0);
  });

  testWidgets('unity timeout shows friendly error with retry', (tester) async {
    final h = await pumpGame(tester);
    await tester.pump(const Duration(seconds: 26));
    expect(h.game.status, UnityStatus.failed);
    expect(find.text('Oops! The kitchen is not ready.'), findsOneWidget);
    await tester.tap(find.byKey(const Key('retryButton')));
    await tester.pump();
    expect(h.game.status, UnityStatus.loading);
    // Let the second ready-timer finish so no timers are left pending.
    await tester.pump(const Duration(seconds: 26));
    expect(h.game.status, UnityStatus.failed);
  });
}
