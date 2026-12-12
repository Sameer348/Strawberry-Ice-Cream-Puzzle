import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:strawberry_ice_cream/core/storage/progress_store.dart';
import 'package:strawberry_ice_cream/shared/models/game_progress.dart';

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test('fresh install returns defaults with level 1 unlocked', () async {
    SharedPreferences.setMockInitialValues({});
    final p = (await ProgressStore.open()).load();
    expect(p.totalStars, 0);
    expect(p.isLevelUnlocked('strawberry_lab', 1), isTrue);
    expect(p.isLevelUnlocked('strawberry_lab', 2), isFalse);
    expect(p.musicEnabled, isTrue);
  });

  test('save and load round-trip keeps best stars', () async {
    SharedPreferences.setMockInitialValues({});
    final store = await ProgressStore.open();
    var p = const GameProgress()
        .withLevelResult('strawberry_lab', 1, 3)
        .withLevelResult('strawberry_lab', 1, 1)
        .copyWith(musicEnabled: false);
    await store.save(p);
    p = (await ProgressStore.open()).load();
    expect(p.starsFor('strawberry_lab', 1), 3);
    expect(p.isLevelUnlocked('strawberry_lab', 2), isTrue);
    expect(p.musicEnabled, isFalse);
  });

  test('corrupt save resets safely and keeps a backup', () async {
    SharedPreferences.setMockInitialValues({'game_progress_v1': '{broken'});
    final prefs = await SharedPreferences.getInstance();
    final p = ProgressStore(prefs).load();
    expect(p.totalStars, 0);
    expect(prefs.getString('game_progress_v1_corrupt_backup'), '{broken');
    expect(prefs.getString('game_progress_v1'), isNull);
  });

  test('invalid fields fall back individually', () {
    final p = GameProgress.fromJson({
      'levelStars': {'cone_studio:1': 2, 'cone_studio:2': 9, 'x': 'y'},
      'musicEnabled': 'yes',
      'unlockedRecipes': ['mango', 4],
    });
    expect(p.levelStars, {'cone_studio:1': 2});
    expect(p.musicEnabled, isTrue);
    expect(p.unlockedRecipes, {'mango'});
  });
}
