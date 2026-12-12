/// Central app configuration.
///
/// Change [appTitle] here to rename the game everywhere in the Flutter UI.
/// (Store listing names live in android/app/src/main/AndroidManifest.xml
/// `android:label` and ios/Runner/Info.plist `CFBundleDisplayName`.)
class AppConfig {
  const AppConfig._();

  static const String appTitle = 'Strawberry Ice Cream World';
  static const String appTitleShort = 'Ice Cream World';

  /// How long to wait for Unity to report `gameReady` before showing
  /// a friendly error screen instead of an endless spinner.
  static const Duration unityReadyTimeout = Duration(seconds: 25);

  /// Name of the Unity GameObject that receives all Flutter messages.
  static const String unityBridgeObject = 'FlutterBridge';

  /// Public method on that GameObject (single string parameter).
  static const String unityBridgeMethod = 'OnFlutterMessage';

  /// Protocol version shared with Unity (see docs/EVENT_PROTOCOL.md).
  static const int protocolVersion = 1;
}
