import 'dart:math' as math;

import 'package:flutter/material.dart';

import '../../app/theme.dart';

/// Pastel gradient with slowly floating sweets. Pauses automatically when
/// off screen (TickerMode) and respects reduced-motion settings.
class SweetBackground extends StatefulWidget {
  const SweetBackground({
    super.key,
    required this.child,
    this.colors = const [AppColors.peach, AppColors.cream, AppColors.mint],
    this.emojis = const ['🍓', '🍦', '🍒', '🍨', '🍭', '🧁'],
  });

  final Widget child;
  final List<Color> colors;
  final List<String> emojis;

  @override
  State<SweetBackground> createState() => _SweetBackgroundState();
}

class _SweetBackgroundState extends State<SweetBackground>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(seconds: 24),
  );
  late final List<_Floater> _floaters;

  @override
  void initState() {
    super.initState();
    final rnd = math.Random(7);
    _floaters = List.generate(14, (i) {
      return _Floater(
        emoji: widget.emojis[i % widget.emojis.length],
        x: rnd.nextDouble(),
        phase: rnd.nextDouble(),
        size: 22 + rnd.nextDouble() * 22,
        sway: 0.02 + rnd.nextDouble() * 0.04,
        speed: 0.6 + rnd.nextDouble() * 0.8,
      );
    });
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final reduce = MediaQuery.maybeDisableAnimationsOf(context) ?? false;
    if (reduce) {
      _c.stop();
    } else if (!_c.isAnimating) {
      _c.repeat();
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: widget.colors,
        ),
      ),
      child: Stack(
        children: [
          Positioned.fill(
            child: IgnorePointer(
              child: AnimatedBuilder(
                animation: _c,
                builder: (context, _) => LayoutBuilder(
                  builder: (context, box) => Stack(
                    children: [
                      for (final f in _floaters) _place(f, box, _c.value),
                    ],
                  ),
                ),
              ),
            ),
          ),
          widget.child,
        ],
      ),
    );
  }

  Widget _place(_Floater f, BoxConstraints box, double t) {
    final p = (f.phase + t * f.speed) % 1.0;
    final y = box.maxHeight * (1.1 - p * 1.25);
    final x =
        box.maxWidth * (f.x + math.sin((p + f.phase) * math.pi * 4) * f.sway);
    return Positioned(
      left: x,
      top: y,
      child: Opacity(
        opacity: 0.28,
        child: Transform.rotate(
          angle: math.sin(p * math.pi * 2) * 0.4,
          child: Text(f.emoji, style: TextStyle(fontSize: f.size)),
        ),
      ),
    );
  }
}

class _Floater {
  _Floater({
    required this.emoji,
    required this.x,
    required this.phase,
    required this.size,
    required this.sway,
    required this.speed,
  });
  final String emoji;
  final double x;
  final double phase;
  final double size;
  final double sway;
  final double speed;
}
