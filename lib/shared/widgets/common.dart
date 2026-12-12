import 'package:flutter/material.dart';

import '../../app/theme.dart';
import 'candy_button.dart';
import 'sweet_background.dart';

/// Row of 3 stars, [filled] of them gold.
class StarRow extends StatelessWidget {
  const StarRow({super.key, required this.filled, this.size = 22});
  final int filled;
  final double size;

  @override
  Widget build(BuildContext context) => Row(
    mainAxisSize: MainAxisSize.min,
    children: [
      for (var i = 0; i < 3; i++)
        Icon(
          i < filled ? Icons.star_rounded : Icons.star_outline_rounded,
          size: size,
          color: i < filled ? const Color(0xFFFFC233) : Colors.black26,
        ),
    ],
  );
}

/// Standard page layout: animated background, back button, big title,
/// width-limited content for tablets.
class SweetPage extends StatelessWidget {
  const SweetPage({
    super.key,
    required this.title,
    required this.child,
    this.trailing,
    this.colors,
  });

  final String title;
  final Widget child;
  final Widget? trailing;
  final List<Color>? colors;

  @override
  Widget build(BuildContext context) {
    final content = SafeArea(
      child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 4),
            child: Row(
              children: [
                CandyIconButton(
                  icon: Icons.arrow_back_rounded,
                  tooltip: 'Back',
                  onPressed: () => Navigator.of(context).maybePop(),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Text(
                    title,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                      fontWeight: FontWeight.w900,
                      color: AppColors.strawberryDeep,
                    ),
                  ),
                ),
                ?trailing,
              ],
            ),
          ),
          Expanded(
            child: Center(
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 720),
                child: child,
              ),
            ),
          ),
        ],
      ),
    );
    return Scaffold(
      body: colors == null
          ? SweetBackground(child: content)
          : SweetBackground(colors: colors!, child: content),
    );
  }
}

/// Rounded white card used across menus.
class CandyCard extends StatelessWidget {
  const CandyCard({
    super.key,
    required this.child,
    this.onTap,
    this.color = Colors.white,
    this.padding = const EdgeInsets.all(16),
  });

  final Widget child;
  final VoidCallback? onTap;
  final Color color;
  final EdgeInsets padding;

  @override
  Widget build(BuildContext context) => Material(
    color: color,
    elevation: 3,
    shadowColor: Colors.black26,
    borderRadius: BorderRadius.circular(28),
    child: InkWell(
      borderRadius: BorderRadius.circular(28),
      onTap: onTap,
      child: Padding(padding: padding, child: child),
    ),
  );
}

/// Friendly yes/no dialog with big buttons.
Future<bool> showCandyConfirm(
  BuildContext context, {
  required String title,
  required String message,
  String yes = 'Yes',
  String no = 'No',
  String emoji = '🤔',
}) async {
  final result = await showDialog<bool>(
    context: context,
    builder: (ctx) => Dialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(32)),
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(emoji, style: const TextStyle(fontSize: 56)),
            const SizedBox(height: 8),
            Text(
              title,
              textAlign: TextAlign.center,
              style: Theme.of(ctx).textTheme.headlineSmall
                  ?.copyWith(fontWeight: FontWeight.w900),
            ),
            const SizedBox(height: 8),
            Text(
              message,
              textAlign: TextAlign.center,
              style: const TextStyle(fontSize: 18),
            ),
            const SizedBox(height: 20),
            Row(
              children: [
                Expanded(
                  child: CandyButton(
                    key: const Key('confirmNo'),
                    label: no,
                    height: 60,
                    fontSize: 20,
                    color: AppColors.mint,
                    textColor: AppColors.cocoa,
                    onPressed: () => Navigator.of(ctx).pop(false),
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: CandyButton(
                    key: const Key('confirmYes'),
                    label: yes,
                    height: 60,
                    fontSize: 20,
                    onPressed: () => Navigator.of(ctx).pop(true),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    ),
  );
  return result ?? false;
}
