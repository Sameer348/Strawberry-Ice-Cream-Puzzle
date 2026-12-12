import 'package:flutter/material.dart';

import '../../core/audio/audio_service.dart';

/// Large, rounded, squishy button for small fingers. Plays a click sound
/// and ignores rapid double taps (prevents accidental double navigation).
class CandyButton extends StatefulWidget {
  const CandyButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.emoji,
    this.color = const Color(0xFFFF6F91),
    this.textColor = Colors.white,
    this.height = 72,
    this.width,
    this.fontSize = 24,
  });

  final String label;
  final String? emoji;
  final VoidCallback? onPressed;
  final Color color;
  final Color textColor;
  final double height;
  final double? width;
  final double fontSize;

  @override
  State<CandyButton> createState() => _CandyButtonState();
}

class _CandyButtonState extends State<CandyButton> {
  bool _down = false;
  DateTime _lastTap = DateTime.fromMillisecondsSinceEpoch(0);

  void _tap() {
    final now = DateTime.now();
    if (now.difference(_lastTap) < const Duration(milliseconds: 450)) return;
    _lastTap = now;
    AudioService.instance.playSfx(Sfx.click);
    widget.onPressed?.call();
  }

  @override
  Widget build(BuildContext context) {
    final enabled = widget.onPressed != null;
    final base = enabled ? widget.color : Colors.grey.shade400;
    final shade = HSLColor.fromColor(base)
        .withLightness((HSLColor.fromColor(base).lightness - 0.15).clamp(0, 1))
        .toColor();
    return Semantics(
      button: true,
      enabled: enabled,
      label: widget.label,
      child: GestureDetector(
        onTapDown: enabled ? (_) => setState(() => _down = true) : null,
        onTapCancel: () => setState(() => _down = false),
        onTapUp: enabled
            ? (_) {
                setState(() => _down = false);
                _tap();
              }
            : null,
        child: AnimatedScale(
          scale: _down ? 0.94 : 1,
          duration: const Duration(milliseconds: 90),
          child: Container(
            height: widget.height,
            width: widget.width,
            padding: const EdgeInsets.symmetric(horizontal: 24),
            decoration: BoxDecoration(
              color: base,
              borderRadius: BorderRadius.circular(widget.height / 2),
              border: Border(bottom: BorderSide(color: shade, width: 6)),
              boxShadow: [
                BoxShadow(
                  color: shade.withValues(alpha: 0.35),
                  blurRadius: 14,
                  offset: const Offset(0, 6),
                ),
              ],
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                if (widget.emoji != null) ...[
                  Text(
                    widget.emoji!,
                    style: TextStyle(fontSize: widget.fontSize + 4),
                  ),
                  const SizedBox(width: 10),
                ],
                Flexible(
                  child: Text(
                    widget.label,
                    overflow: TextOverflow.ellipsis,
                    style: TextStyle(
                      color: widget.textColor,
                      fontSize: widget.fontSize,
                      fontWeight: FontWeight.w900,
                      letterSpacing: 0.5,
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

/// Round icon button with the same squishy feel (back, settings, pause).
class CandyIconButton extends StatelessWidget {
  const CandyIconButton({
    super.key,
    required this.icon,
    required this.onPressed,
    required this.tooltip,
    this.color = Colors.white,
    this.iconColor = const Color(0xFFE84A72),
    this.size = 60,
  });

  final IconData icon;
  final VoidCallback onPressed;
  final String tooltip;
  final Color color;
  final Color iconColor;
  final double size;

  @override
  Widget build(BuildContext context) {
    return Tooltip(
      message: tooltip,
      child: Material(
        color: color,
        shape: const CircleBorder(),
        elevation: 4,
        child: InkWell(
          customBorder: const CircleBorder(),
          onTap: () {
            AudioService.instance.playSfx(Sfx.click);
            onPressed();
          },
          child: SizedBox(
            width: size,
            height: size,
            child: Icon(icon, color: iconColor, size: size * 0.55),
          ),
        ),
      ),
    );
  }
}
