import 'package:flutter/widgets.dart';

import '../core/storage/progress_controller.dart';
import '../game/game_controller.dart';

/// Makes the app-wide controllers available to every screen without
/// pulling in a third-party state management package.
class AppScope extends InheritedWidget {
  const AppScope({
    super.key,
    required this.progress,
    required this.game,
    required super.child,
  });

  final ProgressController progress;
  final GameController game;

  static AppScope of(BuildContext context) {
    final scope = context.dependOnInheritedWidgetOfExactType<AppScope>();
    assert(scope != null, 'AppScope not found in widget tree');
    return scope!;
  }

  @override
  bool updateShouldNotify(AppScope oldWidget) =>
      progress != oldWidget.progress || game != oldWidget.game;
}
