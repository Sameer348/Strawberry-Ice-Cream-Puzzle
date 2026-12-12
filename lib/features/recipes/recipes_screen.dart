import 'package:flutter/material.dart';

import '../../app/app_scope.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/widgets/common.dart';

/// Recipe book: one recipe per level, revealed when first completed.
class RecipesScreen extends StatelessWidget {
  const RecipesScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final scope = AppScope.of(context);
    return SweetPage(
      title: 'Recipe Book',
      child: ListenableBuilder(
        listenable: scope.progress,
        builder: (context, _) {
          final p = scope.progress.progress;
          final found = p.unlockedRecipes.length;
          return CustomScrollView(
            slivers: [
              SliverToBoxAdapter(
                child: Padding(
                  padding: const EdgeInsets.all(12),
                  child: Text(
                    '$found of ${ContentCatalog.recipes.length} recipes found',
                    key: const Key('recipeCount'),
                    textAlign: TextAlign.center,
                    style: const TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
              ),
              for (final m in ContentCatalog.modes) ...[
                SliverToBoxAdapter(
                  child: Padding(
                    padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
                    child: Text(
                      '${m.emoji}  ${m.title}',
                      style: const TextStyle(
                        fontSize: 22,
                        fontWeight: FontWeight.w900,
                      ),
                    ),
                  ),
                ),
                SliverPadding(
                  padding: const EdgeInsets.symmetric(horizontal: 16),
                  sliver: SliverGrid.extent(
                    maxCrossAxisExtent: 150,
                    mainAxisSpacing: 12,
                    crossAxisSpacing: 12,
                    childAspectRatio: 0.85,
                    children: [
                      for (final r in ContentCatalog.recipes.where(
                        (r) => r.mode == m.mode,
                      ))
                        _RecipeCard(
                          recipe: r,
                          color: m.color,
                          unlocked: p.unlockedRecipes.contains(r.id),
                        ),
                    ],
                  ),
                ),
              ],
              const SliverToBoxAdapter(child: SizedBox(height: 24)),
            ],
          );
        },
      ),
    );
  }
}

class _RecipeCard extends StatelessWidget {
  const _RecipeCard({
    required this.recipe,
    required this.color,
    required this.unlocked,
  });

  final RecipeInfo recipe;
  final Color color;
  final bool unlocked;

  @override
  Widget build(BuildContext context) {
    return CandyCard(
      color: unlocked ? Colors.white : Colors.white70,
      padding: const EdgeInsets.all(10),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          CircleAvatar(
            radius: 34,
            backgroundColor: unlocked ? color : Colors.grey.shade300,
            child: unlocked
                ? Text(recipe.emoji, style: const TextStyle(fontSize: 36))
                : const Icon(Icons.question_mark_rounded, size: 34),
          ),
          const SizedBox(height: 8),
          Text(
            unlocked ? recipe.name : '???',
            textAlign: TextAlign.center,
            maxLines: 2,
            overflow: TextOverflow.ellipsis,
            style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w800),
          ),
        ],
      ),
    );
  }
}
