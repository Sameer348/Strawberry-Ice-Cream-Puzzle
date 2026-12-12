import 'package:flutter/material.dart';

import '../core/constants/app_config.dart';
import '../core/storage/progress_controller.dart';
import '../game/game_controller.dart';
import 'app_scope.dart';
import 'routes.dart';
import 'theme.dart';

class StrawberryApp extends StatelessWidget {
  const StrawberryApp({super.key, required this.progress, required this.game});

  final ProgressController progress;
  final GameController game;

  @override
  Widget build(BuildContext context) {
    return AppScope(
      progress: progress,
      game: game,
      child: MaterialApp(
        title: AppConfig.appTitle,
        debugShowCheckedModeBanner: false,
        theme: buildAppTheme(),
        initialRoute: Routes.splash,
        onGenerateRoute: onGenerateRoute,
      ),
    );
  }
}
