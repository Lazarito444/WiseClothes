import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:wiseclothes/main.dart';

/// Smoke test: with no stored session the app shows the sign-in screen.
void main() {
  testWidgets('shows sign-in when signed out', (WidgetTester tester) async {
    SharedPreferences.setMockInitialValues(<String, Object>{});
    await tester.pumpWidget(const WiseClothesApp());
    await tester.pump(const Duration(milliseconds: 300));
    await tester.pump(const Duration(milliseconds: 300));

    expect(find.text('WiseClothes'), findsWidgets);
    expect(find.byType(TextField), findsWidgets);
    expect(find.text('Sign in'), findsWidgets);
  });
}
