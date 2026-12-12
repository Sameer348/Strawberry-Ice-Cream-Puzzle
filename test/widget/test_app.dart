import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:strawberry_ice_cream/app/app_scope.dart';
import 'package:strawberry_ice_cream/app/routes.dart';
import 'package:strawberry_ice_cream/app/theme.dart';
import 'package:strawberry_ice_cream/core/audio/audio_service.dart';
import 'package:strawberry_ice_cream/core/storage/progress_controller.dart';
import 'package:strawberry_ice_cream/core/storage/progress_store.dart';
import 'package:strawberry_ice_cream/features/home/home_screen.dart';
import 'package:strawberry_ice_cream/game/game_controller.dart';
import 'package:strawberry_ice_cream/game/unity_bridge/unity_transport.dart';

class RecordingTransport implements UnityTransport {
  final sent = <String>[];
  @override
  void send(String gameObject, String method, String data) => sent.add(data);
  @override
  void pause() {}
  @override
  void resume() {}
}

class TestHarness {
  TestHarness(this.progress, this.game, this.transport);
  final ProgressController progress;
  final GameController game;
  final RecordingTransport transport;

  static Future<TestHarness> create([
    Map<String, Object> prefs = const {},
  ]) async {
    AudioService.enabled = false;
    SharedPreferences.setMockInitialValues(prefs);
    final store = await ProgressStore.open();
    final t = RecordingTransport();
    return TestHarness(
      ProgressController(store),
      GameController(transport: t),
      t,
    );
  }

  Widget app({Widget home = const HomeScreen()}) => AppScope(
    progress: progress,
    game: game,
    child: MaterialApp(
      theme: buildAppTheme(),
      home: home,
      onGenerateRoute: onGenerateRoute,
    ),
  );
}
