import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:strawberry_ice_cream/game/game_events.dart';

import 'test_app.dart';

Future<void> settle(WidgetTester tester) async {
  for (var i = 0; i < 6; i++) {
    await tester.pump(const Duration(milliseconds: 200));
  }
}

void main() {
  setUp(() {});

  Future<TestHarness> pumpHome(WidgetTester tester) async {
    await tester.binding.setSurfaceSize(const Size(430, 932));
    final h = await TestHarness.create();
    await tester.pumpWidget(h.app());
    await tester.pump(const Duration(milliseconds: 500));
    return h;
  }

  testWidgets('home shows logo, stars and all main buttons', (tester) async {
    await pumpHome(tester);
    for (final k in [
      'playButton',
      'modesButton',
      'recipesButton',
      'rewardsButton',
      'settingsButton',
      'soundToggle',
    ]) {
      expect(find.byKey(Key(k)), findsOneWidget, reason: k);
    }
    expect(find.text('Next: Classic Strawberry'), findsOneWidget);
  });

  testWidgets('sound toggle turns music and sound off and persists', (
    tester,
  ) async {
    final h = await pumpHome(tester);
    await tester.tap(find.byKey(const Key('soundToggle')));
    await tester.pump();
    expect(h.progress.progress.musicEnabled, isFalse);
    expect(h.progress.progress.soundEnabled, isFalse);
  });

  testWidgets('game modes: only Strawberry Lab is open at start', (
    tester,
  ) async {
    await pumpHome(tester);
    await tester.tap(find.byKey(const Key('modesButton')));
    await settle(tester);
    expect(find.text('Game Modes'), findsOneWidget);
    expect(find.byIcon(Icons.lock_rounded), findsNWidgets(5));

    await tester.tap(find.byKey(const Key('mode_cone_studio')));
    await tester.pump();
    expect(
      find.textContaining('Finish level 1 of Strawberry Lab'),
      findsOneWidget,
    );
  });

  testWidgets('level select lists five levels, level 1 playable', (
    tester,
  ) async {
    await pumpHome(tester);
    await tester.tap(find.byKey(const Key('modesButton')));
    await settle(tester);
    await tester.tap(find.byKey(const Key('mode_strawberry_lab')));
    await settle(tester);
    for (var i = 1; i <= 5; i++) {
      expect(find.byKey(Key('level_strawberry_lab_$i')), findsOneWidget);
    }
    expect(find.text('Ready to play!'), findsOneWidget);
    expect(find.text('Locked'), findsNWidgets(4));
  });

  testWidgets('recipes and rewards pages open and show counts', (tester) async {
    final h = await pumpHome(tester);
    await h.progress.completeLevel(GameMode.strawberryLab, 1, 3);
    await tester.tap(find.byKey(const Key('recipesButton')));
    await settle(tester);
    expect(find.text('1 of 30 recipes found'), findsOneWidget);
    expect(find.text('Classic Strawberry'), findsOneWidget);

    await tester.pageBack();
    await settle(tester);
    await tester.tap(find.byKey(const Key('rewardsButton')));
    await settle(tester);
    expect(find.text('Strawberry'), findsOneWidget);
    await tester.tap(find.text('🏅 Badges'));
    await settle(tester);
    expect(find.text('First Treat'), findsOneWidget);
  });

  testWidgets('settings toggles and grown-up reset', (tester) async {
    final h = await pumpHome(tester);
    await h.progress.completeLevel(GameMode.strawberryLab, 1, 2);
    await tester.tap(find.byKey(const Key('settingsButton')));
    await settle(tester);

    await tester.tap(find.byKey(const Key('soundSwitch')));
    await tester.pump();
    expect(h.progress.progress.soundEnabled, isFalse);

    expect(find.byKey(const Key('resetButton')), findsNothing);
    await tester.longPress(find.byKey(const Key('grownUpGate')));
    await tester.pump();
    await tester.tap(find.byKey(const Key('resetButton')));
    await settle(tester);
    await tester.tap(find.byKey(const Key('confirmYes')));
    await settle(tester);
    expect(h.progress.progress.totalStars, 0);
    expect(
      h.progress.progress.soundEnabled,
      isFalse,
      reason: 'reset keeps audio preferences',
    );
  });

  testWidgets('back on home asks before exiting', (tester) async {
    await pumpHome(tester);
    final dynamic widgetsAppState = tester.state(find.byType(WidgetsApp));
    await widgetsAppState.didPopRoute();
    await settle(tester);
    expect(find.text('Leave the shop?'), findsOneWidget);
    await tester.tap(find.byKey(const Key('confirmNo')));
    await settle(tester);
    expect(find.text('Leave the shop?'), findsNothing);
  });
}
