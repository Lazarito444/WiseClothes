import 'package:material_ui/material_ui.dart';
import 'package:intl/intl.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';
import 'package:wiseclothes/widgets/outfit_card.dart';
import 'package:wiseclothes/widgets/tags_form.dart';

/// Outfits: metered generation (weather-aware), free manual builder,
/// swap editing, plan-to-calendar, and publishing.
class OutfitsScreen extends StatefulWidget {
  /// Creates the outfits screen.
  const OutfitsScreen({
    required this.api,
    required this.strings,
    super.key,
  });

  /// API client.
  final ApiClient api;

  /// Localization bundle.
  final AppStrings strings;

  @override
  State<OutfitsScreen> createState() => _OutfitsScreenState();
}

class _OutfitsScreenState extends State<OutfitsScreen> {
  List<Outfit> _outfits = <Outfit>[];
  List<Outfit> _generated = <Outfit>[];
  List<ClosetItem> _closet = <ClosetItem>[];
  List<WeatherCity> _cities = <WeatherCity>[];
  final Set<String> _selected = <String>{};
  String _occasion = 'Casual';
  String _cityId = '';
  int _count = 3;
  DateTime _date = DateTime.now();
  bool _busy = false;
  String? _error;
  String? _message;

  @override
  void initState() {
    super.initState();
    _reload();
  }

  String _msg(Object error) {
    if (error is ApiException) {
      return widget.strings.code(error.code);
    }
    return widget.strings.code('validation_failed');
  }

  String _iso(DateTime date) => DateFormat('yyyy-MM-dd').format(date);

  Future<void> _reload() async {
    try {
      final List<ClosetItem> closet = await widget.api.listItems();
      final List<Outfit> outfits = await widget.api.listOutfits();
      final List<WeatherCity> cities = await widget.api.listCities();
      if (!mounted) {
        return;
      }
      setState(() {
        _closet = closet;
        _outfits = outfits;
        _cities = cities;
        _cityId = widget.api.profile?.preferredCityId ?? '';
      });
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _generate() async {
    setState(() {
      _busy = true;
      _error = null;
      _message = null;
    });
    try {
      final GenerateResult result = await widget.api.generateOutfits(<String, Object?>{
        'occasion': _occasion,
        'date': _iso(_date),
        'cityId': _cityId.isEmpty ? null : _cityId,
        'count': _count,
      });
      if (!mounted) {
        return;
      }
      setState(() => _generated = result.outfits);
      await _reload();
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  Future<void> _createManual() async {
    final List<Map<String, Object?>> items = _closet
        .where((ClosetItem item) => _selected.contains(item.id))
        .map(
          (ClosetItem item) => <String, Object?>{
            'closetItemId': item.id,
            'slot': item.category,
          },
        )
        .toList(growable: false);
    if (items.isEmpty) {
      setState(() => _error = widget.strings.code('validation_failed'));
      return;
    }
    try {
      await widget.api.createOutfit(<String, Object?>{
        'items': items,
        'occasion': _occasion,
        'season': 'AllSeason',
      });
      setState(() => _selected.clear());
      await _reload();
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _swap(Outfit outfit, String outfitItemId, String newItemId) async {
    try {
      final Outfit updated =
          await widget.api.swapOutfitItem(outfit.id, outfitItemId, newItemId);
      if (!mounted) {
        return;
      }
      setState(() {
        _generated = _generated
            .map((Outfit entry) => entry.id == updated.id ? updated : entry)
            .toList(growable: false);
        _outfits = _outfits
            .map((Outfit entry) => entry.id == updated.id ? updated : entry)
            .toList(growable: false);
      });
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _plan(Outfit outfit) async {
    final DateTime? picked = await showDatePicker(
      context: context,
      initialDate: _date,
      firstDate: DateTime.now().subtract(const Duration(days: 365)),
      lastDate: DateTime.now().add(const Duration(days: 365)),
    );
    if (picked == null || !mounted) {
      return;
    }
    setState(() => _date = picked);
    try {
      await widget.api.createCalendarEntry(<String, Object?>{
        'outfitId': outfit.id,
        'date': _iso(picked),
        'kind': 'Planned',
        'cityId': _cityId.isEmpty
            ? widget.api.profile?.preferredCityId
            : _cityId,
      });
      if (mounted) {
        setState(
          () => _message =
              '${widget.strings.t('planned')} · ${_iso(picked)}',
        );
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _publish(Outfit outfit) async {
    final TextEditingController caption = TextEditingController();
    final bool? ok = await showDialog<bool>(
      context: context,
      builder: (BuildContext context) => AlertDialog(
        title: Text(widget.strings.t('publish')),
        content: TextField(
          controller: caption,
          decoration: InputDecoration(
            labelText: widget.strings.t('caption'),
            border: const OutlineInputBorder(),
          ),
        ),
        actions: <Widget>[
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: Text(widget.strings.t('cancel')),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: Text(widget.strings.t('publish')),
          ),
        ],
      ),
    );
    final String text = caption.text;
    caption.dispose();
    if (ok != true || !mounted) {
      return;
    }
    try {
      await widget.api.publishPost(outfit.id, text);
      if (mounted) {
        setState(() => _message = widget.strings.t('publish'));
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Widget _card(Outfit outfit) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: OutfitCard(
          outfit: outfit,
          strings: widget.strings,
          api: widget.api,
          temperatureUnit:
              widget.api.profile?.temperatureUnit ?? 'Fahrenheit',
          closetItems: _closet,
          enableSwap: true,
          enablePlan: true,
          enablePublish: true,
          onSwap: (String outfitItemId, String newItemId) =>
              _swap(outfit, outfitItemId, newItemId),
          onPlan: () => _plan(outfit),
          onPublish: () => _publish(outfit),
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final AppStrings strings = widget.strings;
    return ListView(
      padding: const EdgeInsets.all(16),
      children: <Widget>[
        Text(
          strings.t('generationHint'),
          style: Theme.of(context).textTheme.bodyMedium,
        ),
        const SizedBox(height: 8),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: <Widget>[
            DropdownButton<String>(
              value: _occasion,
              items: kOccasions
                  .map(
                    (String option) => DropdownMenuItem<String>(
                      value: option,
                      child: Text(strings.code(option)),
                    ),
                  )
                  .toList(growable: false),
              onChanged: (String? next) {
                if (next != null) {
                  setState(() => _occasion = next);
                }
              },
            ),
            TextButton.icon(
              onPressed: () async {
                final DateTime? picked = await showDatePicker(
                  context: context,
                  initialDate: _date,
                  firstDate: DateTime.now().subtract(const Duration(days: 365)),
                  lastDate: DateTime.now().add(const Duration(days: 365)),
                );
                if (picked != null && mounted) {
                  setState(() => _date = picked);
                }
              },
              icon: const Icon(Icons.calendar_month),
              label: Text(_iso(_date)),
            ),
            DropdownButton<String>(
              value: _cities.any((WeatherCity c) => c.id == _cityId)
                  ? _cityId
                  : '',
              items: <DropdownMenuItem<String>>[
                DropdownMenuItem<String>(
                  value: '',
                  child: Text(strings.t('noCity')),
                ),
                ..._cities.map(
                  (WeatherCity city) => DropdownMenuItem<String>(
                    value: city.id,
                    child: Text('${city.name}, ${city.countryCode}'),
                  ),
                ),
              ],
              onChanged: (String? next) {
                if (next != null) {
                  setState(() => _cityId = next);
                }
              },
            ),
            DropdownButton<int>(
              value: _count,
              items: const <int>[1, 2, 3, 4, 5]
                  .map(
                    (int n) =>
                        DropdownMenuItem<int>(value: n, child: Text('$n')),
                  )
                  .toList(growable: false),
              onChanged: (int? next) {
                if (next != null) {
                  setState(() => _count = next);
                }
              },
            ),
            FilledButton(
              onPressed: _busy ? null : _generate,
              child: Text(strings.t('generate')),
            ),
          ],
        ),
        if (_busy) const LinearProgressIndicator(),
        if (_error != null)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(
              _error!,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
          ),
        if (_message != null)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(_message!),
          ),
        for (final Outfit outfit in _generated) _card(outfit),
        const SizedBox(height: 16),
        Text(
          strings.t('manualBuilder'),
          style: Theme.of(context).textTheme.titleLarge,
        ),
        Text(strings.t('manualHint')),
        ..._closet.map(
          (ClosetItem item) => CheckboxListTile(
            dense: true,
            title: Text(
              '${strings.code(item.category)} · ${strings.code(item.color)}'
              '${item.hasUnconfirmedTags ? ' (${strings.t('tapToConfirm')})' : ''}',
            ),
            value: _selected.contains(item.id),
            onChanged: (bool? checked) {
              setState(() {
                if (checked ?? false) {
                  _selected.add(item.id);
                } else {
                  _selected.remove(item.id);
                }
              });
            },
          ),
        ),
        FilledButton(
          onPressed: _createManual,
          child: Text(strings.t('createOutfit')),
        ),
        const SizedBox(height: 16),
        Text(
          strings.t('myOutfits'),
          style: Theme.of(context).textTheme.titleLarge,
        ),
        if (_outfits.isEmpty) Text(strings.t('noOutfits')),
        for (final Outfit outfit in _outfits) _card(outfit),
      ],
    );
  }
}
