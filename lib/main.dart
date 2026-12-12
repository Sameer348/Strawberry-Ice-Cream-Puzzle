import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_embed_unity/flutter_embed_unity.dart';

import 'app/app.dart';
import 'core/audio/audio_service.dart';
import 'core/storage/progress_controller.dart';
import 'core/storage/progress_store.dart';
import 'game/game_controller.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await SystemChrome.setPreferredOrientations([DeviceOrientation.portraitUp]);

  // Only the top-most EmbedUnity receives messages, preventing duplicates
  // when a second game screen is pushed.
  EmbedUnityPreferences.messageFromUnityListeningBehaviour =
      MessageFromUnityListeningBehaviour
          .onlyMostRecentlyCreatedWidgetReceivesMessages;

  final store = await ProgressStore.open();
  final progress = ProgressController(store);
  await AudioService.instance.init(
    music: progress.progress.musicEnabled,
    sound: progress.progress.soundEnabled,
  );
  runApp(StrawberryApp(progress: progress, game: GameController()));
}
