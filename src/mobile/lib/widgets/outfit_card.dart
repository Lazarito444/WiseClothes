import 'package:material_ui/material_ui.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';
import 'package:wiseclothes/widgets/item_image.dart';

/// Presentational outfit card: cutout items, occasion/season/weather
/// chips, optional per-item swap dropdowns, and plan/publish actions.
/// Parents own the API calls.
class OutfitCard extends StatelessWidget {
  /// Creates an outfit card.
  const OutfitCard({
    required this.outfit,
    required this.strings,
    required this.api,
    required this.temperatureUnit,
    this.closetItems = const <ClosetItem>[],
    this.enableSwap = false,
    this.enablePlan = false,
    this.enablePublish = false,
    this.onSwap,
    this.onPlan,
    this.onPublish,
    super.key,
  });

  /// Outfit to render.
  final Outfit outfit;

  /// Localization bundle.
  final AppStrings strings;

  /// API client (image loading).
  final ApiClient api;

  /// Temperature unit preference (Fahrenheit/Celsius).
  final String temperatureUnit;

  /// Caller's closet items (swap candidates).
  final List<ClosetItem> closetItems;

  /// Show per-item swap dropdowns.
  final bool enableSwap;

  /// Show the plan action (date defaults to today; parent picks the date).
  final bool enablePlan;

  /// Show the publish action.
  final bool enablePublish;

  /// Called with (outfitItemId, newItemId) on swap.
  final void Function(String outfitItemId, String newItemId)? onSwap;

  /// Called when planning this outfit.
  final VoidCallback? onPlan;

  /// Called when publishing this outfit.
  final VoidCallback? onPublish;

  String _temp(double celsius) {
    if (temperatureUnit == 'Celsius') {
      return '${celsius.round()}°C';
    }
    return '${(celsius * 9 / 5 + 32).round()}°F';
  }

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        SizedBox(
          height: 118,
          child: ListView.separated(
            scrollDirection: Axis.horizontal,
            itemCount: outfit.items.length,
            separatorBuilder: (BuildContext context, int index) =>
                const SizedBox(width: 8),
            itemBuilder: (BuildContext context, int index) {
              final OutfitItemRef entry = outfit.items[index];
              final List<ClosetItem> candidates = closetItems
                  .where(
                    (ClosetItem item) =>
                        item.category == entry.category &&
                        !item.hasUnconfirmedTags,
                  )
                  .toList(growable: false);
              return SizedBox(
                width: 108,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: <Widget>[
                    Expanded(
                      child: AuthenticatedItemImage(
                        url: entry.thumbnailUrl ?? entry.cutoutUrl,
                        placeholder: strings.code(entry.slot),
                        api: api,
                      ),
                    ),
                    Text(
                      '${strings.code(entry.category)} · ${strings.code(entry.color)}',
                      style: Theme.of(context).textTheme.bodySmall,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    if (enableSwap && candidates.isNotEmpty)
                      DropdownButton<String>(
                        isExpanded: true,
                        hint: Text(strings.t('swap')),
                        items: candidates
                            .map(
                              (ClosetItem item) => DropdownMenuItem<String>(
                                value: item.id,
                                child: Text(
                                  '${strings.code(item.color)} ${item.brand ?? ''}'
                                      .trim(),
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                            )
                            .toList(growable: false),
                        onChanged: (String? next) {
                          if (next != null) {
                            onSwap?.call(entry.outfitItemId, next);
                          }
                        },
                      ),
                  ],
                ),
              );
            },
          ),
        ),
        const SizedBox(height: 8),
        Wrap(
          spacing: 6,
          runSpacing: 4,
          children: <Widget>[
            Chip(label: Text(strings.code(outfit.occasion))),
            Chip(label: Text(strings.code(outfit.season))),
            Chip(label: Text(strings.code(outfit.source))),
            if (outfit.weatherTempMaxC != null)
              Chip(
                label: Text(
                  '${_temp(outfit.weatherTempMaxC!)} ${outfit.weatherCondition == null ? '' : strings.code(outfit.weatherCondition!)}',
                ),
              ),
          ],
        ),
        if (enablePlan || enablePublish)
          OverflowBar(
            alignment: MainAxisAlignment.end,
            spacing: 8,
            children: <Widget>[
              if (enablePlan)
                TextButton(
                  onPressed: onPlan,
                  child: Text(strings.t('plan')),
                ),
              if (enablePublish)
                FilledButton(
                  onPressed: onPublish,
                  child: Text(strings.t('publish')),
                ),
            ],
          ),
      ],
    );
  }
}
