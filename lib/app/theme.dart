import 'package:flutter/material.dart';

/// Pastel brand palette.
class AppColors {
  const AppColors._();
  static const strawberry = Color(0xFFFF6F91);
  static const strawberryDeep = Color(0xFFE84A72);
  static const cream = Color(0xFFFFF8EE);
  static const mint = Color(0xFF9FE6C8);
  static const sky = Color(0xFF8FD3FF);
  static const peach = Color(0xFFFFC7A1);
  static const cocoa = Color(0xFF5B3A35);
}

ThemeData buildAppTheme() {
  final scheme = ColorScheme.fromSeed(
    seedColor: AppColors.strawberry,
    primary: AppColors.strawberry,
    secondary: AppColors.mint,
    tertiary: AppColors.sky,
    surface: AppColors.cream,
  );
  return ThemeData(
    useMaterial3: true,
    colorScheme: scheme,
    scaffoldBackgroundColor: AppColors.cream,
    textTheme: Typography.blackMountainView.apply(
      bodyColor: AppColors.cocoa,
      displayColor: AppColors.cocoa,
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        minimumSize: const Size(200, 64),
        textStyle: const TextStyle(fontSize: 22, fontWeight: FontWeight.w800),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(32)),
        elevation: 4,
      ),
    ),
  );
}
