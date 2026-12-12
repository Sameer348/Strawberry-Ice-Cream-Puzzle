import '../../game/game_events.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/models/game_progress.dart';

/// What changed after a level was finished, for the completion screen.
class LevelOutcome {
  const LevelOutcome({
    required this.mode,
    required this.level,
    required this.stars,
    required this.previousBest,
    required this.newRecipes,
    required this.newItems,
    required this.newAchievements,
    required this.newlyUnlockedMode,
  });

  final GameMode mode;
  final int level;
  final int stars;
  final int previousBest;
  final List<String> newRecipes;
  final List<String> newItems;
  final List<String> newAchievements;
  final GameMode? newlyUnlockedMode;

  bool get hasRewards =>
      newRecipes.isNotEmpty ||
      newItems.isNotEmpty ||
      newAchievements.isNotEmpty ||
      newlyUnlockedMode != null;
}

/// Pure progression rules (no I/O), unit tested.
class Progression {
  const Progression._();

  /// Strawberry Lab is open from the start; every next mode opens once
  /// level 1 of the previous mode is finished.
  static bool isModeUnlocked(GameProgress p, GameMode mode) {
    final i = GameMode.values.indexOf(mode);
    if (i <= 0) return true;
    return p.isCompleted(GameMode.values[i - 1].id, 1);
  }

  static bool isLevelPlayable(GameProgress p, GameMode mode, int level) =>
      isModeUnlocked(p, mode) &&
      level >= 1 &&
      level <= ContentCatalog.levelsPerMode &&
      p.isLevelUnlocked(mode.id, level);

  static bool ownsItem(GameProgress p, String id) =>
      ContentCatalog.startingItems.contains(id) || p.unlockedItems.contains(id);

  /// The level the big Play button should open: the first unfinished
  /// playable level, or the last level of the last mode when all are done.
  static LevelInfo nextLevel(GameProgress p) {
    for (final l in ContentCatalog.levels) {
      if (isLevelPlayable(p, l.mode, l.number) &&
          !p.isCompleted(l.mode.id, l.number)) {
        return l;
      }
    }
    return ContentCatalog.levels.first;
  }

  /// The level after [mode]/[level], if it is playable.
  static LevelInfo? followingLevel(GameProgress p, GameMode mode, int level) {
    final i = ContentCatalog.levels.indexWhere(
      (l) => l.mode == mode && l.number == level,
    );
    if (i < 0 || i + 1 >= ContentCatalog.levels.length) return null;
    final next = ContentCatalog.levels[i + 1];
    return isLevelPlayable(p, next.mode, next.number) ? next : null;
  }

  static Set<String> earnedAchievements(GameProgress p) {
    final out = <String>{};
    if (p.completedLevels >= 1) out.add('first_treat');
    if (p.levelStars.values.any((s) => s == 3)) out.add('perfect_three');
    if (p.totalStars >= 25) out.add('star_25');
    if (GameMode.values.every((m) => p.completedCountFor(m.id) > 0)) {
      out.add('explorer');
    }
    if (GameMode.values.any(
      (m) => p.completedCountFor(m.id) >= ContentCatalog.levelsPerMode,
    )) {
      out.add('mode_master');
    }
    if (p.totalStars >= ContentCatalog.levels.length * 3) out.add('star_90');
    return out;
  }

  /// Applies a level result and returns the new progress plus what changed.
  static (GameProgress, LevelOutcome) applyLevelResult(
    GameProgress before,
    GameMode mode,
    int level,
    int stars,
  ) {
    final info = ContentCatalog.level(mode, level);
    final prevBest = before.starsFor(mode.id, level);
    final firstTime = !before.isCompleted(mode.id, level);

    var after = before.withLevelResult(mode.id, level, stars);

    final newRecipes = <String>[];
    final newItems = <String>[];
    if (firstTime) {
      if (!after.unlockedRecipes.contains(info.recipeId)) {
        newRecipes.add(info.recipeId);
      }
      if (!ownsItem(after, info.rewardId)) newItems.add(info.rewardId);
      after = after.copyWith(
        unlockedRecipes: {...after.unlockedRecipes, ...newRecipes},
        unlockedItems: {...after.unlockedItems, ...newItems},
      );
    }

    final earned = earnedAchievements(after);
    final newAch = earned.difference(after.achievements).toList();
    after = after.copyWith(achievements: {...after.achievements, ...newAch});

    GameMode? unlockedMode;
    for (final m in GameMode.values) {
      if (!isModeUnlocked(before, m) && isModeUnlocked(after, m)) {
        unlockedMode = m;
      }
    }

    return (
      after,
      LevelOutcome(
        mode: mode,
        level: level,
        stars: stars,
        previousBest: prevBest,
        newRecipes: newRecipes,
        newItems: newItems,
        newAchievements: newAch,
        newlyUnlockedMode: unlockedMode,
      ),
    );
  }
}
