import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../../app/app_scope.dart';
import '../../app/routes.dart';
import '../../app/theme.dart';
import '../../core/audio/audio_service.dart';
import '../../core/constants/app_config.dart';
import '../../core/progression/progression.dart';
import '../../shared/widgets/candy_button.dart';
import '../../shared/widgets/common.dart';
import '../../shared/widgets/sweet_background.dart';

/// Main menu: animated background, logo, Play (continues the next level),
/// Game Modes, Recipes, Rewards, Settings and a quick sound toggle.
class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  @override
  void initState() {
    super.initState();
    AudioService.instance.setMenuMusicActive(true);
  }

  Future<void> _confirmExit() async {
    final quit = await showCandyConfirm(
      context,
      title: 'Leave the shop?',
      message: 'Your treats are saved. See you soon!',
      yes: 'Exit',
      no: 'Stay',
      emoji: '👋',
    );
    if (quit) await SystemNavigator.pop();
  }

  @override
  Widget build(BuildContext context) {
    final scope = AppScope.of(context);
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) _confirmExit();
      },
      child: Scaffold(
        body: SweetBackground(
          child: SafeArea(
            child: ListenableBuilder(
              listenable: scope.progress,
              builder: (context, _) {
                final p = scope.progress.progress;
                final next = Progression.nextLevel(p);
                final soundOn = p.musicEnabled || p.soundEnabled;
                return Stack(
                  children: [
                    Center(
                      child: SingleChildScrollView(
                        padding: const EdgeInsets.fromLTRB(24, 96, 24, 24),
                        child: ConstrainedBox(
                          constraints: const BoxConstraints(maxWidth: 440),
                          child: Column(
                            children: [
                              const _Logo(),
                              const SizedBox(height: 28),
                              CandyButton(
                                key: const Key('playButton'),
                                label: 'Play',
                                emoji: '▶️',
                                width: double.infinity,
                                height: 88,
                                fontSize: 34,
                                onPressed: () => Navigator.of(context)
                                    .pushNamed(
                                      Routes.game,
                                      arguments: GameRouteArgs(
                                        next.mode,
                                        next.number,
                                      ),
                                    ),
                              ),
                              const SizedBox(height: 8),
                              Text(
                                'Next: ${next.title}',
                                style: const TextStyle(fontSize: 16),
                              ),
                              const SizedBox(height: 18),
                              CandyButton(
                                key: const Key('modesButton'),
                                label: 'Game Modes',
                                emoji: '🎪',
                                width: double.infinity,
                                color: AppColors.sky,
                                onPressed: () =>
                                    Navigator.of(context)
                                        .pushNamed(Routes.modes),
                              ),
                              const SizedBox(height: 16),
                              Row(
                                children: [
                                  Expanded(
                                    child: CandyButton(
                                      key: const Key('recipesButton'),
                                      label: 'Recipes',
                                      emoji: '📖',
                                      color: AppColors.peach,
                                      textColor: AppColors.cocoa,
                                      fontSize: 20,
                                      onPressed: () =>
                                          Navigator.of(context)
                                              .pushNamed(Routes.recipes),
                                    ),
                                  ),
                                  const SizedBox(width: 12),
                                  Expanded(
                                    child: CandyButton(
                                      key: const Key('rewardsButton'),
                                      label: 'Rewards',
                                      emoji: '🎁',
                                      color: AppColors.mint,
                                      textColor: AppColors.cocoa,
                                      fontSize: 20,
                                      onPressed: () =>
                                          Navigator.of(context)
                                              .pushNamed(Routes.rewards),
                                    ),
                                  ),
                                ],
                              ),
                            ],
                          ),
                        ),
                      ),
                    ),
                    Align(
                      alignment: Alignment.topRight,
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            CandyIconButton(
                              key: const Key('soundToggle'),
                              icon: soundOn
                                  ? Icons.volume_up_rounded
                                  : Icons.volume_off_rounded,
                              tooltip: soundOn ? 'Sound off' : 'Sound on',
                              onPressed: () {
                                final on = !soundOn;
                                scope.progress.setMusic(on);
                                scope.progress.setSound(on);
                                AudioService.instance
                                  ..setMusicEnabled(on)
                                  ..setSoundEnabled(on);
                                scope.game
                                  ..setMusicEnabled(on)
                                  ..setSoundEnabled(on);
                              },
                            ),
                            const SizedBox(width: 12),
                            CandyIconButton(
                              key: const Key('settingsButton'),
                              icon: Icons.settings_rounded,
                              tooltip: 'Settings',
                              onPressed: () =>
                                  Navigator.of(context)
                                      .pushNamed(Routes.settings),
                            ),
                          ],
                        ),
                      ),
                    ),
                    Align(
                      alignment: Alignment.topLeft,
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: CandyCard(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 16,
                            vertical: 10,
                          ),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              const Icon(
                                Icons.star_rounded,
                                color: Color(0xFFFFC233),
                                size: 32,
                              ),
                              const SizedBox(width: 6),
                              Text(
                                '${p.totalStars}',
                                key: const Key('totalStars'),
                                style: const TextStyle(
                                  fontSize: 24,
                                  fontWeight: FontWeight.w900,
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                    ),
                  ],
                );
              },
            ),
          ),
        ),
      ),
    );
  }
}

/// Original logo: a bobbing cone with a strawberry scoop and the title in
/// a two-tone, outlined candy style.
class _Logo extends StatefulWidget {
  const _Logo();

  @override
  State<_Logo> createState() => _LogoState();
}

class _LogoState extends State<_Logo> with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(seconds: 3),
  )..repeat();

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AnimatedBuilder(
      animation: _c,
      builder: (context, child) {
        final t = _c.value * math.pi * 2;
        return Transform.translate(
          offset: Offset(0, math.sin(t) * 6),
          child: Transform.rotate(angle: math.sin(t) * 0.03, child: child),
        );
      },
      child: Column(
        children: [
          const Text('🍓', style: TextStyle(fontSize: 54)),
          Transform.translate(
            offset: const Offset(0, -14),
            child: const Text('🍦', style: TextStyle(fontSize: 76)),
          ),
          _OutlinedTitle(AppConfig.appTitle),
        ],
      ),
    );
  }
}

class _OutlinedTitle extends StatelessWidget {
  const _OutlinedTitle(this.text);
  final String text;

  @override
  Widget build(BuildContext context) {
    const style = TextStyle(
      fontSize: 38,
      height: 1.05,
      fontWeight: FontWeight.w900,
      letterSpacing: 0.5,
    );
    return Stack(
      children: [
        Text(
          text,
          textAlign: TextAlign.center,
          style: style.copyWith(
            foreground: Paint()
              ..style = PaintingStyle.stroke
              ..strokeWidth = 8
              ..strokeJoin = StrokeJoin.round
              ..color = Colors.white,
          ),
        ),
        Text(
          text,
          textAlign: TextAlign.center,
          style: style.copyWith(
            color: AppColors.strawberryDeep,
            shadows: const [
              Shadow(color: Color(0x55E84A72), offset: Offset(0, 4)),
            ],
          ),
        ),
      ],
    );
  }
}
