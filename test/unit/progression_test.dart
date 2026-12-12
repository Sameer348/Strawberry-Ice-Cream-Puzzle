import 'package:flutter_test/flutter_test.dart';
import 'package:strawberry_ice_cream/core/progression/progression.dart';
import 'package:strawberry_ice_cream/game/game_events.dart';
import 'package:strawberry_ice_cream/shared/models/content_catalog.dart';
import 'package:strawberry_ice_cream/shared/models/game_progress.dart';

void main() {
  test('catalog has 6 modes x 5 levels with unique recipes and rewards', () {
    expect(ContentCatalog.modes.length, 6);
    expect(ContentCatalog.levels.length, 30);
    expect(ContentCatalog.recipes.map((r) => r.id).toSet().length, 30);
    final rewards = ContentCatalog.levels.map((l) => l.rewardId).toList();
    expect(rewards.toSet().length, 30);
    for (final id in rewards) {
      expect(ContentCatalog.item(id), isNotNull, reason: id);
      expect(ContentCatalog.startingItems.contains(id), isFalse, reason: id);
    }
    for (final id in ContentCatalog.startingItems) {
      expect(ContentCatalog.item(id), isNotNull, reason: id);
    }
  });

  test('only strawberry lab level 1 is playable on a fresh save', () {
    const p = GameProgress();
    for (final l in ContentCatalog.levels) {
      final expected = l.mode == GameMode.strawberryLab && l.number == 1;
      expect(
        Progression.isLevelPlayable(p, l.mode, l.number),
        expected,
        reason: '${l.mode.id}/${l.number}',
      );
    }
    expect(Progression.nextLevel(p).mode, GameMode.strawberryLab);
    expect(Progression.nextLevel(p).number, 1);
  });

  test('first completion unlocks recipe, item, badge and next mode', () {
    final (after, o) = Progression.applyLevelResult(
      const GameProgress(),
      GameMode.strawberryLab,
      1,
      3,
    );
    expect(o.newRecipes, ['strawberry_lab_1']);
    expect(o.newItems, ['flavor_strawberry']);
    expect(o.newAchievements.toSet(), {'first_treat', 'perfect_three'});
    expect(o.newlyUnlockedMode, GameMode.coneStudio);
    expect(
      Progression.isLevelPlayable(after, GameMode.strawberryLab, 2),
      isTrue,
    );
    expect(Progression.isLevelPlayable(after, GameMode.coneStudio, 1), isTrue);
    expect(Progression.ownsItem(after, 'flavor_strawberry'), isTrue);
  });

  test('replay keeps best stars and gives no duplicate rewards', () {
    final (p1, _) = Progression.applyLevelResult(
      const GameProgress(),
      GameMode.strawberryLab,
      1,
      3,
    );
    final (p2, o2) = Progression.applyLevelResult(
      p1,
      GameMode.strawberryLab,
      1,
      1,
    );
    expect(p2.starsFor('strawberry_lab', 1), 3);
    expect(o2.hasRewards, isFalse);
    expect(o2.previousBest, 3);
  });

  test('finishing everything with 3 stars earns every badge', () {
    var p = const GameProgress();
    for (final l in ContentCatalog.levels) {
      expect(
        Progression.isLevelPlayable(p, l.mode, l.number),
        isTrue,
        reason: '${l.mode.id}/${l.number}',
      );
      (p, _) = Progression.applyLevelResult(p, l.mode, l.number, 3);
    }
    expect(p.totalStars, 90);
    expect(p.unlockedRecipes.length, 30);
    expect(
      p.achievements,
      ContentCatalog.achievements.map((a) => a.id).toSet(),
    );
    for (final i in ContentCatalog.items) {
      expect(Progression.ownsItem(p, i.id), isTrue, reason: i.id);
    }
  });

  test('followingLevel crosses into the next mode once unlocked', () {
    var p = const GameProgress();
    for (var l = 1; l <= 5; l++) {
      (p, _) = Progression.applyLevelResult(p, GameMode.strawberryLab, l, 2);
    }
    final next = Progression.followingLevel(p, GameMode.strawberryLab, 5);
    expect(next?.mode, GameMode.coneStudio);
    expect(next?.number, 1);
  });

  test('v1 save field unlockedRewards migrates to unlockedItems', () {
    final p = GameProgress.fromJson({
      'unlockedRewards': ['cone_waffle'],
    });
    expect(p.unlockedItems, {'cone_waffle'});
  });
}
