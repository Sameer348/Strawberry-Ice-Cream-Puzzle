import 'package:flutter/foundation.dart';

import '../../game/game_events.dart';
import '../../shared/models/game_progress.dart';
import '../progression/progression.dart';
import 'progress_store.dart';

/// App-wide progress state, persisted through [ProgressStore].
class ProgressController extends ChangeNotifier {
  ProgressController(this._store) : _progress = _store.load();

  final ProgressStore _store;
  GameProgress _progress;
  GameProgress get progress => _progress;

  /// Records a finished level and unlocks its rewards.
  Future<LevelOutcome> completeLevel(
    GameMode mode,
    int level,
    int stars,
  ) async {
    final (next, outcome) = Progression.applyLevelResult(
      _progress,
      mode,
      level,
      stars,
    );
    await _update(next);
    return outcome;
  }

  Future<void> setMusic(bool on) =>
      _update(_progress.copyWith(musicEnabled: on));

  Future<void> setSound(bool on) =>
      _update(_progress.copyWith(soundEnabled: on));

  /// Clears game progress but keeps audio preferences.
  Future<void> resetProgress() => _update(
    GameProgress(
      musicEnabled: _progress.musicEnabled,
      soundEnabled: _progress.soundEnabled,
    ),
  );

  Future<void> _update(GameProgress next) async {
    _progress = next;
    notifyListeners();
    await _store.save(next);
  }
}
