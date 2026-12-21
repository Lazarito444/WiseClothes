import 'package:flutter_test/flutter_test.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';

/// Model parsing and localization alignment checks.
void main() {
  test('parses a closet item with images', () {
    final ClosetItem item = ClosetItem.fromJson(<String, dynamic>{
      'id': 'item-1',
      'category': 'Top',
      'color': 'Blue',
      'pattern': 'Solid',
      'season': 'AllSeason',
      'occasions': <String>['Casual', 'Work'],
      'fit': 'Regular',
      'sizeLabel': 'M',
      'sizeSystem': 'US',
      'brand': null,
      'notes': null,
      'hasUnconfirmedTags': true,
      'images': <Object?>[
        <String, Object?>{'role': 'thumbnail', 'url': '/api/v1/items/1/images/thumbnail'},
      ],
      'createdAtUtc': '2026-12-21T00:00:00Z',
    });
    expect(item.category, 'Top');
    expect(item.occasions, <String>['Casual', 'Work']);
    expect(item.imageUrl('thumbnail'), '/api/v1/items/1/images/thumbnail');
    expect(item.imageUrl('cutout'), isNull);
  });

  test('locale bundles cover the same keys', () {
    const AppStrings english = AppStrings('en-US');
    const AppStrings spanish = AppStrings('es');
    const AppStrings portuguese = AppStrings('pt-BR');
    const List<String> keys = <String>[
      'appTitle',
      'navCloset',
      'confirmTags',
      'generate',
      'calendarTitle',
      'recreate',
      'profileTitle',
      'premiumActivate',
    ];
    for (final String key in keys) {
      expect(english.t(key), isNot(key));
      expect(spanish.t(key), isNot(key));
      expect(portuguese.t(key), isNot(key));
    }
    expect(english.code('closet_incomplete'),
        contains('closet needs'));
    expect(spanish.code('Top'), isNot('Top'));
  });

  test('normalizes locales', () {
    expect(normalizeLocale('es-MX'), 'es');
    expect(normalizeLocale('pt-BR'), 'pt-BR');
    expect(normalizeLocale('fr-FR'), 'en-US');
    expect(normalizeLocale(null), 'en-US');
  });
}
