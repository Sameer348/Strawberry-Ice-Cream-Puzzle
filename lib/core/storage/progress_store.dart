import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../../shared/models/game_progress.dart';

/// Local-only persistence (SharedPreferences: NSUserDefaults on iOS,
/// a private XML file on Android). Nothing is ever uploaded.
class ProgressStore {
  ProgressStore(this._prefs);

  final SharedPreferences _prefs;

  static const _key = 'game_progress_v1';
  static const _backupKey = 'game_progress_v1_corrupt_backup';

  static Future<ProgressStore> open() async =>
      ProgressStore(await SharedPreferences.getInstance());

  /// Loads progress. A corrupt save is kept aside under [_backupKey] and a
  /// fresh default is returned, so the game always starts.
  GameProgress load() {
    final raw = _prefs.getString(_key);
    if (raw == null) return const GameProgress();
    try {
      final decoded = jsonDecode(raw);
      if (decoded is Map<String, Object?>) {
        return GameProgress.fromJson(decoded);
      }
      throw const FormatException('save is not an object');
    } catch (e) {
      debugPrint('[ProgressStore] corrupt save, resetting: $e');
      _prefs.setString(_backupKey, raw);
      _prefs.remove(_key);
      return const GameProgress();
    }
  }

  Future<void> save(GameProgress progress) =>
      _prefs.setString(_key, jsonEncode(progress.toJson()));
}
