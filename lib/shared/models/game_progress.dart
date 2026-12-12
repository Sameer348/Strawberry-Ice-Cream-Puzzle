/// Everything the game remembers. Stored only on the device.
class GameProgress {
  const GameProgress({
    this.levelStars = const {},
    this.unlockedRecipes = const {},
    this.unlockedItems = const {},
    this.achievements = const {},
    this.musicEnabled = true,
    this.soundEnabled = true,
  });

  /// Key: `gameMode:level`, value: best stars 0..3.
  final Map<String, int> levelStars;
  final Set<String> unlockedRecipes;

  /// Earned unlockable item ids (starting items are implicit).
  final Set<String> unlockedItems;
  final Set<String> achievements;
  final bool musicEnabled;
  final bool soundEnabled;

  static const int schemaVersion = 2;

  static String key(String mode, int level) => '$mode:$level';

  int starsFor(String mode, int level) => levelStars[key(mode, level)] ?? 0;

  bool isCompleted(String mode, int level) =>
      levelStars.containsKey(key(mode, level));

  /// Level 1 of an unlocked mode is open; level n opens after n-1.
  bool isLevelUnlocked(String mode, int level) =>
      level == 1 || isCompleted(mode, level - 1);

  int completedCountFor(String mode) =>
      levelStars.keys.where((k) => k.startsWith('$mode:')).length;

  int starsForMode(String mode) => levelStars.entries
      .where((e) => e.key.startsWith('$mode:'))
      .fold(0, (a, e) => a + e.value);

  int get totalStars => levelStars.values.fold(0, (a, b) => a + b);

  int get completedLevels => levelStars.length;

  GameProgress copyWith({
    Map<String, int>? levelStars,
    Set<String>? unlockedRecipes,
    Set<String>? unlockedItems,
    Set<String>? achievements,
    bool? musicEnabled,
    bool? soundEnabled,
  }) => GameProgress(
    levelStars: levelStars ?? this.levelStars,
    unlockedRecipes: unlockedRecipes ?? this.unlockedRecipes,
    unlockedItems: unlockedItems ?? this.unlockedItems,
    achievements: achievements ?? this.achievements,
    musicEnabled: musicEnabled ?? this.musicEnabled,
    soundEnabled: soundEnabled ?? this.soundEnabled,
  );

  /// Records a result, keeping the best star count.
  GameProgress withLevelResult(String mode, int level, int stars) {
    final k = key(mode, level);
    final old = levelStars[k];
    final best = old != null && old > stars ? old : stars;
    return copyWith(levelStars: {...levelStars, k: best});
  }

  Map<String, Object?> toJson() => {
    'schemaVersion': schemaVersion,
    'levelStars': levelStars,
    'unlockedRecipes': unlockedRecipes.toList()..sort(),
    'unlockedItems': unlockedItems.toList()..sort(),
    'achievements': achievements.toList()..sort(),
    'musicEnabled': musicEnabled,
    'soundEnabled': soundEnabled,
  };

  /// Tolerant parser: any invalid field falls back to its default rather
  /// than throwing, so one bad value never wipes the whole save.
  factory GameProgress.fromJson(Map<String, Object?> json) {
    const d = GameProgress();
    final stars = <String, int>{};
    final rawStars = json['levelStars'];
    if (rawStars is Map) {
      rawStars.forEach((k, v) {
        if (k is String && v is int && v >= 0 && v <= 3) stars[k] = v;
      });
    }
    Set<String> strings(Object? v, Set<String> fallback) =>
        v is List ? v.whereType<String>().toSet() : fallback;
    bool flag(Object? v, bool fallback) => v is bool ? v : fallback;

    return GameProgress(
      levelStars: stars,
      unlockedRecipes: strings(json['unlockedRecipes'], d.unlockedRecipes),
      // v1 saves used "unlockedRewards".
      unlockedItems: strings(
        json['unlockedItems'] ?? json['unlockedRewards'],
        d.unlockedItems,
      ),
      achievements: strings(json['achievements'], d.achievements),
      musicEnabled: flag(json['musicEnabled'], d.musicEnabled),
      soundEnabled: flag(json['soundEnabled'], d.soundEnabled),
    );
  }
}
