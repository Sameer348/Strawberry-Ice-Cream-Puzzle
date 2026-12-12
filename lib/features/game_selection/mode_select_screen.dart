import 'package:flutter/material.dart';

import '../../app/app_scope.dart';
import '../../app/routes.dart';
import '../../core/progression/progression.dart';
import '../../game/game_events.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/widgets/common.dart';

/// Grid of the six game modes with progress and lock state.
class ModeSelectScreen extends StatelessWidget {
  const ModeSelectScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final scope = AppScope.of(context);
    return SweetPage(
      title: 'Game Modes',
      child: ListenableBuilder(
        listenable: scope.progress,
        builder: (context, _) {
          final p = scope.progress.progress;
          return LayoutBuilder(
            builder: (context, box) {
              final cols = box.maxWidth > 560 ? 3 : 2;
              return GridView.count(
                padding: const EdgeInsets.all(16),
                crossAxisCount: cols,
                mainAxisSpacing: 16,
                crossAxisSpacing: 16,
                childAspectRatio: 0.74,
                children: [
                  for (final m in ContentCatalog.modes)
                    _ModeCard(
                      info: m,
                      unlocked: Progression.isModeUnlocked(p, m.mode),
                      done: p.completedCountFor(m.mode.id),
                      stars: p.starsForMode(m.mode.id),
                    ),
                ],
              );
            },
          );
        },
      ),
    );
  }
}

class _ModeCard extends StatelessWidget {
  const _ModeCard({
    required this.info,
    required this.unlocked,
    required this.done,
    required this.stars,
  });

  final ModeInfo info;
  final bool unlocked;
  final int done;
  final int stars;

  void _lockedHint(BuildContext context) {
    final i = GameMode.values.indexOf(info.mode);
    final prev = ContentCatalog.mode(GameMode.values[i - 1]);
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(
        SnackBar(
          content: Text(
            'Finish level 1 of ${prev.title} to open this! 🔒',
            style: const TextStyle(fontSize: 18),
          ),
        ),
      );
  }

  @override
  Widget build(BuildContext context) {
    return CandyCard(
      key: Key('mode_${info.mode.id}'),
      color: unlocked ? info.color : Colors.grey.shade300,
      onTap: unlocked
          ? () =>
                Navigator.of(context)
                    .pushNamed(Routes.levels, arguments: info.mode)
          : () => _lockedHint(context),
      child: FittedBox(
        fit: BoxFit.scaleDown,
        child: SizedBox(
          width: 196,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Stack(
                alignment: Alignment.center,
                children: [
                  Opacity(
                    opacity: unlocked ? 1 : 0.35,
                    child: Text(
                      info.emoji,
                      style: const TextStyle(fontSize: 64),
                    ),
                  ),
                  if (!unlocked)
                    const Icon(
                      Icons.lock_rounded,
                      size: 44,
                      color: Colors.black54,
                    ),
                ],
              ),
              const SizedBox(height: 8),
              Text(
                info.title,
                textAlign: TextAlign.center,
                style: const TextStyle(
                  fontSize: 20,
                  fontWeight: FontWeight.w900,
                ),
              ),
              const SizedBox(height: 4),
              Text(
                info.blurb,
                textAlign: TextAlign.center,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(fontSize: 13),
              ),
              const SizedBox(height: 8),
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  const Icon(Icons.star_rounded, color: Color(0xFFFFC233)),
                  Text(
                    ' $stars/${ContentCatalog.levelsPerMode * 3}',
                    style: const TextStyle(fontWeight: FontWeight.w800),
                  ),
                  const SizedBox(width: 10),
                  const Icon(
                    Icons.check_circle_rounded,
                    size: 18,
                    color: Colors.black45,
                  ),
                  Text(
                    ' $done/${ContentCatalog.levelsPerMode}',
                    style: const TextStyle(fontWeight: FontWeight.w800),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}
