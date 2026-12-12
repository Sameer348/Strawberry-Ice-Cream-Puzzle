import 'package:flutter/material.dart';

import '../../app/app_scope.dart';
import '../../app/routes.dart';
import '../../app/theme.dart';
import '../../core/audio/audio_service.dart';
import '../../core/progression/progression.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/widgets/candy_button.dart';
import '../../shared/widgets/common.dart';
import '../../shared/widgets/sweet_background.dart';

/// Shown after Unity reports levelCompleted: animated stars, then any new
/// recipe / item / badge / mode, then Next, Replay and Home.
class LevelCompleteScreen extends StatefulWidget {
  const LevelCompleteScreen({super.key, required this.outcome});
  final LevelOutcome outcome;

  @override
  State<LevelCompleteScreen> createState() => _LevelCompleteScreenState();
}

class _LevelCompleteScreenState extends State<LevelCompleteScreen>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 1800),
  );

  @override
  void initState() {
    super.initState();
    AudioService.instance.playSfx(Sfx.reward);
    _c.addListener(_starSounds);
    _c.forward();
  }

  int _played = 0;
  void _starSounds() {
    final shown = (_c.value * 4).floor().clamp(0, widget.outcome.stars);
    while (_played < shown) {
      _played++;
      AudioService.instance.playSfx(Sfx.star);
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final o = widget.outcome;
    final level = ContentCatalog.level(o.mode, o.level);
    final progress = AppScope.of(context).progress.progress;
    final next = Progression.followingLevel(progress, o.mode, o.level);
    final cheer = switch (o.stars) {
      3 => 'Perfect!',
      2 => 'Yummy!',
      _ => 'Well done!',
    };

    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) {
          Navigator.of(context)
              .pushNamedAndRemoveUntil(Routes.home, (_) => false);
        }
      },
      child: Scaffold(
        body: SweetBackground(
          colors: const [
            AppColors.strawberry,
            AppColors.peach,
            AppColors.cream,
          ],
          emojis: const ['⭐', '🎉', '🍓', '✨'],
          child: SafeArea(
            child: Center(
              child: SingleChildScrollView(
                padding: const EdgeInsets.all(24),
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 460),
                  child: Column(
                    children: [
                      Text(
                        cheer,
                        key: const Key('cheer'),
                        style: const TextStyle(
                          fontSize: 48,
                          fontWeight: FontWeight.w900,
                          color: Colors.white,
                          shadows: [
                            Shadow(color: Colors.black26, blurRadius: 8),
                          ],
                        ),
                      ),
                      const SizedBox(height: 8),
                      Text(
                        level.title,
                        textAlign: TextAlign.center,
                        style: const TextStyle(
                          fontSize: 22,
                          fontWeight: FontWeight.w800,
                        ),
                      ),
                      const SizedBox(height: 16),
                      _AnimatedStars(controller: _c, stars: o.stars),
                      const SizedBox(height: 20),
                      if (o.hasRewards)
                        FadeTransition(
                          opacity: CurvedAnimation(
                            parent: _c,
                            curve: const Interval(0.7, 1.0),
                          ),
                          child: _RewardList(outcome: o),
                        ),
                      const SizedBox(height: 24),
                      if (next != null) ...[
                        CandyButton(
                          key: const Key('nextLevelButton'),
                          label: 'Next level',
                          emoji: '➡️',
                          width: double.infinity,
                          height: 80,
                          fontSize: 28,
                          onPressed: () => Navigator.of(context)
                              .pushReplacementNamed(
                                Routes.game,
                                arguments: GameRouteArgs(
                                  next.mode,
                                  next.number,
                                ),
                              ),
                        ),
                        const SizedBox(height: 14),
                      ],
                      Row(
                        children: [
                          Expanded(
                            child: CandyButton(
                              key: const Key('replayButton'),
                              label: 'Replay',
                              emoji: '🔁',
                              color: AppColors.sky,
                              fontSize: 20,
                              onPressed: () => Navigator.of(context)
                                  .pushReplacementNamed(
                                    Routes.game,
                                    arguments: GameRouteArgs(o.mode, o.level),
                                  ),
                            ),
                          ),
                          const SizedBox(width: 12),
                          Expanded(
                            child: CandyButton(
                              key: const Key('homeButton'),
                              label: 'Home',
                              emoji: '🏠',
                              color: AppColors.mint,
                              textColor: AppColors.cocoa,
                              fontSize: 20,
                              onPressed: () => Navigator.of(context)
                                  .pushNamedAndRemoveUntil(
                                    Routes.home,
                                    (_) => false,
                                  ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _AnimatedStars extends StatelessWidget {
  const _AnimatedStars({required this.controller, required this.stars});
  final AnimationController controller;
  final int stars;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        for (var i = 0; i < 3; i++)
          ScaleTransition(
            scale: CurvedAnimation(
              parent: controller,
              curve: Interval(
                0.15 + i * 0.18,
                0.45 + i * 0.18,
                curve: Curves.elasticOut,
              ),
            ),
            child: Padding(
              padding: EdgeInsets.only(
                bottom: i == 1 ? 24 : 0,
                left: 4,
                right: 4,
              ),
              child: Icon(
                i < stars ? Icons.star_rounded : Icons.star_outline_rounded,
                size: i == 1 ? 104 : 84,
                color: i < stars ? const Color(0xFFFFC233) : Colors.white70,
                shadows: const [Shadow(color: Colors.black26, blurRadius: 10)],
              ),
            ),
          ),
      ],
    );
  }
}

class _RewardList extends StatelessWidget {
  const _RewardList({required this.outcome});
  final LevelOutcome outcome;

  @override
  Widget build(BuildContext context) {
    final rows = <Widget>[];
    for (final r in outcome.newRecipes) {
      final recipe = ContentCatalog.recipes.firstWhere((e) => e.id == r);
      rows.add(_row(recipe.emoji, 'New recipe', recipe.name));
    }
    for (final id in outcome.newItems) {
      final item = ContentCatalog.item(id);
      if (item != null) {
        rows.add(
          _row(
            item.emoji,
            'New ${item.category.label.toLowerCase()}',
            item.name,
          ),
        );
      }
    }
    for (final id in outcome.newAchievements) {
      final a = ContentCatalog.achievements.firstWhere((e) => e.id == id);
      rows.add(_row(a.emoji, 'New badge', a.title));
    }
    final m = outcome.newlyUnlockedMode;
    if (m != null) {
      final info = ContentCatalog.mode(m);
      rows.add(_row(info.emoji, 'New mode open', info.title));
    }
    return CandyCard(
      key: const Key('rewardList'),
      child: Column(children: rows),
    );
  }

  Widget _row(String emoji, String kind, String name) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 6),
    child: Row(
      children: [
        Text(emoji, style: const TextStyle(fontSize: 36)),
        const SizedBox(width: 12),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                kind,
                style: const TextStyle(fontSize: 14, color: Colors.black54),
              ),
              Text(
                name,
                style: const TextStyle(
                  fontSize: 19,
                  fontWeight: FontWeight.w900,
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}
