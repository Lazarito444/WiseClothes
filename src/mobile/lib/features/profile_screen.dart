import 'dart:io';
import 'dart:typed_data';

import 'package:material_ui/material_ui.dart';
import 'package:path_provider/path_provider.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';
import 'package:wiseclothes/widgets/tags_form.dart';

/// Common IANA zones suggested in the profile form (any valid id works).
const List<String> kTimeZones = <String>[
  'America/New_York',
  'America/Chicago',
  'America/Denver',
  'America/Los_Angeles',
  'America/Mexico_City',
  'America/Monterrey',
  'America/Sao_Paulo',
  'America/Bogota',
  'America/Lima',
  'America/Santiago',
  'America/Argentina/Buenos_Aires',
  'America/Toronto',
  'America/Vancouver',
  'UTC',
];

/// Profile & preferences: locale, time zone, weather city, units, size
/// system, meters, Premium status, invite codes, and sign-out.
class ProfileScreen extends StatefulWidget {
  /// Creates the profile screen.
  const ProfileScreen({
    required this.api,
    required this.strings,
    required this.onLocaleChanged,
    required this.onSignedOut,
    super.key,
  });

  /// API client.
  final ApiClient api;

  /// Localization bundle.
  final AppStrings strings;

  /// Called when the locale changes so the shell rebuilds.
  final ValueChanged<String> onLocaleChanged;

  /// Called after sign-out.
  final VoidCallback onSignedOut;

  @override
  State<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends State<ProfileScreen> {
  final TextEditingController _displayName = TextEditingController();
  final TextEditingController _timeZone = TextEditingController();
  final TextEditingController _deletePassword = TextEditingController();
  String _locale = 'en-US';
  String _cityId = '';
  String _temperatureUnit = 'Fahrenheit';
  String _sizeSystem = 'US';
  List<WeatherCity> _cities = <WeatherCity>[];
  String? _error;
  String? _message;
  String? _inviteCode;

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _displayName.dispose();
    _timeZone.dispose();
    _deletePassword.dispose();
    super.dispose();
  }

  String _msg(Object error) {
    if (error is ApiException) {
      return widget.strings.code(error.code);
    }
    return widget.strings.code('validation_failed');
  }

  Future<void> _load() async {
    try {
      final UserProfile profile = await widget.api.me();
      final List<WeatherCity> cities = await widget.api.listCities();
      if (!mounted) {
        return;
      }
      setState(() {
        _displayName.text = profile.displayName;
        _timeZone.text = profile.timeZoneId;
        _locale = normalizeLocale(profile.locale);
        _cityId = profile.preferredCityId ?? '';
        _temperatureUnit = profile.temperatureUnit;
        _sizeSystem = profile.defaultSizeSystem;
        _cities = cities;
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

  Future<void> _save() async {
    setState(() {
      _error = null;
      _message = null;
    });
    try {
      final UserProfile updated =
          await widget.api.updateProfile(<String, Object?>{
        'displayName': _displayName.text.trim(),
        'locale': _locale,
        'timeZoneId': _timeZone.text.trim(),
        'preferredCityId': _cityId,
        'temperatureUnit': _temperatureUnit,
        'defaultSizeSystem': _sizeSystem,
      });
      if (!mounted) {
        return;
      }
      setState(() => _message = widget.strings.t('save'));
      widget.onLocaleChanged(normalizeLocale(updated.locale));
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

  Future<void> _goPremium() async {
    setState(() => _error = null);
    try {
      final String url = await widget.api.checkoutPremium();
      final bool opened = await launchUrl(
        Uri.parse(url),
        mode: LaunchMode.externalApplication,
      );
      if (!opened && mounted) {
        setState(
          () => _error = widget.strings.code('validation_failed'),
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

  Future<void> _activatePremium() async {
    setState(() => _error = null);
    try {
      await widget.api.activatePremiumDev();
      if (mounted) {
        setState(() => _load());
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

  Future<void> _createInvite() async {
    setState(() => _error = null);
    try {
      final String code = await widget.api.createInviteCode();
      if (mounted) {
        setState(() => _inviteCode = code);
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

  Future<void> _signOut() async {
    await widget.api.logout();
    if (mounted) {
      widget.onSignedOut();
    }
  }

  @override
  Widget build(BuildContext context) {
    final AppStrings strings = widget.strings;
    final UserProfile? profile = widget.api.profile;
    final MeterSummary? meters = profile?.meters;
    return ListView(
      padding: const EdgeInsets.all(16),
      children: <Widget>[
        if (meters != null)
          Wrap(
            spacing: 6,
            runSpacing: 4,
            children: <Widget>[
              Chip(
                label: Text(
                  '${strings.t('metersScans')}: ${meters.scansUsedThisMonth}/${meters.scansLimitPerMonth}',
                ),
              ),
              Chip(
                label: Text(
                  '${strings.t('metersCloset')}: ${meters.closetItemCount}/${meters.closetLimit}',
                ),
              ),
              if (!meters.isPremium)
                Chip(
                  label: Text(
                    '${strings.t('metersGenerations')}: ${meters.generationsUsedThisWeek}/${meters.generationsLimitThisWeek}',
                  ),
                )
              else
                Chip(label: Text(strings.t('metersPremium'))),
            ],
          ),
        if (meters != null && !meters.isPremium) ...<Widget>[
          const SizedBox(height: 8),
          FilledButton(
            onPressed: _goPremium,
            child: Text(strings.t('goPremium')),
          ),
          const SizedBox(height: 6),
          OutlinedButton(
            onPressed: _activatePremium,
            child: Text(strings.t('premiumActivate')),
          ),
        ],
        if (meters != null && meters.isPremium)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(strings.t('premiumActive')),
          ),
        const SizedBox(height: 12),
        TextField(
          controller: _displayName,
          decoration: InputDecoration(
            labelText: strings.t('displayName'),
            border: const OutlineInputBorder(),
          ),
        ),
        const SizedBox(height: 12),
        DropdownButtonFormField<String>(
          initialValue: _locale,
          decoration: InputDecoration(
            labelText: strings.t('language'),
            border: const OutlineInputBorder(),
          ),
          items: const <String>['en-US', 'es', 'pt-BR']
              .map(
                (String option) => DropdownMenuItem<String>(
                  value: option,
                  child: Text(option),
                ),
              )
              .toList(growable: false),
          onChanged: (String? next) {
            if (next != null) {
              setState(() => _locale = next);
            }
          },
        ),
        const SizedBox(height: 12),
        TextField(
          controller: _timeZone,
          decoration: InputDecoration(
            labelText: strings.t('timeZone'),
            border: const OutlineInputBorder(),
          ),
        ),
        const SizedBox(height: 8),
        Wrap(
          spacing: 6,
          children: kTimeZones
              .map(
                (String zone) => ActionChip(
                  label: Text(zone),
                  onPressed: () =>
                      setState(() => _timeZone.text = zone),
                ),
              )
              .toList(growable: false),
        ),
        const SizedBox(height: 12),
        DropdownButtonFormField<String>(
          initialValue: _cities.any((WeatherCity c) => c.id == _cityId)
              ? _cityId
              : '',
          decoration: InputDecoration(
            labelText: strings.t('city'),
            border: const OutlineInputBorder(),
          ),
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
        const SizedBox(height: 12),
        DropdownButtonFormField<String>(
          initialValue: _temperatureUnit,
          decoration: InputDecoration(
            labelText: strings.t('temperatureUnit'),
            border: const OutlineInputBorder(),
          ),
          items: const <String>['Fahrenheit', 'Celsius']
              .map(
                (String option) => DropdownMenuItem<String>(
                  value: option,
                  child: Text(strings.code(option)),
                ),
              )
              .toList(growable: false),
          onChanged: (String? next) {
            if (next != null) {
              setState(() => _temperatureUnit = next);
            }
          },
        ),
        const SizedBox(height: 12),
        DropdownButtonFormField<String>(
          initialValue: _sizeSystem,
          decoration: InputDecoration(
            labelText: strings.t('sizeSystem'),
            border: const OutlineInputBorder(),
          ),
          items: kSizeSystems
              .map(
                (String option) => DropdownMenuItem<String>(
                  value: option,
                  child: Text(strings.code(option)),
                ),
              )
              .toList(growable: false),
          onChanged: (String? next) {
            if (next != null) {
              setState(() => _sizeSystem = next);
            }
          },
        ),
        if (_error != null) ...<Widget>[
          const SizedBox(height: 12),
          Text(
            _error!,
            style: TextStyle(color: Theme.of(context).colorScheme.error),
          ),
        ],
        if (_message != null)
          Padding(
            padding: const EdgeInsets.only(top: 12),
            child: Text(_message!),
          ),
        const SizedBox(height: 16),
        FilledButton(onPressed: _save, child: Text(strings.t('save'))),
        const SizedBox(height: 12),
        OutlinedButton(
          onPressed: _createInvite,
          child: Text(strings.t('createInvite')),
        ),
        if (_inviteCode != null)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text('${strings.t('inviteCreated')} $_inviteCode'),
          ),
        const Divider(height: 32),
        Text(
          strings.t('privacyTitle'),
          style: Theme.of(context).textTheme.titleMedium,
        ),
        const SizedBox(height: 8),
        OutlinedButton(
          onPressed: _exportData,
          child: Text(strings.t('exportData')),
        ),
        const SizedBox(height: 12),
        Text(strings.t('deleteAccountHint')),
        TextField(
          controller: _deletePassword,
          obscureText: true,
          decoration: InputDecoration(
            labelText: strings.t('confirmPassword'),
            border: const OutlineInputBorder(),
          ),
        ),
        const SizedBox(height: 8),
        OutlinedButton(
          onPressed: _deleteAccount,
          child: Text(strings.t('deleteAccount')),
        ),
        const SizedBox(height: 12),
        TextButton(onPressed: _signOut, child: Text(strings.t('logout'))),
      ],
    );
  }

  Future<void> _exportData() async {
    setState(() => _error = null);
    try {
      final Uint8List bytes = await widget.api.exportAccount();
      final Directory directory = await getApplicationDocumentsDirectory();
      final File file = File('${directory.path}/wiseclothes-export.json');
      await file.writeAsBytes(bytes, flush: true);
      if (mounted) {
        setState(() => _message = '${widget.strings.t('exportSaved')} ${file.path}');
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

  Future<void> _deleteAccount() async {
    setState(() => _error = null);
    try {
      await widget.api.deleteAccount(_deletePassword.text);
      _deletePassword.clear();
      if (mounted) {
        widget.onSignedOut();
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
}
