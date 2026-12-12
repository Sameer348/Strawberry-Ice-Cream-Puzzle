import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_embed_unity/flutter_embed_unity.dart';

import '../../app/app_scope.dart';
import '../../app/routes.dart';
import '../../app/theme.dart';
import '../../core/audio/audio_service.dart';
import '../../core/progression/progression.dart';
import '../../core/storage/progress_controller.dart';
import '../../game/game_controller.dart';
import '../../game/game_events.dart';
import '../../shared/models/content_catalog.dart';
import '../../shared/widgets/candy_button.dart';
import '../../shared/widgets/common.dart';

/// Hosts the embedded Unity scene for one level, with a Flutter HUD:
/// title, step progress, the current instruction, big option buttons,
/// pause menu, and friendly loading / error states.
class UnityGameScreen extends StatefulWidget {
  const UnityGameScreen({
    super.key,
    required this.mode,
    required this.level,
    this.embedBuilder,
  });

  final GameMode mode;
  final int level;

  /// Test seam: replaces the native Unity view in widget tests.
  final Widget Function(void Function(String) onMessage)? embedBuilder;

  @override
  State<UnityGameScreen> createState() => _UnityGameScreenState();
}

class _UnityGameScreenState extends State<UnityGameScreen>
    with WidgetsBindingObserver {
  late GameController _game;
  late ProgressController _progress;
  StreamSubscription<UnityEvent>? _sub;
  bool _started = false;
  bool _finishing = false;
  UnityEvent? _step;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    AudioService.instance.setMenuMusicActive(false);
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (_started) return;
    _started = true;
    final scope = AppScope.of(context);
    _game = scope.game;
    _progress = scope.progress;
    _sub = _game.events.listen(_onEvent);
    _game.attach();
    final p = _progress.progress;
    _game.setMusicEnabled(p.musicEnabled);
    _game.setSoundEnabled(p.soundEnabled);
    _game.resume();
    _game.startLevel(
      widget.mode,
      widget.level,
      ownedItems: [
        for (final i in ContentCatalog.items)
          if (Progression.ownsItem(p, i.id)) i.id,
      ],
    );
  }

  Future<void> _onEvent(UnityEvent e) async {
    switch (e.type) {
      case UnityEventType.stepChanged:
        setState(() => _step = e);
      case UnityEventType.levelCompleted:
        // Ignore stale events from a previous level.
        if (e.gameMode != widget.mode || e.level != widget.level) return;
        if (_finishing) return;
        _finishing = true;
        final outcome = await _progress.completeLevel(
          widget.mode,
          widget.level,
          e.stars!,
        );
        if (!mounted) return;
        await Navigator.of(context)
            .pushReplacementNamed(Routes.complete, arguments: outcome);
      default:
        break;
    }
  }

  void _choose(StepOption o) {
    AudioService.instance.playSfx(Sfx.pop);
    _game.chooseOption(o.id);
  }

  Future<void> _leave() async {
    _game.pause();
    if (mounted) Navigator.of(context).maybePop();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.paused ||
        state == AppLifecycleState.inactive ||
        state == AppLifecycleState.hidden) {
      _game.pause();
      AudioService.instance.onAppPaused();
    } else if (state == AppLifecycleState.resumed) {
      // Stay paused: the child chooses Resume on the pause card.
      AudioService.instance.onAppResumed();
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _sub?.cancel();
    AudioService.instance.setMenuMusicActive(true);
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final info = ContentCatalog.mode(widget.mode);
    final level = ContentCatalog.level(widget.mode, widget.level);
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) _game.pause();
      },
      child: Scaffold(
        backgroundColor: AppColors.cream,
        body: ListenableBuilder(
          listenable: _game,
          builder: (context, _) {
            final status = _game.status;
            return Stack(
              children: [
                if (status != UnityStatus.failed)
                  Positioned.fill(
                    child:
                        widget.embedBuilder?.call(_game.handleRawMessage) ??
                        EmbedUnity(onMessageFromUnity: _game.handleRawMessage),
                  ),
                if (status == UnityStatus.ready && !_finishing)
                  _Hud(
                    title: level.title,
                    color: info.color,
                    step: _step,
                    onPause: _game.pause,
                    onChoose: _choose,
                  ),
                if (status == UnityStatus.loading ||
                    status == UnityStatus.notStarted)
                  _LoadingOverlay(info: info, levelTitle: level.title),
                if (status == UnityStatus.failed)
                  _ErrorView(
                    message: _game.lastError ?? '',
                    onRetry: _game.retry,
                    onBack: () => Navigator.of(context).maybePop(),
                  ),
                if (status == UnityStatus.paused)
                  _PauseOverlay(
                    onResume: _game.resume,
                    onRestart: () {
                      _game.resume();
                      setState(() => _step = null);
                      _game.restartLevel();
                    },
                    onHome: _leave,
                  ),
              ],
            );
          },
        ),
      ),
    );
  }
}

class _Hud extends StatelessWidget {
  const _Hud({
    required this.title,
    required this.color,
    required this.step,
    required this.onPause,
    required this.onChoose,
  });

  final String title;
  final Color color;
  final UnityEvent? step;
  final VoidCallback onPause;
  final ValueChanged<StepOption> onChoose;

  @override
  Widget build(BuildContext context) {
    final s = step;
    return SafeArea(
      child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(12, 8, 12, 0),
            child: Row(
              children: [
                Expanded(
                  child: Container(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 16,
                      vertical: 8,
                    ),
                    decoration: BoxDecoration(
                      color: Colors.white.withValues(alpha: 0.92),
                      borderRadius: BorderRadius.circular(24),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          title,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            fontSize: 18,
                            fontWeight: FontWeight.w900,
                          ),
                        ),
                        if (s != null) ...[
                          const SizedBox(height: 6),
                          ClipRRect(
                            borderRadius: BorderRadius.circular(8),
                            child: LinearProgressIndicator(
                              key: const Key('stepProgress'),
                              value: (s.stepIndex! + 1) / s.totalSteps!,
                              minHeight: 10,
                              color: AppColors.strawberry,
                              backgroundColor: color.withValues(alpha: 0.35),
                            ),
                          ),
                        ],
                      ],
                    ),
                  ),
                ),
                const SizedBox(width: 10),
                CandyIconButton(
                  key: const Key('pauseButton'),
                  icon: Icons.pause_rounded,
                  tooltip: 'Pause',
                  onPressed: onPause,
                ),
              ],
            ),
          ),
          if (s != null)
            Padding(
              padding: const EdgeInsets.all(12),
              child: AnimatedSwitcher(
                duration: const Duration(milliseconds: 300),
                transitionBuilder: (c, a) => ScaleTransition(
                  scale: CurvedAnimation(parent: a, curve: Curves.easeOutBack),
                  child: c,
                ),
                child: Container(
                  key: ValueKey(s.eventId),
                  padding: const EdgeInsets.symmetric(
                    horizontal: 18,
                    vertical: 10,
                  ),
                  decoration: BoxDecoration(
                    color: AppColors.strawberry,
                    borderRadius: BorderRadius.circular(22),
                    boxShadow: const [
                      BoxShadow(color: Colors.black26, blurRadius: 8),
                    ],
                  ),
                  child: Text(
                    s.prompt!,
                    key: const Key('stepPrompt'),
                    textAlign: TextAlign.center,
                    style: const TextStyle(
                      color: Colors.white,
                      fontSize: 22,
                      fontWeight: FontWeight.w900,
                    ),
                  ),
                ),
              ),
            ),
          const Spacer(),
          if (s != null && s.options.isNotEmpty)
            Padding(
              padding: const EdgeInsets.fromLTRB(8, 0, 8, 12),
              child: _OptionBar(
                key: ValueKey('opts_${s.eventId}'),
                options: s.options,
                onChoose: onChoose,
              ),
            ),
        ],
      ),
    );
  }
}

class _OptionBar extends StatelessWidget {
  const _OptionBar({super.key, required this.options, required this.onChoose});
  final List<StepOption> options;
  final ValueChanged<StepOption> onChoose;

  @override
  Widget build(BuildContext context) {
    final doneList = options.where((o) => o.id == 'done').toList();
    final StepOption? done = doneList.isEmpty ? null : doneList.first;
    final choices = [
      for (final o in options)
        if (o.id != 'done') o,
    ];
    // Bigger tiles on tablets, and the bar stays a centred strip instead of
    // stretching across a very wide screen.
    final scale = MediaQuery.sizeOf(context).shortestSide >= 600 ? 1.3 : 1.0;
    return Center(
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 820),
        child: Container(
          padding: const EdgeInsets.all(8),
          decoration: BoxDecoration(
            color: Colors.white.withValues(alpha: 0.9),
            borderRadius: BorderRadius.circular(30),
          ),
          child: SizedBox(
            height: 112 * scale,
            child: Row(
              children: [
                Expanded(
                  child: ListView.separated(
                    scrollDirection: Axis.horizontal,
                    itemCount: choices.length,
                    separatorBuilder: (_, _) => const SizedBox(width: 10),
                    itemBuilder: (context, i) {
                      final o = choices[i];
                      return _OptionTile(
                        key: Key('option_${o.id}'),
                        option: o,
                        scale: scale,
                        onTap: () => onChoose(o),
                      );
                    },
                  ),
                ),
                // "Done" is always visible, never scrolled off the edge.
                if (done != null) ...[
                  const SizedBox(width: 10),
                  _OptionTile(
                    key: Key('option_${done.id}'),
                    option: done,
                    highlight: true,
                    scale: scale,
                    onTap: () => onChoose(done),
                  ),
                ],
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _OptionTile extends StatefulWidget {
  const _OptionTile({
    super.key,
    required this.option,
    required this.onTap,
    this.highlight = false,
    this.scale = 1.0,
  });
  final StepOption option;
  final VoidCallback onTap;
  final bool highlight;
  final double scale;

  @override
  State<_OptionTile> createState() => _OptionTileState();
}

class _OptionTileState extends State<_OptionTile> {
  DateTime _last = DateTime.fromMillisecondsSinceEpoch(0);

  @override
  Widget build(BuildContext context) {
    return Material(
      color: widget.highlight ? AppColors.mint : AppColors.cream,
      borderRadius: BorderRadius.circular(24),
      child: InkWell(
        borderRadius: BorderRadius.circular(24),
        onTap: () {
          final now = DateTime.now();
          if (now.difference(_last) < const Duration(milliseconds: 400)) {
            return;
          }
          _last = now;
          widget.onTap();
        },
        child: SizedBox(
          width: 96 * widget.scale,
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Text(
                widget.option.emoji,
                style: TextStyle(fontSize: 44 * widget.scale),
              ),
              const SizedBox(height: 4),
              Text(
                widget.option.label,
                textAlign: TextAlign.center,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: TextStyle(
                  fontSize: 13 * widget.scale,
                  fontWeight: FontWeight.w800,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _LoadingOverlay extends StatelessWidget {
  const _LoadingOverlay({required this.info, required this.levelTitle});
  final ModeInfo info;
  final String levelTitle;

  @override
  Widget build(BuildContext context) => Container(
    decoration: BoxDecoration(
      gradient: LinearGradient(
        begin: Alignment.topCenter,
        end: Alignment.bottomCenter,
        colors: [info.color, AppColors.cream],
      ),
    ),
    child: Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(info.emoji, style: const TextStyle(fontSize: 88)),
          const SizedBox(height: 12),
          Text(
            levelTitle,
            textAlign: TextAlign.center,
            style: const TextStyle(fontSize: 26, fontWeight: FontWeight.w900),
          ),
          const SizedBox(height: 20),
          const SizedBox(
            width: 56,
            height: 56,
            child: CircularProgressIndicator(strokeWidth: 6),
          ),
          const SizedBox(height: 16),
          const Text('Opening the kitchen…', style: TextStyle(fontSize: 20)),
        ],
      ),
    ),
  );
}

class _PauseOverlay extends StatelessWidget {
  const _PauseOverlay({
    required this.onResume,
    required this.onRestart,
    required this.onHome,
  });

  final VoidCallback onResume;
  final VoidCallback onRestart;
  final VoidCallback onHome;

  @override
  Widget build(BuildContext context) => ColoredBox(
    color: Colors.black54,
    child: Center(
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 360),
        child: CandyCard(
          padding: const EdgeInsets.all(28),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Text('⏸️', style: TextStyle(fontSize: 56)),
              const Text(
                'Paused',
                style: TextStyle(fontSize: 34, fontWeight: FontWeight.w900),
              ),
              const SizedBox(height: 20),
              CandyButton(
                key: const Key('resumeButton'),
                label: 'Resume',
                emoji: '▶️',
                width: double.infinity,
                onPressed: onResume,
              ),
              const SizedBox(height: 12),
              CandyButton(
                key: const Key('restartButton'),
                label: 'Restart',
                emoji: '🔁',
                width: double.infinity,
                color: AppColors.sky,
                onPressed: onRestart,
              ),
              const SizedBox(height: 12),
              CandyButton(
                key: const Key('homeFromPause'),
                label: 'Home',
                emoji: '🏠',
                width: double.infinity,
                color: AppColors.mint,
                textColor: AppColors.cocoa,
                onPressed: onHome,
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class _ErrorView extends StatelessWidget {
  const _ErrorView({
    required this.message,
    required this.onRetry,
    required this.onBack,
  });

  final String message;
  final VoidCallback onRetry;
  final VoidCallback onBack;

  @override
  Widget build(BuildContext context) => Center(
    child: Padding(
      padding: const EdgeInsets.all(32),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          const Text('🙈', style: TextStyle(fontSize: 72)),
          const SizedBox(height: 12),
          const Text(
            'Oops! The kitchen is not ready.',
            textAlign: TextAlign.center,
            style: TextStyle(fontSize: 24, fontWeight: FontWeight.w900),
          ),
          const SizedBox(height: 8),
          Text(message, textAlign: TextAlign.center),
          const SizedBox(height: 24),
          CandyButton(
            key: const Key('retryButton'),
            label: 'Try again',
            onPressed: onRetry,
          ),
          const SizedBox(height: 12),
          CandyButton(
            label: 'Back',
            color: AppColors.mint,
            textColor: AppColors.cocoa,
            onPressed: onBack,
          ),
        ],
      ),
    ),
  );
}
