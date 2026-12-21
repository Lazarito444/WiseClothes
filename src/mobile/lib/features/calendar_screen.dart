import 'package:material_ui/material_ui.dart';
import 'package:intl/intl.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';
import 'package:wiseclothes/widgets/outfit_card.dart';

/// In-app calendar of planned/worn outfits (the only calendar in v1;
/// weather is snapshotted onto entries server-side).
class CalendarScreen extends StatefulWidget {
  /// Creates the calendar screen.
  const CalendarScreen({
    required this.api,
    required this.strings,
    super.key,
  });

  /// API client.
  final ApiClient api;

  /// Localization bundle.
  final AppStrings strings;

  @override
  State<CalendarScreen> createState() => _CalendarScreenState();
}

class _CalendarScreenState extends State<CalendarScreen> {
  List<CalendarEntryItem> _entries = <CalendarEntryItem>[];
  List<Outfit> _outfits = <Outfit>[];
  List<WeatherCity> _cities = <WeatherCity>[];
  late DateTime _month;
  late DateTime _selected;
  String? _formOutfitId;
  String _formKind = 'Planned';
  String _formCityId = '';
  String? _error;

  @override
  void initState() {
    super.initState();
    final DateTime now = DateTime.now();
    _month = DateTime(now.year, now.month);
    _selected = DateTime(now.year, now.month, now.day);
    _reload();
    _loadLookups();
  }

  String _msg(Object error) {
    if (error is ApiException) {
      return widget.strings.code(error.code);
    }
    return widget.strings.code('validation_failed');
  }

  String _iso(DateTime date) => DateFormat('yyyy-MM-dd').format(date);

  String _temp(double celsius) {
    final String unit = widget.api.profile?.temperatureUnit ?? 'Fahrenheit';
    return unit == 'Celsius'
        ? '${celsius.round()}°C'
        : '${(celsius * 9 / 5 + 32).round()}°F';
  }

  Future<void> _loadLookups() async {
    try {
      final List<Outfit> outfits = await widget.api.listOutfits();
      final List<WeatherCity> cities = await widget.api.listCities();
      if (!mounted) {
        return;
      }
      setState(() {
        _outfits = outfits;
        _cities = cities;
        _formOutfitId = outfits.isEmpty ? null : outfits.first.id;
        _formCityId = widget.api.profile?.preferredCityId ?? '';
      });
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _reload() async {
    try {
      final DateTime from = DateTime(_month.year, _month.month, 1);
      final DateTime to = DateTime(_month.year, _month.month + 1, 0);
      final List<CalendarEntryItem> entries =
          await widget.api.listCalendar(_iso(from), _iso(to));
      if (!mounted) {
        return;
      }
      setState(() {
        _entries = entries;
        _error = null;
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

  Future<void> _create() async {
    final String? outfitId = _formOutfitId;
    if (outfitId == null) {
      setState(() => _error = widget.strings.code('validation_failed'));
      return;
    }
    try {
      await widget.api.createCalendarEntry(<String, Object?>{
        'outfitId': outfitId,
        'date': _iso(_selected),
        'kind': _formKind,
        'cityId': _formCityId.isEmpty ? null : _formCityId,
      });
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

  Future<void> _markWorn(CalendarEntryItem entry) async {
    try {
      await widget.api.updateCalendarEntry(
        entry.id,
        <String, Object?>{'kind': 'Worn'},
      );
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

  Future<void> _delete(String entryId) async {
    try {
      await widget.api.deleteCalendarEntry(entryId);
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

  List<CalendarEntryItem> _entriesOn(DateTime day) {
    final String iso = _iso(day);
    return _entries
        .where((CalendarEntryItem entry) => entry.date == iso)
        .toList(growable: false);
  }

  @override
  Widget build(BuildContext context) {
    final AppStrings strings = widget.strings;
    final int year = _month.year;
    final int month = _month.month;
    final DateTime first = DateTime(year, month, 1);
    final int leading = (first.weekday + 6) % 7;
    final DateTime start = DateTime(year, month, 1 - leading);
    final List<CalendarEntryItem> selectedEntries = _entriesOn(_selected);

    return ListView(
      padding: const EdgeInsets.all(16),
      children: <Widget>[
        Row(
          children: <Widget>[
            IconButton(
              icon: const Icon(Icons.chevron_left),
              onPressed: () {
                setState(
                  () => _month = DateTime(year, month - 1),
                );
                _reload();
              },
            ),
            Expanded(
              child: Text(
                DateFormat.yMMMM(strings.locale).format(_month),
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.titleMedium,
              ),
            ),
            IconButton(
              icon: const Icon(Icons.chevron_right),
              onPressed: () {
                setState(
                  () => _month = DateTime(year, month + 1),
                );
                _reload();
              },
            ),
          ],
        ),
        GridView.builder(
          shrinkWrap: true,
          physics: const NeverScrollableScrollPhysics(),
          gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
            crossAxisCount: 7,
            mainAxisSpacing: 4,
            crossAxisSpacing: 4,
          ),
          itemCount: 42,
          itemBuilder: (BuildContext context, int index) {
            final DateTime day = DateTime(
              start.year,
              start.month,
              start.day + index,
            );
            final bool inMonth = day.month == month;
            final bool selected = _iso(day) == _iso(_selected);
            final List<CalendarEntryItem> dayEntries = _entriesOn(day);
            return InkWell(
              onTap: () => setState(() => _selected = day),
              child: Container(
                decoration: BoxDecoration(
                  color: selected
                      ? Theme.of(context).colorScheme.primaryContainer
                      : Colors.transparent,
                  borderRadius: BorderRadius.circular(8),
                ),
                padding: const EdgeInsets.all(4),
                child: Column(
                  children: <Widget>[
                    Text(
                      '${day.day}',
                      style: TextStyle(
                        fontWeight: FontWeight.w600,
                        color: inMonth
                            ? null
                            : Theme.of(context).colorScheme.outline,
                      ),
                    ),
                    for (final CalendarEntryItem entry in dayEntries)
                      Text(
                        entry.kind == 'Worn'
                            ? strings.t('worn')
                            : strings.t('planned'),
                        style: Theme.of(context).textTheme.labelSmall,
                        maxLines: 1,
                      ),
                  ],
                ),
              ),
            );
          },
        ),
        if (_error != null)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(
              _error!,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
          ),
        const SizedBox(height: 8),
        Text(
          '${strings.t('planOutfit')} — ${_iso(_selected)}',
          style: Theme.of(context).textTheme.titleMedium,
        ),
        const SizedBox(height: 8),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: <Widget>[
            DropdownButton<String>(
              value: _outfits.any((Outfit o) => o.id == _formOutfitId)
                  ? _formOutfitId
                  : (_outfits.isEmpty ? null : _outfits.first.id),
              hint: Text(strings.t('pickOutfit')),
              items: _outfits
                  .map(
                    (Outfit outfit) => DropdownMenuItem<String>(
                      value: outfit.id,
                      child: Text(
                        outfit.title ?? strings.code(outfit.source),
                        overflow: TextOverflow.ellipsis,
                      ),
                    ),
                  )
                  .toList(growable: false),
              onChanged: (String? next) {
                if (next != null) {
                  setState(() => _formOutfitId = next);
                }
              },
            ),
            DropdownButton<String>(
              value: _formKind,
              items: <String>['Planned', 'Worn']
                  .map(
                    (String kind) => DropdownMenuItem<String>(
                      value: kind,
                      child: Text(strings.code(kind)),
                    ),
                  )
                  .toList(growable: false),
              onChanged: (String? next) {
                if (next != null) {
                  setState(() => _formKind = next);
                }
              },
            ),
            DropdownButton<String>(
              value: _cities.any((WeatherCity c) => c.id == _formCityId)
                  ? _formCityId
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
                  setState(() => _formCityId = next);
                }
              },
            ),
            FilledButton(onPressed: _create, child: Text(strings.t('save'))),
          ],
        ),
        const SizedBox(height: 12),
        for (final CalendarEntryItem entry in selectedEntries)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: <Widget>[
                  Text(
                    '${entry.kind == 'Worn' ? strings.t('worn') : strings.t('planned')}'
                    '${entry.weatherTempMaxC == null ? '' : ' · ${_temp(entry.weatherTempMaxC!)} ${entry.weatherCondition == null ? '' : strings.code(entry.weatherCondition!)}'}',
                  ),
                  OutfitCard(
                    outfit: entry.outfit,
                    strings: strings,
                    api: widget.api,
                    temperatureUnit:
                        widget.api.profile?.temperatureUnit ?? 'Fahrenheit',
                  ),
                  OverflowBar(
                    alignment: MainAxisAlignment.end,
                    spacing: 8,
                    children: <Widget>[
                      if (entry.kind == 'Planned')
                        TextButton(
                          onPressed: () => _markWorn(entry),
                          child: Text(strings.t('worn')),
                        ),
                      TextButton(
                        onPressed: () => _delete(entry.id),
                        child: Text(strings.t('deleteItem')),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}
