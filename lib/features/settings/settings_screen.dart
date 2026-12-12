import 'package:flutter/material.dart';

import '../../app/app_scope.dart';
import '../../app/theme.dart';
import '../../core/audio/audio_service.dart';
import '../../core/constants/app_config.dart';
import '../../shared/widgets/candy_button.dart';
import '../../shared/widgets/common.dart';

/// Music / sound toggles, progress reset (behind a grown-up check) and a
/// plain-language privacy note. No external links.
class SettingsScreen extends StatelessWidget {
  const SettingsScreen({super.key});

  Future<void> _reset(BuildContext context) async {
    final scope = AppScope.of(context);
    final ok = await showCandyConfirm(
      context,
      title: 'Start over?',
      message: 'All stars, recipes and rewards will be cleared.',
      yes: 'Clear',
      no: 'Keep',
      emoji: '🧹',
    );
    if (!ok || !context.mounted) return;
    await scope.progress.resetProgress();
    if (context.mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Progress cleared', style: TextStyle(fontSize: 18)),
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final scope = AppScope.of(context);
    return SweetPage(
      title: 'Settings',
      child: ListenableBuilder(
        listenable: scope.progress,
        builder: (context, _) {
          final p = scope.progress.progress;
          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              _ToggleCard(
                key: const Key('musicSwitch'),
                emoji: '🎵',
                label: 'Music',
                value: p.musicEnabled,
                onChanged: (on) {
                  scope.progress.setMusic(on);
                  AudioService.instance.setMusicEnabled(on);
                  scope.game.setMusicEnabled(on);
                },
              ),
              const SizedBox(height: 12),
              _ToggleCard(
                key: const Key('soundSwitch'),
                emoji: '🔔',
                label: 'Sound effects',
                value: p.soundEnabled,
                onChanged: (on) {
                  scope.progress.setSound(on);
                  AudioService.instance.setSoundEnabled(on);
                  scope.game.setSoundEnabled(on);
                },
              ),
              const SizedBox(height: 24),
              const CandyCard(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      '🔒  Your privacy',
                      style: TextStyle(
                        fontSize: 20,
                        fontWeight: FontWeight.w900,
                      ),
                    ),
                    SizedBox(height: 8),
                    Text(
                      '${AppConfig.appTitle} works fully offline. It has no '
                      'ads, no accounts and no tracking. Your stars and '
                      'rewards are saved only on this device and never sent '
                      'anywhere.',
                      style: TextStyle(fontSize: 16, height: 1.35),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 24),
              _GrownUpGate(
                child: CandyButton(
                  key: const Key('resetButton'),
                  label: 'Reset progress',
                  emoji: '🧹',
                  color: AppColors.peach,
                  textColor: AppColors.cocoa,
                  fontSize: 20,
                  onPressed: () => _reset(context),
                ),
              ),
              const SizedBox(height: 24),
              const Center(
                child: Text(
                  'Version 1.0.0',
                  style: TextStyle(color: Colors.black45),
                ),
              ),
            ],
          );
        },
      ),
    );
  }
}

class _ToggleCard extends StatelessWidget {
  const _ToggleCard({
    super.key,
    required this.emoji,
    required this.label,
    required this.value,
    required this.onChanged,
  });

  final String emoji;
  final String label;
  final bool value;
  final ValueChanged<bool> onChanged;

  @override
  Widget build(BuildContext context) {
    return CandyCard(
      onTap: () => onChanged(!value),
      child: Row(
        children: [
          Text(emoji, style: const TextStyle(fontSize: 36)),
          const SizedBox(width: 16),
          Expanded(
            child: Text(
              label,
              style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w800),
            ),
          ),
          Transform.scale(
            scale: 1.3,
            child: Switch(value: value, onChanged: onChanged),
          ),
        ],
      ),
    );
  }
}

/// Hides destructive actions behind a long-press so small children do not
/// clear progress by accident.
class _GrownUpGate extends StatefulWidget {
  const _GrownUpGate({required this.child});
  final Widget child;

  @override
  State<_GrownUpGate> createState() => _GrownUpGateState();
}

class _GrownUpGateState extends State<_GrownUpGate> {
  bool _open = false;

  @override
  Widget build(BuildContext context) {
    if (_open) return widget.child;
    return GestureDetector(
      key: const Key('grownUpGate'),
      onLongPress: () => setState(() => _open = true),
      child: const CandyCard(
        color: Colors.white70,
        child: Row(
          children: [
            Text('🧑‍🍳', style: TextStyle(fontSize: 32)),
            SizedBox(width: 12),
            Expanded(
              child: Text(
                'Grown-ups: press and hold here for more options',
                style: TextStyle(fontSize: 16),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
