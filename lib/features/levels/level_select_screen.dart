import 'package:flutter/material.dart';

import '../../app/app_scope.dart';
import '../../app/routes.dart';
import '../../app/theme.dart';
import '../../core/progression/progression.dart';
import '../../game/game_events.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/widgets/common.dart';

/// The five levels of one mode.
class LevelSelectScreen extends StatelessWidget {
  const LevelSelectScreen({super.key, required this.mode});
  final GameMode mode;

  @override
  Widget build(BuildContext context) {
    final scope = AppScope.of(context);
    final info = ContentCatalog.mode(mode);
    return SweetPage(
      title: info.title,
      colors: [info.color, AppColors.cream],
      child: ListenableBuilder(
        listenable: scope.progress,
        builder: (context, _) {
          final p = scope.progress.progress;
          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              for (final l in ContentCatalog.levelsFor(mode))
                Padding(
                  padding: const EdgeInsets.only(bottom: 14),
                  child: _LevelTile(
                    level: l,
                    color: info.color,
                    playable: Progression.isLevelPlayable(p, mode, l.number),
                    stars: p.starsFor(mode.id, l.number),
                    completed: p.isCompleted(mode.id, l.number),
                  ),
                ),
            ],
          );
        },
      ),
    );
  }
}

class _LevelTile extends StatelessWidget {
  const _LevelTile({
    required this.level,
    required this.color,
    required this.playable,
    required this.stars,
    required this.completed,
  });

  final LevelInfo level;
  final Color color;
  final bool playable;
  final int stars;
  final bool completed;

  @override
  Widget build(BuildContext context) {
    return CandyCard(
      key: Key('level_${level.mode.id}_${level.number}'),
      onTap: playable
          ? () => Navigator.of(context).pushNamed(
              Routes.game,
              arguments: GameRouteArgs(level.mode, level.number),
            )
          : () => ScaffoldMessenger.of(context)
              ..hideCurrentSnackBar()
              ..showSnackBar(
                const SnackBar(
                  content: Text(
                    'Finish the level before to open this one! 🔒',
                    style: TextStyle(fontSize: 18),
                  ),
                ),
              ),
      child: Row(
        children: [
          Container(
            width: 64,
            height: 64,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              color: playable ? color : Colors.grey.shade300,
              shape: BoxShape.circle,
            ),
            child: playable
                ? Text(
                    '${level.number}',
                    style: const TextStyle(
                      fontSize: 30,
                      fontWeight: FontWeight.w900,
                    ),
                  )
                : const Icon(Icons.lock_rounded, size: 30),
          ),
          const SizedBox(width: 16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  level.title,
                  style: const TextStyle(
                    fontSize: 20,
                    fontWeight: FontWeight.w800,
                  ),
                ),
                const SizedBox(height: 4),
                if (completed)
                  StarRow(filled: stars, size: 26)
                else
                  Text(
                    playable ? 'Ready to play!' : 'Locked',
                    style: const TextStyle(fontSize: 15),
                  ),
              ],
            ),
          ),
          if (playable)
            const Icon(
              Icons.play_circle_fill_rounded,
              size: 48,
              color: AppColors.strawberryDeep,
            ),
        ],
      ),
    );
  }
}
