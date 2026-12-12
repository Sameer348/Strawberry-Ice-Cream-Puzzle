import 'package:flutter/material.dart';

import '../../app/app_scope.dart';
import '../../core/progression/progression.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/widgets/common.dart';

/// Unlocked items by category, plus achievements.
class RewardsScreen extends StatelessWidget {
  const RewardsScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final scope = AppScope.of(context);
    return DefaultTabController(
      length: 2,
      child: SweetPage(
        title: 'Rewards',
        child: ListenableBuilder(
          listenable: scope.progress,
          builder: (context, _) {
            final p = scope.progress.progress;
            return Column(
              children: [
                const TabBar(
                  labelStyle: TextStyle(
                    fontSize: 18,
                    fontWeight: FontWeight.w900,
                  ),
                  tabs: [
                    Tab(text: '🎁 Treasures', height: 56),
                    Tab(text: '🏅 Badges', height: 56),
                  ],
                ),
                Expanded(
                  child: TabBarView(
                    children: [
                      ListView(
                        padding: const EdgeInsets.all(16),
                        children: [
                          for (final c in ItemCategory.values) ...[
                            Padding(
                              padding: const EdgeInsets.fromLTRB(4, 8, 4, 8),
                              child: Text(
                                '${c.emoji}  ${c.label}',
                                style: const TextStyle(
                                  fontSize: 20,
                                  fontWeight: FontWeight.w900,
                                ),
                              ),
                            ),
                            Wrap(
                              spacing: 10,
                              runSpacing: 10,
                              children: [
                                for (final i in ContentCatalog.items.where(
                                  (i) => i.category == c,
                                ))
                                  _ItemChip(
                                    item: i,
                                    owned: Progression.ownsItem(p, i.id),
                                  ),
                              ],
                            ),
                          ],
                        ],
                      ),
                      ListView(
                        padding: const EdgeInsets.all(16),
                        children: [
                          for (final a in ContentCatalog.achievements)
                            Padding(
                              padding: const EdgeInsets.only(bottom: 12),
                              child: _BadgeTile(
                                achievement: a,
                                earned: p.achievements.contains(a.id),
                              ),
                            ),
                        ],
                      ),
                    ],
                  ),
                ),
              ],
            );
          },
        ),
      ),
    );
  }
}

class _ItemChip extends StatelessWidget {
  const _ItemChip({required this.item, required this.owned});
  final UnlockableItem item;
  final bool owned;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 104,
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: owned ? Colors.white : Colors.white54,
        borderRadius: BorderRadius.circular(22),
        boxShadow: owned
            ? const [BoxShadow(color: Colors.black12, blurRadius: 8)]
            : null,
      ),
      child: Column(
        children: [
          Text(owned ? item.emoji : '🔒', style: const TextStyle(fontSize: 34)),
          const SizedBox(height: 4),
          Text(
            owned ? item.name : '???',
            textAlign: TextAlign.center,
            maxLines: 2,
            style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w700),
          ),
        ],
      ),
    );
  }
}

class _BadgeTile extends StatelessWidget {
  const _BadgeTile({required this.achievement, required this.earned});
  final Achievement achievement;
  final bool earned;

  @override
  Widget build(BuildContext context) {
    return CandyCard(
      color: earned ? Colors.white : Colors.white60,
      child: Row(
        children: [
          Opacity(
            opacity: earned ? 1 : 0.3,
            child: Text(
              achievement.emoji,
              style: const TextStyle(fontSize: 44),
            ),
          ),
          const SizedBox(width: 16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  achievement.title,
                  style: const TextStyle(
                    fontSize: 19,
                    fontWeight: FontWeight.w900,
                  ),
                ),
                Text(
                  achievement.description,
                  style: const TextStyle(fontSize: 15),
                ),
              ],
            ),
          ),
          Icon(
            earned ? Icons.verified_rounded : Icons.lock_outline_rounded,
            color: earned ? const Color(0xFF3CB371) : Colors.black38,
            size: 32,
          ),
        ],
      ),
    );
  }
}
