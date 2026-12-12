import 'package:audioplayers/audioplayers.dart';
import 'package:flutter/foundation.dart';

/// Menu sound effects played by Flutter. (In-game sounds are played by Unity.)
enum Sfx {
  click('audio/sfx_click.m4a'),
  pop('audio/sfx_pop.m4a'),
  reward('audio/sfx_reward.m4a'),
  star('audio/sfx_star.m4a');

  const Sfx(this.asset);
  final String asset;
}

/// Plays bundled local audio only. Every call is fail-safe: a missing file
/// or a platform audio error is logged and never crashes the app.
class AudioService {
  AudioService._();
  static final AudioService instance = AudioService._();

  static const _menuMusic = 'audio/music_menu.m4a';

  bool _musicEnabled = true;
  bool _soundEnabled = true;
  bool _musicWanted = false;
  bool _initialised = false;

  AudioPlayer? _music;
  final List<AudioPlayer> _sfxPool = [];
  int _next = 0;

  /// Disabled in widget tests, where no platform audio exists.
  @visibleForTesting
  static bool enabled = true;

  Future<void> init({required bool music, required bool sound}) async {
    _musicEnabled = music;
    _soundEnabled = sound;
    if (!enabled || _initialised) return;
    _initialised = true;
    try {
      // Mix politely with other apps; never steal focus for UI blips.
      await AudioPlayer.global.setAudioContext(
        AudioContextConfig(focus: AudioContextConfigFocus.mixWithOthers)
            .build(),
      );
      _music = AudioPlayer(playerId: 'music')..setReleaseMode(ReleaseMode.loop);
      for (var i = 0; i < 4; i++) {
        _sfxPool.add(
          AudioPlayer(playerId: 'sfx$i')
            ..setReleaseMode(ReleaseMode.stop)
            ..setPlayerMode(PlayerMode.lowLatency),
        );
      }
    } catch (e) {
      debugPrint('[AudioService] init failed: $e');
    }
  }

  void setMusicEnabled(bool on) {
    _musicEnabled = on;
    _syncMusic();
  }

  void setSoundEnabled(bool on) => _soundEnabled = on;

  /// Menu music should play on menu screens and stop while Unity is shown.
  void setMenuMusicActive(bool active) {
    _musicWanted = active;
    _syncMusic();
  }

  Future<void> _syncMusic() async {
    final m = _music;
    if (!enabled || m == null) return;
    try {
      if (_musicEnabled && _musicWanted) {
        if (m.state != PlayerState.playing) {
          await m.setVolume(0.45);
          await m.play(AssetSource(_menuMusic));
        }
      } else if (m.state == PlayerState.playing) {
        await m.pause();
      }
    } catch (e) {
      debugPrint('[AudioService] music error: $e');
    }
  }

  void playSfx(Sfx sfx) {
    if (!enabled || !_soundEnabled || _sfxPool.isEmpty) return;
    final p = _sfxPool[_next];
    _next = (_next + 1) % _sfxPool.length;
    p.play(AssetSource(sfx.asset), volume: 0.8).catchError((Object e) {
      debugPrint('[AudioService] sfx error: $e');
    });
  }

  /// Called when the app goes to background / returns.
  void onAppPaused() => _music?.pause().catchError((_) {});
  void onAppResumed() => _syncMusic();
}
