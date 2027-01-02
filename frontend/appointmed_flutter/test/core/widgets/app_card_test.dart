import 'package:appointmed_flutter/app/theme/app_theme.dart';
import 'package:appointmed_flutter/core/widgets/app_card.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  testWidgets('tappable card shows a focus ring and activates with Enter', (
    tester,
  ) async {
    var tapped = false;
    final startNode = FocusNode();
    addTearDown(startNode.dispose);
    await tester.pumpWidget(
      MaterialApp(
        theme: AppTheme.light(),
        home: Scaffold(
          body: Column(
            children: [
              TextButton(
                focusNode: startNode,
                onPressed: () {},
                child: const Text('Start'),
              ),
              AppCard(
                onTap: () => tapped = true,
                child: const Text('Card action'),
              ),
            ],
          ),
        ),
      ),
    );

    startNode.requestFocus();
    await tester.pump();
    await tester.sendKeyEvent(LogicalKeyboardKey.tab);
    await tester.pumpAndSettle();

    final cardFinder = find.byType(AppCard);
    final ink = tester.widget<Ink>(
      find.descendant(of: cardFinder, matching: find.byType(Ink)),
    );
    final decoration = ink.decoration! as BoxDecoration;
    final border = decoration.border! as Border;
    final theme = Theme.of(tester.element(cardFinder));
    expect(border.top.color, theme.colorScheme.primary);
    expect(border.top.width, 2);

    await tester.sendKeyEvent(LogicalKeyboardKey.enter);
    await tester.pumpAndSettle();
    expect(tapped, isTrue);
  });
}
