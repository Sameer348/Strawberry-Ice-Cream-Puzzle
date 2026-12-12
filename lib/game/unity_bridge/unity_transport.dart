import 'package:flutter_embed_unity/flutter_embed_unity.dart' as embed;

/// Thin seam over the native plugin so the controller can be unit tested
/// with a fake transport.
abstract class UnityTransport {
  void send(String gameObject, String method, String data);
  void pause();
  void resume();
}

class EmbedUnityTransport implements UnityTransport {
  const EmbedUnityTransport();

  @override
  void send(String gameObject, String method, String data) =>
      embed.sendToUnity(gameObject, method, data);

  @override
  void pause() => embed.pauseUnity();

  @override
  void resume() => embed.resumeUnity();
}
