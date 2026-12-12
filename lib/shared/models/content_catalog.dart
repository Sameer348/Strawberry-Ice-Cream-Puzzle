import 'package:flutter/material.dart';

import '../../app/theme.dart';
import '../../game/game_events.dart';

/// Static game content: modes, levels, recipes, unlockable items and
/// achievements. Unity owns the gameplay of each level; Flutter owns the
/// names, progression and rewards.

class ModeInfo {
  const ModeInfo({
    required this.mode,
    required this.title,
    required this.emoji,
    required this.color,
    required this.blurb,
  });
  final GameMode mode;
  final String title;
  final String emoji;
  final Color color;
  final String blurb;
}

class LevelInfo {
  const LevelInfo({
    required this.mode,
    required this.number,
    required this.title,
    required this.recipeId,
    required this.rewardId,
  });
  final GameMode mode;
  final int number;
  final String title;

  /// Recipe added to the collection the first time this level is completed.
  final String recipeId;

  /// Item unlocked the first time this level is completed.
  final String rewardId;
}

enum ItemCategory {
  flavor('Flavors', '🍨'),
  topping('Toppings', '🍒'),
  cone('Cones', '🍦'),
  cup('Cups', '🥤'),
  shopDecor('Shop decorations', '🎀'),
  truckDecor('Truck decorations', '🚚');

  const ItemCategory(this.label, this.emoji);
  final String label;
  final String emoji;
}

class UnlockableItem {
  const UnlockableItem(this.id, this.category, this.name, this.emoji);
  final String id;
  final ItemCategory category;
  final String name;
  final String emoji;
}

class RecipeInfo {
  const RecipeInfo(this.id, this.name, this.emoji, this.mode);
  final String id;
  final String name;
  final String emoji;
  final GameMode mode;
}

class Achievement {
  const Achievement(this.id, this.title, this.description, this.emoji);
  final String id;
  final String title;
  final String description;
  final String emoji;
}

class ContentCatalog {
  const ContentCatalog._();

  static const int levelsPerMode = 5;

  static const modes = <ModeInfo>[
    ModeInfo(
      mode: GameMode.strawberryLab,
      title: 'Strawberry Lab',
      emoji: '🍓',
      color: AppColors.strawberry,
      blurb: 'Make ice cream from fresh strawberries',
    ),
    ModeInfo(
      mode: GameMode.coneStudio,
      title: 'Cone Studio',
      emoji: '🍦',
      color: AppColors.peach,
      blurb: 'Stack scoops on crunchy cones',
    ),
    ModeInfo(
      mode: GameMode.cupStudio,
      title: 'Cup Studio',
      emoji: '🥤',
      color: AppColors.sky,
      blurb: 'Pour colourful layers in a cup',
    ),
    ModeInfo(
      mode: GameMode.sundaeStudio,
      title: 'Sundae Studio',
      emoji: '🍨',
      color: Color(0xFFD7B5FF),
      blurb: 'Build a tall sundae with sauces',
    ),
    ModeInfo(
      mode: GameMode.popsicleFactory,
      title: 'Popsicle Factory',
      emoji: '🍭',
      color: Color(0xFFFFE37A),
      blurb: 'Freeze fruity popsicles',
    ),
    ModeInfo(
      mode: GameMode.gelatoTruck,
      title: 'Gelato & Truck',
      emoji: '🚚',
      color: AppColors.mint,
      blurb: 'Serve happy customers',
    ),
  ];

  static ModeInfo mode(GameMode m) => modes.firstWhere((e) => e.mode == m);

  static const _levelTitles = <GameMode, List<String>>{
    GameMode.strawberryLab: [
      'Classic Strawberry',
      'Strawberry Vanilla Swirl',
      'Strawberry Banana',
      'Strawberry Choco Chip',
      'Strawberry Cheesecake',
    ],
    GameMode.coneStudio: [
      'Single Scoop Cone',
      'Double Chocolate Cone',
      'Rainbow Sprinkle Cone',
      'Triple Tower Cone',
      'Cherry Wafer Deluxe',
    ],
    GameMode.cupStudio: [
      'Vanilla Cup',
      'Minty Two-Layer Cup',
      'Triple Layer Cup',
      'Fruit Parfait Cup',
      'Cloud Cream Cup',
    ],
    GameMode.sundaeStudio: [
      'Chocolate Sundae',
      'Strawberry Sundae',
      'Caramel Nut Sundae',
      'Banana Boat Sundae',
      'Grand Party Sundae',
    ],
    GameMode.popsicleFactory: [
      'Orange Pop',
      'Watermelon Pop',
      'Mango Milk Pop',
      'Berry Rainbow Pop',
      'Choco-Dipped Pop',
    ],
    GameMode.gelatoTruck: [
      'Pistachio Gelato',
      'Lemon Gelato',
      'First Truck Customers',
      'Busy Truck Day',
      'Gelato Festival',
    ],
  };

  static const _recipeEmoji = <GameMode, String>{
    GameMode.strawberryLab: '🍓',
    GameMode.coneStudio: '🍦',
    GameMode.cupStudio: '🥤',
    GameMode.sundaeStudio: '🍨',
    GameMode.popsicleFactory: '🍭',
    GameMode.gelatoTruck: '🍧',
  };

  /// Reward item for each level, in mode order (6 x 5 = 30).
  static const _levelRewards = <String>[
    // strawberry lab
    'flavor_strawberry', 'topping_sprinkles', 'flavor_banana',
    'topping_choco_chips', 'shop_strawberry_lamp',
    // cone studio
    'cone_waffle', 'cone_chocolate', 'topping_rainbow', 'cone_sugar',
    'topping_wafer',
    // cup studio
    'cup_polka', 'flavor_mint', 'cup_stripes', 'topping_fruit',
    'shop_cloud_shelf',
    // sundae studio
    'topping_cherry', 'cup_sundae_glass', 'topping_nuts', 'flavor_caramel',
    'shop_party_bunting',
    // popsicle factory
    'flavor_orange', 'flavor_watermelon', 'flavor_mango', 'topping_berries',
    'shop_popsicle_sign',
    // gelato truck
    'flavor_pistachio', 'flavor_lemon', 'truck_stripes', 'truck_balloons',
    'truck_star_lights',
  ];

  static final List<LevelInfo> levels = [
    for (var mi = 0; mi < modes.length; mi++)
      for (var l = 1; l <= levelsPerMode; l++)
        LevelInfo(
          mode: modes[mi].mode,
          number: l,
          title: _levelTitles[modes[mi].mode]![l - 1],
          recipeId: '${modes[mi].mode.id}_$l',
          rewardId: _levelRewards[mi * levelsPerMode + l - 1],
        ),
  ];

  static LevelInfo level(GameMode m, int n) =>
      levels.firstWhere((e) => e.mode == m && e.number == n);

  static List<LevelInfo> levelsFor(GameMode m) =>
      levels.where((e) => e.mode == m).toList();

  static final List<RecipeInfo> recipes = [
    for (final l in levels)
      RecipeInfo(l.recipeId, l.title, _recipeEmoji[l.mode]!, l.mode),
  ];

  static const items = <UnlockableItem>[
    // Starting items (owned from the first launch).
    UnlockableItem('flavor_vanilla', ItemCategory.flavor, 'Vanilla', '🤍'),
    UnlockableItem('flavor_chocolate', ItemCategory.flavor, 'Chocolate', '🤎'),
    UnlockableItem('cone_classic', ItemCategory.cone, 'Classic cone', '🍦'),
    UnlockableItem('cup_plain', ItemCategory.cup, 'Plain cup', '🥛'),
    UnlockableItem(
      'topping_syrup',
      ItemCategory.topping,
      'Chocolate syrup',
      '🍫',
    ),
    // Earned items.
    UnlockableItem(
      'flavor_strawberry',
      ItemCategory.flavor,
      'Strawberry',
      '🍓',
    ),
    UnlockableItem('flavor_banana', ItemCategory.flavor, 'Banana', '🍌'),
    UnlockableItem('flavor_mint', ItemCategory.flavor, 'Mint', '🌿'),
    UnlockableItem('flavor_caramel', ItemCategory.flavor, 'Caramel', '🍯'),
    UnlockableItem('flavor_orange', ItemCategory.flavor, 'Orange', '🍊'),
    UnlockableItem(
      'flavor_watermelon',
      ItemCategory.flavor,
      'Watermelon',
      '🍉',
    ),
    UnlockableItem('flavor_mango', ItemCategory.flavor, 'Mango', '🥭'),
    UnlockableItem('flavor_pistachio', ItemCategory.flavor, 'Pistachio', '💚'),
    UnlockableItem('flavor_lemon', ItemCategory.flavor, 'Lemon', '🍋'),
    UnlockableItem('topping_sprinkles', ItemCategory.topping, 'Sprinkles', '✨'),
    UnlockableItem(
      'topping_choco_chips',
      ItemCategory.topping,
      'Choco chips',
      '🍪',
    ),
    UnlockableItem(
      'topping_rainbow',
      ItemCategory.topping,
      'Rainbow dots',
      '🌈',
    ),
    UnlockableItem('topping_wafer', ItemCategory.topping, 'Wafer stick', '🥖'),
    UnlockableItem('topping_fruit', ItemCategory.topping, 'Fruit pieces', '🍑'),
    UnlockableItem('topping_cherry', ItemCategory.topping, 'Cherry', '🍒'),
    UnlockableItem('topping_nuts', ItemCategory.topping, 'Crunchy nuts', '🥜'),
    UnlockableItem('topping_berries', ItemCategory.topping, 'Berries', '🫐'),
    UnlockableItem('cone_waffle', ItemCategory.cone, 'Waffle cone', '🧇'),
    UnlockableItem('cone_chocolate', ItemCategory.cone, 'Chocolate cone', '🍫'),
    UnlockableItem('cone_sugar', ItemCategory.cone, 'Sugar cone', '🍬'),
    UnlockableItem('cup_polka', ItemCategory.cup, 'Polka-dot cup', '🔴'),
    UnlockableItem('cup_stripes', ItemCategory.cup, 'Striped cup', '🎏'),
    UnlockableItem('cup_sundae_glass', ItemCategory.cup, 'Sundae glass', '🍸'),
    UnlockableItem(
      'shop_strawberry_lamp',
      ItemCategory.shopDecor,
      'Strawberry lamp',
      '💡',
    ),
    UnlockableItem(
      'shop_cloud_shelf',
      ItemCategory.shopDecor,
      'Cloud shelf',
      '☁️',
    ),
    UnlockableItem(
      'shop_party_bunting',
      ItemCategory.shopDecor,
      'Party bunting',
      '🎉',
    ),
    UnlockableItem(
      'shop_popsicle_sign',
      ItemCategory.shopDecor,
      'Popsicle sign',
      '🪧',
    ),
    UnlockableItem(
      'truck_stripes',
      ItemCategory.truckDecor,
      'Candy stripes',
      '🍭',
    ),
    UnlockableItem('truck_balloons', ItemCategory.truckDecor, 'Balloons', '🎈'),
    UnlockableItem(
      'truck_star_lights',
      ItemCategory.truckDecor,
      'Star lights',
      '⭐',
    ),
  ];

  static const startingItems = <String>{
    'flavor_vanilla',
    'flavor_chocolate',
    'cone_classic',
    'cup_plain',
    'topping_syrup',
  };

  static UnlockableItem? item(String id) {
    for (final i in items) {
      if (i.id == id) return i;
    }
    return null;
  }

  static const achievements = <Achievement>[
    Achievement('first_treat', 'First Treat', 'Finish your first level', '🎈'),
    Achievement(
      'perfect_three',
      'Perfect Chef',
      'Get 3 stars on a level',
      '🌟',
    ),
    Achievement('star_25', 'Star Collector', 'Collect 25 stars', '⭐'),
    Achievement('explorer', 'Explorer', 'Finish a level in every mode', '🗺️'),
    Achievement(
      'mode_master',
      'Mode Master',
      'Finish all 5 levels of a mode',
      '🏅',
    ),
    Achievement('star_90', 'Ice Cream Legend', 'Collect all 90 stars', '👑'),
  ];
}
