import 'package:flutter/material.dart';

import '../core/progression/progression.dart';
import '../features/game_selection/mode_select_screen.dart';
import '../features/home/home_screen.dart';
import '../features/levels/level_select_screen.dart';
import '../features/recipes/recipes_screen.dart';
import '../features/rewards/level_complete_screen.dart';
import '../features/rewards/rewards_screen.dart';
import '../features/settings/settings_screen.dart';
import '../features/splash/splash_screen.dart';
import '../features/unity_view/unity_game_screen.dart';
import '../game/game_events.dart';

class Routes {
  const Routes._();
  static const splash = '/';
  static const home = '/home';
  static const modes = '/modes';
  static const levels = '/levels';
  static const game = '/game';
  static const complete = '/complete';
  static const recipes = '/recipes';
  static const rewards = '/rewards';
  static const settings = '/settings';
}

/// Arguments for [Routes.game].
class GameRouteArgs {
  const GameRouteArgs(this.mode, this.level);
  final GameMode mode;
  final int level;
}

Route<dynamic> onGenerateRoute(RouteSettings settings) {
  final args = settings.arguments;
  final Widget page = switch (settings.name) {
    Routes.splash => const SplashScreen(),
    Routes.home => const HomeScreen(),
    Routes.modes => const ModeSelectScreen(),
    Routes.levels => LevelSelectScreen(
      mode: args is GameMode ? args : GameMode.strawberryLab,
    ),
    Routes.game =>
      args is GameRouteArgs
          ? UnityGameScreen(mode: args.mode, level: args.level)
          : const UnityGameScreen(mode: GameMode.strawberryLab, level: 1),
    Routes.complete =>
      args is LevelOutcome
          ? LevelCompleteScreen(outcome: args)
          : const HomeScreen(),
    Routes.recipes => const RecipesScreen(),
    Routes.rewards => const RewardsScreen(),
    Routes.settings => const SettingsScreen(),
    _ => const HomeScreen(),
  };
  return PageRouteBuilder<dynamic>(
    settings: settings,
    transitionDuration: const Duration(milliseconds: 380),
    reverseTransitionDuration: const Duration(milliseconds: 280),
    pageBuilder: (_, _, _) => page,
    transitionsBuilder: (_, anim, _, child) {
      final curved = CurvedAnimation(parent: anim, curve: Curves.easeOutBack);
      return FadeTransition(
        opacity: CurvedAnimation(parent: anim, curve: Curves.easeOut),
        child: ScaleTransition(
          scale: Tween(begin: 0.92, end: 1.0).animate(curved),
          child: child,
        ),
      );
    },
  );
}
