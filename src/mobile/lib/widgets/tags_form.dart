import 'package:material_ui/material_ui.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';

/// Garment categories offered in the tag editor.
const List<String> kCategories = <String>[
  'Top',
  'Bottom',
  'Layer',
  'Outerwear',
  'Footwear',
  'Dress',
  'Accessory',
];

/// Colors offered in the tag editor.
const List<String> kColors = <String>[
  'Unknown',
  'Black',
  'White',
  'Gray',
  'Brown',
  'Beige',
  'Red',
  'Orange',
  'Yellow',
  'Green',
  'Blue',
  'Navy',
  'Purple',
  'Pink',
  'Multicolor',
];

/// Patterns offered in the tag editor.
const List<String> kPatterns = <String>[
  'Unknown',
  'Solid',
  'Striped',
  'Checkered',
  'Floral',
  'Graphic',
  'PolkaDot',
  'Animal',
  'Abstract',
];

/// Seasons offered in the tag editor.
const List<String> kSeasons = <String>[
  'Spring',
  'Summer',
  'Autumn',
  'Winter',
  'AllSeason',
];

/// Occasions offered in the tag editor.
const List<String> kOccasions = <String>[
  'Casual',
  'Work',
  'Formal',
  'Sport',
  'Evening',
  'Beach',
  'Home',
  'Travel',
];

/// Fits offered in the tag editor.
const List<String> kFits = <String>[
  'Unknown',
  'Regular',
  'Slim',
  'Relaxed',
  'Oversized',
  'Tailored',
];

/// Size systems offered in the tag editor.
const List<String> kSizeSystems = <String>[
  'US',
  'MX',
  'BR',
  'EU',
  'UK',
  'International',
];

/// Fast confirm/correct tag editor shown after a scan (AI suggestions
/// prefilled) and for manual entries. Returns the tag payload via
/// [showTagsDialog], or null when cancelled.
class TagsForm extends StatefulWidget {
  /// Creates the tag editor.
  const TagsForm({
    required this.strings,
    this.initial,
    this.defaultSizeSystem = 'US',
    super.key,
  });

  /// Localization bundle.
  final AppStrings strings;

  /// Item whose tags prefill the form (scan suggestions), if any.
  final ClosetItem? initial;

  /// Default size system for manual entries.
  final String defaultSizeSystem;

  @override
  State<TagsForm> createState() => _TagsFormState();
}

class _TagsFormState extends State<TagsForm> {
  late String _category;
  late String _color;
  late String _pattern;
  late String _season;
  late String _fit;
  late String _sizeSystem;
  final TextEditingController _sizeLabel = TextEditingController();
  final TextEditingController _brand = TextEditingController();
  final TextEditingController _notes = TextEditingController();
  final Set<String> _occasions = <String>{'Casual'};

  @override
  void initState() {
    super.initState();
    final ClosetItem? item = widget.initial;
    _category = item?.category ?? 'Top';
    _color = item?.color ?? 'Unknown';
    _pattern = item?.pattern ?? 'Unknown';
    _season = item?.season ?? 'AllSeason';
    _fit = item?.fit ?? 'Unknown';
    _sizeSystem = item?.sizeSystem ?? widget.defaultSizeSystem;
    _sizeLabel.text = item?.sizeLabel ?? '';
    _brand.text = item?.brand ?? '';
    if (item != null && item.occasions.isNotEmpty) {
      _occasions
        ..clear()
        ..addAll(item.occasions);
    }
  }

  @override
  void dispose() {
    _sizeLabel.dispose();
    _brand.dispose();
    _notes.dispose();
    super.dispose();
  }

  DropdownButtonFormField<String> _dropdown(
    String value,
    List<String> options,
    ValueChanged<String> onChanged,
  ) {
    return DropdownButtonFormField<String>(
      initialValue: value,
      decoration: const InputDecoration(isDense: true),
      items: options
          .map(
            (String option) => DropdownMenuItem<String>(
              value: option,
              child: Text(widget.strings.code(option)),
            ),
          )
          .toList(growable: false),
      onChanged: (String? next) {
        if (next != null) {
          onChanged(next);
        }
      },
    );
  }

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: <Widget>[
          _dropdown(_category, kCategories, (String v) {
            setState(() => _category = v);
          }),
          _dropdown(_color, kColors, (String v) {
            setState(() => _color = v);
          }),
          _dropdown(_pattern, kPatterns, (String v) {
            setState(() => _pattern = v);
          }),
          _dropdown(_season, kSeasons, (String v) {
            setState(() => _season = v);
          }),
          _dropdown(_fit, kFits, (String v) {
            setState(() => _fit = v);
          }),
          Wrap(
            spacing: 8,
            children: kOccasions.map((String occasion) {
              return FilterChip(
                label: Text(widget.strings.code(occasion)),
                selected: _occasions.contains(occasion),
                onSelected: (bool selected) {
                  setState(() {
                    if (selected) {
                      _occasions.add(occasion);
                    } else {
                      _occasions.remove(occasion);
                    }
                  });
                },
              );
            }).toList(growable: false),
          ),
          TextField(
            controller: _sizeLabel,
            decoration: const InputDecoration(
              labelText: 'Size',
              hintText: 'M / 32',
            ),
          ),
          _dropdown(_sizeSystem, kSizeSystems, (String v) {
            setState(() => _sizeSystem = v);
          }),
          TextField(
            controller: _brand,
            decoration: const InputDecoration(labelText: 'Brand'),
          ),
          TextField(
            controller: _notes,
            decoration: const InputDecoration(labelText: 'Notes'),
          ),
          const SizedBox(height: 12),
          Row(
            mainAxisAlignment: MainAxisAlignment.end,
            children: <Widget>[
              TextButton(
                onPressed: () => Navigator.of(context).pop(),
                child: Text(widget.strings.t('cancel')),
              ),
              FilledButton(
                onPressed: _submit,
                child: Text(widget.strings.t('save')),
              ),
            ],
          ),
        ],
      ),
    );
  }

  void _submit() {
    final Set<String> occasions = _occasions.isEmpty
        ? <String>{'Casual'}
        : _occasions;
    Navigator.of(context).pop(<String, Object?>{
      'category': _category,
      'color': _color,
      'pattern': _pattern,
      'season': _season,
      'occasions': occasions.toList(growable: false),
      'fit': _fit,
      'sizeLabel': _sizeLabel.text.trim().isEmpty
          ? null
          : _sizeLabel.text.trim(),
      'sizeSystem': _sizeSystem,
      'brand': _brand.text.trim().isEmpty ? null : _brand.text.trim(),
      'notes': _notes.text.trim().isEmpty ? null : _notes.text.trim(),
    });
  }
}

/// Shows the tag editor dialog and returns the tag payload, if confirmed.
Future<Map<String, Object?>?> showTagsDialog(
  BuildContext context,
  AppStrings strings, {
  ClosetItem? initial,
  String defaultSizeSystem = 'US',
}) {
  return showDialog<Map<String, Object?>?>(
    context: context,
    builder: (BuildContext context) => AlertDialog(
      title: Text(strings.t('confirmTags')),
      content: SizedBox(
        width: 360,
        child: TagsForm(
          strings: strings,
          initial: initial,
          defaultSizeSystem: defaultSizeSystem,
        ),
      ),
    ),
  );
}
