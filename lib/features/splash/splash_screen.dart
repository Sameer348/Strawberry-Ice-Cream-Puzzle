import 'package:flutter/material.dart';

import '../../app/routes.dart';
import '../../app/theme.dart';
import '../../core/constants/app_config.dart';

class SplashScreen extends StatefulWidget {
  const SplashScreen({super.key});

  @override
  State<SplashScreen> createState() => _SplashScreenState();
}

class _SplashScreenState extends State<SplashScreen>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 1400),
  )..forward().whenComplete(_goHome);

  void _goHome() {
    if (mounted) Navigator.of(context).pushReplacementNamed(Routes.home);
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final bounce = CurvedAnimation(parent: _c, curve: Curves.elasticOut);
    return Scaffold(
      backgroundColor: AppColors.strawberry,
      body: Center(
        child: ScaleTransition(
          scale: bounce,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Text('🍓🍦', style: TextStyle(fontSize: 88)),
              const SizedBox(height: 16),
              Text(
                AppConfig.appTitle,
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                  color: Colors.white,
                  fontWeight: FontWeight.w900,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
